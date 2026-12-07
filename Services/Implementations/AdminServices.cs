using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Departments;
using IThelp.Models.Identity;
using IThelp.Models.Settings;
using IThelp.Models.Tickets;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class UserManagementService : IUserManagementService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUserService _currentUser;

    public UserManagementService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        UserManager<ApplicationUser> userManager,
        ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _userManager = userManager;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<UserVm>> GetUsersAsync(string? search, string? role, int? departmentId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            throw new UnauthorizedAccessException("Admin role required.");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Users.AsNoTracking().Include(u => u.Department).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.EmployeeCode != null && u.EmployeeCode.Contains(term)));
        }

        if (departmentId.HasValue)
            query = query.Where(u => u.DepartmentId == departmentId.Value);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var roleId = await db.Roles.AsNoTracking().Where(r => r.Name == role).Select(r => r.Id).FirstOrDefaultAsync(ct);
            if (!string.IsNullOrEmpty(roleId))
            {
                var userIdsInRole = db.UserRoles.AsNoTracking().Where(ur => ur.RoleId == roleId).Select(ur => ur.UserId);
                query = query.Where(u => userIdsInRole.Contains(u.Id));
            }
        }

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderBy(u => u.FullName)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserVm
            {
                Id = u.Id,
                UserName = u.UserName ?? "",
                Email = u.Email ?? "",
                FullName = u.FullName,
                EmployeeCode = u.EmployeeCode,
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department != null ? u.Department.DepartmentName : null,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync(ct);

        var userIds = users.Select(u => u.Id).ToList();
        var rolesMap = await db.UserRoles
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, RoleName = r.Name })
            .GroupBy(x => x.UserId)
            .ToDictionaryAsync(g => g.Key, g => g.Select(x => x.RoleName).FirstOrDefault() ?? AppRoles.Employee, ct);

        foreach (var u in users)
        {
            u.Role = rolesMap.GetValueOrDefault(u.Id, AppRoles.Employee);
        }

        return new PagedResult<UserVm> { Items = users, TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<List<UserVm>> GetSupportTeamWithWorkloadAsync(CancellationToken ct = default)
    {
        if (!await _currentUser.IsSupervisorOrAdminAsync())
            throw new UnauthorizedAccessException("Supervisor or Admin role required.");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var supportRoles = await db.Roles
            .AsNoTracking()
            .Where(r => r.Name == AppRoles.SupportAgent || r.Name == AppRoles.ITSupervisor || r.Name == AppRoles.Admin)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct);

        var roleIds = supportRoles.Select(r => r.Id).ToList();
        var userRolePairs = await db.UserRoles
            .AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .ToListAsync(ct);

        var userIds = userRolePairs.Select(ur => ur.UserId).Distinct().ToList();

        var workload = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToUserId != null &&
                        userIds.Contains(t.AssignedToUserId) &&
                        t.Status.Code != TicketStatusCodes.Closed &&
                        t.Status.Code != TicketStatusCodes.Resolved)
            .GroupBy(t => t.AssignedToUserId!)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, ct);

        var users = await db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Where(u => userIds.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        return users.Select(u =>
        {
            var rId = userRolePairs.FirstOrDefault(p => p.UserId == u.Id)?.RoleId;
            var rName = supportRoles.FirstOrDefault(r => r.Id == rId)?.Name ?? AppRoles.SupportAgent;
            return new UserVm
            {
                Id = u.Id,
                UserName = u.UserName ?? "",
                Email = u.Email ?? "",
                FullName = u.FullName,
                EmployeeCode = u.EmployeeCode,
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department?.DepartmentName,
                Role = rName,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                ActiveTicketCount = workload.GetValueOrDefault(u.Id, 0)
            };
        }).ToList();
    }

    public async Task<ServiceResult<string>> CreateUserAsync(CreateUserVm model, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult<string>.Fail("AccessDenied");

        if (!AppRoles.All.Contains(model.Role))
            return ServiceResult<string>.Fail("InvalidRole");

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            EmployeeCode = string.IsNullOrWhiteSpace(model.EmployeeCode) ? null : model.EmployeeCode.Trim(),
            DepartmentId = model.DepartmentId,
            IsActive = model.IsActive,
            PreferredLanguage = "ar-EG",
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
            return ServiceResult<string>.Fail(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, model.Role);
        return ServiceResult<string>.Ok(user.Id);
    }

    public async Task<ServiceResult> UpdateUserAsync(EditUserVm model, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
            return ServiceResult.Fail("UserNotFound");

        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.EmployeeCode = string.IsNullOrWhiteSpace(model.EmployeeCode) ? null : model.EmployeeCode.Trim();
        user.DepartmentId = model.DepartmentId;
        user.IsActive = model.IsActive;

        var updateRes = await _userManager.UpdateAsync(user);
        if (!updateRes.Succeeded)
            return ServiceResult.Fail(string.Join("; ", updateRes.Errors.Select(e => e.Description)));

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role))
        {
            if (currentRoles.Count > 0)
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, model.Role);
        }

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ToggleUserActiveAsync(string userId, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        var currentUserId = await _currentUser.GetUserIdAsync();
        if (currentUserId == userId)
            return ServiceResult.Fail("CannotDeactivateSelf");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("UserNotFound");

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
        if (!user.IsActive)
            await _userManager.UpdateSecurityStampAsync(user);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AdminResetPasswordAsync(string userId, string newPassword, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        if (string.IsNullOrWhiteSpace(newPassword))
            return ServiceResult.Fail("PasswordRequired");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("UserNotFound");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var res = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (!res.Succeeded)
            return ServiceResult.Fail(string.Join("; ", res.Errors.Select(e => e.Description)));

        // Clear any lockout state and rotate security stamp to invalidate old sessions
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);

        return ServiceResult.Ok();
    }
}

public class DepartmentService : IDepartmentService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;

    public DepartmentService(IDbContextFactory<ApplicationDbContext> dbFactory, ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
    }

    public async Task<List<DepartmentVm>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Departments.AsNoTracking();
        if (activeOnly) query = query.Where(d => d.IsActive);

        return await query
            .OrderBy(d => d.DepartmentName)
            .Select(d => new DepartmentVm
            {
                Id = d.Id,
                DepartmentCode = d.DepartmentCode,
                DepartmentName = d.DepartmentName,
                IsActive = d.IsActive,
                UserCount = d.Users.Count
            })
            .ToListAsync(ct);
    }

    public async Task<ServiceResult> SaveAsync(DepartmentVm model, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var code = model.DepartmentCode.Trim().ToUpperInvariant();

        var exists = await db.Departments.AnyAsync(d => d.DepartmentCode == code && d.Id != model.Id, ct);
        if (exists) return ServiceResult.Fail("DuplicateDepartmentCode");

        if (model.Id == 0)
        {
            db.Departments.Add(new Department
            {
                DepartmentCode = code,
                DepartmentName = model.DepartmentName.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var entity = await db.Departments.FirstOrDefaultAsync(d => d.Id == model.Id, ct);
            if (entity is null) return ServiceResult.Fail("NotFound");
            entity.DepartmentCode = code;
            entity.DepartmentName = model.DepartmentName.Trim();
            entity.IsActive = model.IsActive;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ToggleActiveAsync(int id, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var entity = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity is null) return ServiceResult.Fail("NotFound");

        entity.IsActive = !entity.IsActive;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}

public class CategoryService : ICategoryService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;

    public CategoryService(IDbContextFactory<ApplicationDbContext> dbFactory, ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
    }

    public async Task<List<CategoryVm>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.TicketCategories.AsNoTracking();
        if (activeOnly) query = query.Where(c => c.IsActive);

        return await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryVm
            {
                Id = c.Id,
                Name = c.Name,
                NameAr = c.NameAr,
                Description = c.Description,
                DescriptionAr = c.DescriptionAr,
                SortOrder = c.SortOrder,
                IsActive = c.IsActive
            })
            .ToListAsync(ct);
    }

    public async Task<ServiceResult> SaveAsync(CategoryVm model, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var exists = await db.TicketCategories.AnyAsync(c => c.Name == model.Name.Trim() && c.Id != model.Id, ct);
        if (exists) return ServiceResult.Fail("DuplicateCategoryName");

        if (model.Id == 0)
        {
            db.TicketCategories.Add(new TicketCategory
            {
                Name = model.Name.Trim(),
                NameAr = model.NameAr.Trim(),
                Description = model.Description?.Trim(),
                DescriptionAr = model.DescriptionAr?.Trim(),
                SortOrder = model.SortOrder,
                IsActive = model.IsActive
            });
        }
        else
        {
            var entity = await db.TicketCategories.FirstOrDefaultAsync(c => c.Id == model.Id, ct);
            if (entity is null) return ServiceResult.Fail("NotFound");
            entity.Name = model.Name.Trim();
            entity.NameAr = model.NameAr.Trim();
            entity.Description = model.Description?.Trim();
            entity.DescriptionAr = model.DescriptionAr?.Trim();
            entity.SortOrder = model.SortOrder;
            entity.IsActive = model.IsActive;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ToggleActiveAsync(int id, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var entity = await db.TicketCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity is null) return ServiceResult.Fail("NotFound");

        entity.IsActive = !entity.IsActive;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}

public class SystemSettingService : ISystemSettingService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;

    public SystemSettingService(IDbContextFactory<ApplicationDbContext> dbFactory, ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
    }

    public async Task<List<SystemSettingVm>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.SystemSettings
            .AsNoTracking()
            .OrderBy(s => s.SettingKey)
            .Select(s => new SystemSettingVm
            {
                Id = s.Id,
                SettingKey = s.SettingKey,
                SettingValue = s.SettingValue,
                Description = s.Description
            })
            .ToListAsync(ct);
    }

    public async Task<string> GetValueAsync(string key, string fallback = "", CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var val = await db.SystemSettings
            .AsNoTracking()
            .Where(s => s.SettingKey == key)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(val) ? fallback : val;
    }

    public async Task<int> GetIntAsync(string key, int fallback, CancellationToken ct = default)
    {
        var val = await GetValueAsync(key, "", ct);
        return int.TryParse(val, out var parsed) ? parsed : fallback;
    }

    public async Task<bool> GetBoolAsync(string key, bool fallback, CancellationToken ct = default)
    {
        var val = await GetValueAsync(key, "", ct);
        return bool.TryParse(val, out var parsed) ? parsed : fallback;
    }

    public async Task<ServiceResult> UpdateSettingAsync(string key, string value, CancellationToken ct = default)
    {
        if (!await _currentUser.IsInRoleAsync(AppRoles.Admin))
            return ServiceResult.Fail("AccessDenied");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var setting = await db.SystemSettings.FirstOrDefaultAsync(s => s.SettingKey == key, ct);
        if (setting is null)
        {
            db.SystemSettings.Add(new SystemSetting { SettingKey = key, SettingValue = value.Trim() });
        }
        else
        {
            setting.SettingValue = value.Trim();
        }
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}
