using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Tickets;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class AttachmentService : IAttachmentService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISystemSettingService _settings;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AttachmentService> _logger;

    private static readonly Dictionary<string, (string[] MimeTypes, byte[][] MagicHeaders)> AllowedFileTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = (["image/png"], [[0x89, 0x50, 0x4E, 0x47]]),
            [".jpg"] = (["image/jpeg"], [[0xFF, 0xD8, 0xFF]]),
            [".jpeg"] = (["image/jpeg"], [[0xFF, 0xD8, 0xFF]]),
            [".gif"] = (["image/gif"], [[0x47, 0x49, 0x46, 0x38]]),
            [".webp"] = (["image/webp"], [[0x52, 0x49, 0x46, 0x46]]),
            [".pdf"] = (["application/pdf"], [[0x25, 0x50, 0x44, 0x46]]),
            [".docx"] = (["application/vnd.openxmlformats-officedocument.wordprocessingml.document"], [[0x50, 0x4B, 0x03, 0x04]]),
            [".xlsx"] = (["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"], [[0x50, 0x4B, 0x03, 0x04]]),
            [".pptx"] = (["application/vnd.openxmlformats-officedocument.presentationml.presentation"], [[0x50, 0x4B, 0x03, 0x04]]),
            [".doc"] = (["application/msword"], [[0xD0, 0xCF, 0x11, 0xE0]]),
            [".xls"] = (["application/vnd.ms-excel"], [[0xD0, 0xCF, 0x11, 0xE0]]),
            [".txt"] = (["text/plain"], [])
        };

    public AttachmentService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ICurrentUserService currentUser,
        IAuthorizationService authorizationService,
        ISystemSettingService settings,
        IConfiguration configuration,
        ILogger<AttachmentService> logger)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
        _authorizationService = authorizationService;
        _settings = settings;
        _configuration = configuration;
        _logger = logger;
    }

    private string GetSecureStorageRoot()
    {
        var configured = _configuration["Attachments:StoragePath"];
        var root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "Attachments")
            : configured;

        var fullRoot = Path.GetFullPath(root);
        Directory.CreateDirectory(fullRoot);
        return fullRoot;
    }

    public async Task<ServiceResult<TicketAttachmentVm>> UploadAsync(
        int ticketId,
        int? commentId,
        string originalFileName,
        string contentType,
        Stream contentStream,
        long fileSize,
        CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult<TicketAttachmentVm>.Fail("Unauthorized");

        var maxMb = await _settings.GetIntAsync(SettingKeys.MaxAttachmentSizeMB, 10, ct);
        var maxBytes = maxMb * 1024L * 1024L;

        if (fileSize <= 0 || fileSize > maxBytes)
            return ServiceResult<TicketAttachmentVm>.Fail($"FileSizeExceeded:{maxMb}");

        // Strip any directory info from client filename
        var safeOriginalName = Path.GetFileName(originalFileName).Trim();
        var ext = Path.GetExtension(safeOriginalName);

        if (string.IsNullOrEmpty(ext) || !AllowedFileTypes.TryGetValue(ext, out var typeRule))
            return ServiceResult<TicketAttachmentVm>.Fail("FileTypeNotAllowed");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            return ServiceResult<TicketAttachmentVm>.Fail("TicketNotFound");

        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, TicketOperations.Comment);
        if (!auth.Succeeded)
            return ServiceResult<TicketAttachmentVm>.Fail("AccessDenied");

        // Read into memory up to maxBytes and validate magic bytes
        using var ms = new MemoryStream();
        await contentStream.CopyToAsync(ms, ct);
        if (ms.Length == 0 || ms.Length > maxBytes)
            return ServiceResult<TicketAttachmentVm>.Fail($"FileSizeExceeded:{maxMb}");

        var fileBytes = ms.ToArray();
        if (typeRule.MagicHeaders.Length > 0 && !MatchesAnyHeader(fileBytes, typeRule.MagicHeaders))
        {
            _logger.LogWarning("Rejected file upload {FileName} due to magic-byte mismatch.", safeOriginalName);
            return ServiceResult<TicketAttachmentVm>.Fail("InvalidFileContent");
        }

        // Randomized stored filename (never executable, outside wwwroot)
        var storedFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var subFolder = DateTime.UtcNow.ToString("yyyy-MM");
        var root = GetSecureStorageRoot();
        var targetDir = Path.GetFullPath(Path.Combine(root, subFolder));

        // Directory traversal guard
        if (!targetDir.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<TicketAttachmentVm>.Fail("InvalidStoragePath");

        Directory.CreateDirectory(targetDir);
        var fullFilePath = Path.GetFullPath(Path.Combine(targetDir, storedFileName));
        if (!fullFilePath.StartsWith(targetDir, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<TicketAttachmentVm>.Fail("InvalidStoragePath");

        await File.WriteAllBytesAsync(fullFilePath, fileBytes, ct);

        var relativePath = Path.Combine(subFolder, storedFileName);
        var normalizedContentType = typeRule.MimeTypes[0];

        var entity = new TicketAttachment
        {
            TicketId = ticketId,
            CommentId = commentId,
            UploadedByUserId = userId,
            OriginalFileName = safeOriginalName,
            StoredFileName = storedFileName,
            FilePath = relativePath,
            ContentType = normalizedContentType,
            FileSize = fileBytes.LongLength,
            UploadedAt = DateTime.UtcNow
        };

        db.TicketAttachments.Add(entity);
        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticketId,
            UserId = userId,
            ActionType = TicketActionTypes.AttachmentAdded,
            NewValue = safeOriginalName,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);

        var uploaderName = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? "";

        return ServiceResult<TicketAttachmentVm>.Ok(new TicketAttachmentVm
        {
            Id = entity.Id,
            TicketId = entity.TicketId,
            CommentId = entity.CommentId,
            OriginalFileName = entity.OriginalFileName,
            ContentType = entity.ContentType,
            FileSize = entity.FileSize,
            UploadedByName = uploaderName,
            UploadedAt = entity.UploadedAt
        });
    }

    public async Task<ServiceResult<(Stream FileStream, string ContentType, string OriginalFileName)>> GetDownloadStreamAsync(
        int attachmentId,
        CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var attachment = await db.TicketAttachments
            .AsNoTracking()
            .Include(a => a.Ticket)
            .Include(a => a.Comment)
            .FirstOrDefaultAsync(a => a.Id == attachmentId, ct);

        if (attachment is null || attachment.Ticket is null)
            return ServiceResult<(Stream, string, string)>.Fail("AttachmentNotFound");

        var auth = await _authorizationService.AuthorizeAsync(principal, attachment.Ticket, TicketOperations.DownloadAttachment);
        if (!auth.Succeeded)
            return ServiceResult<(Stream, string, string)>.Fail("AccessDenied");

        // Block employees from downloading attachments linked to internal comments
        if (attachment.Comment?.IsInternal == true && !await _currentUser.IsSupportStaffAsync())
            return ServiceResult<(Stream, string, string)>.Fail("AccessDenied");

        var root = GetSecureStorageRoot();
        var fullPath = Path.GetFullPath(Path.Combine(root, attachment.FilePath));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            return ServiceResult<(Stream, string, string)>.Fail("FileNotFound");

        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return ServiceResult<(Stream, string, string)>.Ok((stream, attachment.ContentType, attachment.OriginalFileName));
    }

    private static bool MatchesAnyHeader(byte[] bytes, byte[][] headers)
    {
        foreach (var header in headers)
        {
            if (bytes.Length >= header.Length && bytes.AsSpan(0, header.Length).SequenceEqual(header))
                return true;
        }
        return false;
    }
}
