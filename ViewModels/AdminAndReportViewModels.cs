using System.ComponentModel.DataAnnotations;

namespace IThelp.ViewModels;

public class DashboardStatsVm
{
    public int TotalTickets { get; set; }
    public int NewTickets { get; set; }
    public int UnassignedTickets { get; set; }
    public int AssignedTickets { get; set; }
    public int InProgressTickets { get; set; }
    public int PendingTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }
    public int CriticalTickets { get; set; }
    public int OverdueTickets { get; set; }
    public List<TicketListItemVm> RecentTickets { get; set; } = new();
}

public class ReportFilterVm
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? DepartmentId { get; set; }
    public string? SupportAgentId { get; set; }
    public int? CategoryId { get; set; }
    public int? PriorityId { get; set; }
    public int? StatusId { get; set; }
}

public class BreakdownItemVm
{
    public string Label { get; set; } = string.Empty;
    public string LabelAr { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public class AgentPerformanceVm
{
    public string AgentId { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int OpenCount { get; set; }
    public int PendingCount { get; set; }
    public int ResolvedCount { get; set; }
    public int ClosedCount { get; set; }
    public int OverdueCount { get; set; }
    public int ReopenedCount { get; set; }
    public double? AvgResponseHours { get; set; }
    public double? AvgResolutionHours { get; set; }
}

public class GeneralReportVm
{
    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }
    public int PendingTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }
    public int UnassignedTickets { get; set; }
    public int OverdueTickets { get; set; }
    public int ReopenedTickets { get; set; }
    public double? AvgResponseHours { get; set; }
    public double? AvgResolutionHours { get; set; }
    public List<BreakdownItemVm> ByStatus { get; set; } = new();
    public List<BreakdownItemVm> ByPriority { get; set; } = new();
    public List<BreakdownItemVm> ByCategory { get; set; } = new();
    public List<AgentPerformanceVm> AgentPerformance { get; set; } = new();
}

public class UserVm
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ActiveTicketCount { get; set; }
}

public class CreateUserVm
{
    [Required(ErrorMessage = "FullNameRequired")]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "UserNameRequired")]
    [StringLength(100)]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    public string Email { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EmployeeCode { get; set; }

    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "RoleRequired")]
    public string Role { get; set; } = "Employee";

    [Required(ErrorMessage = "PasswordRequired")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "PasswordLength")]
    public string Password { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class EditUserVm
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "FullNameRequired")]
    [StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "EmailRequired")]
    [EmailAddress(ErrorMessage = "EmailInvalid")]
    public string Email { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EmployeeCode { get; set; }

    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "RoleRequired")]
    public string Role { get; set; } = "Employee";

    public bool IsActive { get; set; } = true;
}

public class DepartmentVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "DepartmentCodeRequired")]
    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "DepartmentNameRequired")]
    [StringLength(200)]
    public string DepartmentName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public int UserCount { get; set; }
}

public class CategoryVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "NameRequired")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "NameArRequired")]
    [StringLength(150)]
    public string NameAr { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? DescriptionAr { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SystemSettingVm
{
    public int Id { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class NotificationVm
{
    public int Id { get; set; }
    public int? TicketId { get; set; }
    public string? TicketNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
