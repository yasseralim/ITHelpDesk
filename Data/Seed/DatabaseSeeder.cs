using IThelp.Models.Constants;
using IThelp.Models.Departments;
using IThelp.Models.Identity;
using IThelp.Models.Settings;
using IThelp.Models.Tickets;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Data.Seed;

public class DatabaseSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedDepartmentsAsync(cancellationToken);
        await SeedCategoriesAsync(cancellationToken);
        await SeedPrioritiesAsync(cancellationToken);
        await SeedStatusesAsync(cancellationToken);
        await SeedSystemSettingsAsync(cancellationToken);
        await SeedInitialAdminAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in AppRoles.All)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
                _logger.LogInformation("Created role {Role}", role);
            }
        }
    }

    private async Task SeedDepartmentsAsync(CancellationToken ct)
    {
        var defaults = new List<Department>
        {
            new() { DepartmentCode = "IT", DepartmentName = "Information Technology", IsActive = true },
            new() { DepartmentCode = "HR", DepartmentName = "Human Resources", IsActive = true },
            new() { DepartmentCode = "FIN", DepartmentName = "Finance", IsActive = true },
            new() { DepartmentCode = "OPS", DepartmentName = "Operations", IsActive = true }
        };

        foreach (var dept in defaults)
        {
            if (!await _context.Departments.AnyAsync(d => d.DepartmentCode == dept.DepartmentCode, ct))
            {
                _context.Departments.Add(dept);
            }
        }
        await _context.SaveChangesAsync(ct);
    }

    private async Task SeedCategoriesAsync(CancellationToken ct)
    {
        var defaults = new List<TicketCategory>
        {
            new() { Name = "Computer & Laptop", NameAr = "الكمبيوتر واللابتوب", Description = "Desktop, laptop, and OS issues", DescriptionAr = "مشاكل أجهزة الكمبيوتر واللابتوب وأنظمة التشغيل", SortOrder = 1, IsActive = true },
            new() { Name = "Printer", NameAr = "الطابعات والماسحات", Description = "Printers, scanners, and toners", DescriptionAr = "الطابعات والماسحات الضوئية والأحبار", SortOrder = 2, IsActive = true },
            new() { Name = "Network & Internet", NameAr = "الشبكة والإنترنت", Description = "Wi-Fi, LAN, VPN, and connectivity", DescriptionAr = "مشاكل الشبكة والإنترنت والـ VPN", SortOrder = 3, IsActive = true },
            new() { Name = "Email", NameAr = "البريد الإلكتروني", Description = "Email accounts, Outlook, and delivery issues", DescriptionAr = "حسابات البريد الإلكتروني ومشاكل الإرسال والاستقبال", SortOrder = 4, IsActive = true },
            new() { Name = "Software", NameAr = "البرامج والتطبيقات", Description = "Application installation, licenses, and errors", DescriptionAr = "تثبيت البرامج والتراخيص والأخطاء", SortOrder = 5, IsActive = true },
            new() { Name = "User Account", NameAr = "حسابات المستخدمين", Description = "Active Directory, passwords, and permissions", DescriptionAr = "حسابات المستخدمين وكلمات المرور والصلاحيات", SortOrder = 6, IsActive = true },
            new() { Name = "Hardware", NameAr = "الأجهزة والمعدات", Description = "Monitors, keyboards, peripherals, and devices", DescriptionAr = "الشاشات والملحقات والمعدات", SortOrder = 7, IsActive = true },
            new() { Name = "Other", NameAr = "أخرى", Description = "General IT requests", DescriptionAr = "طلبات دعم فني عامة", SortOrder = 8, IsActive = true }
        };

        foreach (var cat in defaults)
        {
            if (!await _context.TicketCategories.AnyAsync(c => c.Name == cat.Name, ct))
            {
                _context.TicketCategories.Add(cat);
            }
        }
        await _context.SaveChangesAsync(ct);
    }

    private async Task SeedPrioritiesAsync(CancellationToken ct)
    {
        var defaults = new List<TicketPriority>
        {
            new() { Name = "Low", NameAr = "منخفضة", Level = 1, ResponseTimeHours = 24, ResolutionTimeHours = 72, IsActive = true },
            new() { Name = "Normal", NameAr = "عادية", Level = 2, ResponseTimeHours = 8, ResolutionTimeHours = 24, IsActive = true },
            new() { Name = "High", NameAr = "عالية", Level = 3, ResponseTimeHours = 4, ResolutionTimeHours = 12, IsActive = true },
            new() { Name = "Critical", NameAr = "حرجة", Level = 4, ResponseTimeHours = 1, ResolutionTimeHours = 4, IsActive = true }
        };

        foreach (var p in defaults)
        {
            if (!await _context.TicketPriorities.AnyAsync(x => x.Name == p.Name, ct))
            {
                _context.TicketPriorities.Add(p);
            }
        }
        await _context.SaveChangesAsync(ct);
    }

    private async Task SeedStatusesAsync(CancellationToken ct)
    {
        var defaults = new List<TicketStatus>
        {
            new() { Code = TicketStatusCodes.New, Name = "New", NameAr = "جديد", SortOrder = 1, IsFinal = false },
            new() { Code = TicketStatusCodes.Assigned, Name = "Assigned", NameAr = "تم التعيين", SortOrder = 2, IsFinal = false },
            new() { Code = TicketStatusCodes.InProgress, Name = "In Progress", NameAr = "قيد المعالجة", SortOrder = 3, IsFinal = false },
            new() { Code = TicketStatusCodes.Pending, Name = "Pending", NameAr = "معلق", SortOrder = 4, IsFinal = false },
            new() { Code = TicketStatusCodes.Resolved, Name = "Resolved", NameAr = "تم الحل", SortOrder = 5, IsFinal = false },
            new() { Code = TicketStatusCodes.Closed, Name = "Closed", NameAr = "مغلق", SortOrder = 6, IsFinal = true }
        };

        foreach (var s in defaults)
        {
            if (!await _context.TicketStatuses.AnyAsync(x => x.Code == s.Code, ct))
            {
                _context.TicketStatuses.Add(s);
            }
        }
        await _context.SaveChangesAsync(ct);
    }

    private async Task SeedSystemSettingsAsync(CancellationToken ct)
    {
        var normalPriority = await _context.TicketPriorities.FirstOrDefaultAsync(p => p.Name == "Normal", ct);
        var defaultPriorityId = (normalPriority?.Id ?? 2).ToString();

        var defaults = new List<SystemSetting>
        {
            new() { SettingKey = SettingKeys.TicketPrefix, SettingValue = "IT", Description = "Prefix used for generated ticket numbers (e.g., IT-2026-000001)" },
            new() { SettingKey = SettingKeys.MaxAttachmentSizeMB, SettingValue = "10", Description = "Maximum allowed attachment upload size in megabytes" },
            new() { SettingKey = SettingKeys.DefaultPriorityId, SettingValue = defaultPriorityId, Description = "Default priority ID for new tickets" },
            new() { SettingKey = SettingKeys.AllowEmployeeReopen, SettingValue = "true", Description = "Whether employees are allowed to reopen resolved tickets" },
            new() { SettingKey = SettingKeys.DefaultLanguage, SettingValue = "ar-EG", Description = "Default system language (ar-EG or en-US)" },
            new() { SettingKey = SettingKeys.SlaLowResponseHours, SettingValue = "24", Description = "SLA response time target (hours) for Low priority" },
            new() { SettingKey = SettingKeys.SlaLowResolutionHours, SettingValue = "72", Description = "SLA resolution time target (hours) for Low priority" },
            new() { SettingKey = SettingKeys.SlaNormalResponseHours, SettingValue = "8", Description = "SLA response time target (hours) for Normal priority" },
            new() { SettingKey = SettingKeys.SlaNormalResolutionHours, SettingValue = "24", Description = "SLA resolution time target (hours) for Normal priority" },
            new() { SettingKey = SettingKeys.SlaHighResponseHours, SettingValue = "4", Description = "SLA response time target (hours) for High priority" },
            new() { SettingKey = SettingKeys.SlaHighResolutionHours, SettingValue = "12", Description = "SLA resolution time target (hours) for High priority" },
            new() { SettingKey = SettingKeys.SlaCriticalResponseHours, SettingValue = "1", Description = "SLA response time target (hours) for Critical priority" },
            new() { SettingKey = SettingKeys.SlaCriticalResolutionHours, SettingValue = "4", Description = "SLA resolution time target (hours) for Critical priority" }
        };

        foreach (var setting in defaults)
        {
            if (!await _context.SystemSettings.AnyAsync(x => x.SettingKey == setting.SettingKey, ct))
            {
                _context.SystemSettings.Add(setting);
            }
        }
        await _context.SaveChangesAsync(ct);
    }

    private async Task SeedInitialAdminAsync()
    {
        var adminEmail = _configuration["InitialAdmin:Email"];
        var adminUserName = _configuration["InitialAdmin:UserName"];
        var adminPassword = _configuration["InitialAdmin:Password"];
        var adminFullName = _configuration["InitialAdmin:FullName"] ?? "System Administrator";

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminUserName) ||
            string.IsNullOrWhiteSpace(adminPassword))
        {
            _logger.LogWarning("InitialAdmin credentials are not configured in User Secrets or Environment Variables. Skipping initial admin creation.");
            return;
        }

        var existingAdmin = await _userManager.FindByEmailAsync(adminEmail)
                            ?? await _userManager.FindByNameAsync(adminUserName);

        if (existingAdmin is not null)
        {
            if (!await _userManager.IsInRoleAsync(existingAdmin, AppRoles.Admin))
            {
                await _userManager.AddToRoleAsync(existingAdmin, AppRoles.Admin);
            }
            return;
        }

        var itDept = await _context.Departments.FirstOrDefaultAsync(d => d.DepartmentCode == "IT");

        var admin = new ApplicationUser
        {
            UserName = adminUserName,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = adminFullName,
            EmployeeCode = "ADMIN-001",
            DepartmentId = itDept?.Id,
            IsActive = true,
            PreferredLanguage = "ar-EG",
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(admin, adminPassword);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(admin, AppRoles.Admin);
            _logger.LogInformation("Initial administrator account created successfully.");
        }
        else
        {
            _logger.LogError("Failed to create initial administrator account: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
