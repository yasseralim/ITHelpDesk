using IThelp.Models.Tickets;
using IThelp.ViewModels;

namespace IThelp.Services.Interfaces;

public interface ITicketWorkflowService
{
    bool CanTransition(string currentStatusCode, string targetStatusCode, bool isSupervisorOrAdmin, bool isAssignedAgent, bool isOwner, bool allowEmployeeReopen);
    IReadOnlyList<string> GetAllowedNextStatusCodes(string currentStatusCode, bool isSupervisorOrAdmin, bool isAssignedAgent, bool isOwner, bool allowEmployeeReopen);
    Task<ServiceResult> TransitionStatusAsync(int ticketId, string targetStatusCode, byte[] rowVersion, string? notes = null, CancellationToken ct = default);
}

public interface ISlaService
{
    Task<(DateTime ResponseDueAt, DateTime ResolutionDueAt)> CalculateDueDatesAsync(int priorityId, DateTime createdAtUtc, CancellationToken ct = default);
    SlaInfoVm EvaluateSla(Ticket ticket, DateTime? utcNow = null);
    bool IsOverdue(DateTime? responseDueAt, DateTime? resolutionDueAt, DateTime? firstResponseAt, DateTime? resolvedAt, string statusCode, DateTime? utcNow = null);
}

public interface INotificationService
{
    Task CreateNotificationAsync(string userId, int? ticketId, string title, string message, CancellationToken ct = default);
    Task NotifySupervisorsAsync(int ticketId, string title, string message, CancellationToken ct = default);
    Task<List<NotificationVm>> GetMyNotificationsAsync(bool unreadOnly = false, int take = 20, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task MarkAsReadAsync(int notificationId, CancellationToken ct = default);
    Task MarkAllAsReadAsync(CancellationToken ct = default);
}

public interface IAttachmentService
{
    Task<ServiceResult<TicketAttachmentVm>> UploadAsync(int ticketId, int? commentId, string originalFileName, string contentType, Stream contentStream, long fileSize, CancellationToken ct = default);
    Task<ServiceResult<(Stream FileStream, string ContentType, string OriginalFileName)>> GetDownloadStreamAsync(int attachmentId, CancellationToken ct = default);
}

public interface ITicketService
{
    Task<ServiceResult<int>> CreateTicketAsync(CreateTicketVm model, CancellationToken ct = default);
    Task<PagedResult<TicketListItemVm>> GetMyTicketsAsync(TicketFilterVm filter, CancellationToken ct = default);
    Task<PagedResult<TicketListItemVm>> GetTicketsAsync(TicketFilterVm filter, CancellationToken ct = default);
    Task<ServiceResult<TicketDetailVm>> GetTicketDetailsAsync(int ticketId, CancellationToken ct = default);
    Task<ServiceResult> AssignTicketAsync(int ticketId, string targetAgentUserId, byte[] rowVersion, string? notes = null, CancellationToken ct = default);
    Task<ServiceResult> ChangePriorityAsync(int ticketId, int newPriorityId, byte[] rowVersion, CancellationToken ct = default);
    Task<ServiceResult> ChangeCategoryAsync(int ticketId, int newCategoryId, byte[] rowVersion, CancellationToken ct = default);
    Task<ServiceResult<int>> AddCommentAsync(int ticketId, string commentText, bool isInternal, CancellationToken ct = default);
    Task<List<TicketCategory>> GetActiveCategoriesAsync(CancellationToken ct = default);
    Task<List<TicketPriority>> GetActivePrioritiesAsync(CancellationToken ct = default);
    Task<List<TicketStatus>> GetStatusesAsync(CancellationToken ct = default);
    Task<List<UserVm>> GetActiveSupportAgentsAsync(CancellationToken ct = default);
}

public interface IDashboardService
{
    Task<DashboardStatsVm> GetEmployeeDashboardAsync(CancellationToken ct = default);
    Task<DashboardStatsVm> GetSupportDashboardAsync(CancellationToken ct = default);
}

public interface IReportService
{
    Task<GeneralReportVm> GetGeneralReportAsync(ReportFilterVm filter, CancellationToken ct = default);
}

public interface IReportExportService
{
    byte[] ExportToExcel(GeneralReportVm report, ReportFilterVm filter, bool isArabic);
    byte[] ExportToPdf(GeneralReportVm report, ReportFilterVm filter, bool isArabic);
}

public interface IUserManagementService
{
    Task<PagedResult<UserVm>> GetUsersAsync(string? search, string? role, int? departmentId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<List<UserVm>> GetSupportTeamWithWorkloadAsync(CancellationToken ct = default);
    Task<ServiceResult<string>> CreateUserAsync(CreateUserVm model, CancellationToken ct = default);
    Task<ServiceResult> UpdateUserAsync(EditUserVm model, CancellationToken ct = default);
    Task<ServiceResult> ToggleUserActiveAsync(string userId, CancellationToken ct = default);
    Task<ServiceResult> AdminResetPasswordAsync(string userId, string newPassword, CancellationToken ct = default);
}

public interface IDepartmentService
{
    Task<List<DepartmentVm>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(DepartmentVm model, CancellationToken ct = default);
    Task<ServiceResult> ToggleActiveAsync(int id, CancellationToken ct = default);
}

public interface ICategoryService
{
    Task<List<CategoryVm>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default);
    Task<ServiceResult> SaveAsync(CategoryVm model, CancellationToken ct = default);
    Task<ServiceResult> ToggleActiveAsync(int id, CancellationToken ct = default);
}

public interface ISystemSettingService
{
    Task<List<SystemSettingVm>> GetAllAsync(CancellationToken ct = default);
    Task<string> GetValueAsync(string key, string fallback = "", CancellationToken ct = default);
    Task<int> GetIntAsync(string key, int fallback, CancellationToken ct = default);
    Task<bool> GetBoolAsync(string key, bool fallback, CancellationToken ct = default);
    Task<ServiceResult> UpdateSettingAsync(string key, string value, CancellationToken ct = default);
}
