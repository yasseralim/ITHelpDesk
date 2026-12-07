using System.ComponentModel.DataAnnotations;

namespace IThelp.ViewModels;

public class TicketFilterVm
{
    public string? SearchTerm { get; set; }
    public int? StatusId { get; set; }
    public int? PriorityId { get; set; }
    public int? CategoryId { get; set; }
    public string? AssignedToUserId { get; set; }
    public bool OnlyUnassigned { get; set; }
    public bool OnlyOverdue { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDescending { get; set; } = true;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 15;
}

public class TicketListItemVm
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryNameAr { get; set; } = string.Empty;
    public int PriorityId { get; set; }
    public string PriorityName { get; set; } = string.Empty;
    public string PriorityNameAr { get; set; } = string.Empty;
    public int PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusCode { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public string StatusNameAr { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public string? AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool IsOverdue { get; set; }
    public string SlaStatus { get; set; } = "OnTrack";
}

public class CreateTicketVm
{
    [Required(ErrorMessage = "TitleRequired")]
    [StringLength(250, MinimumLength = 3, ErrorMessage = "TitleLength")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "CategoryRequired")]
    [Range(1, int.MaxValue, ErrorMessage = "CategoryRequired")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "PriorityRequired")]
    [Range(1, int.MaxValue, ErrorMessage = "PriorityRequired")]
    public int PriorityId { get; set; }

    [Required(ErrorMessage = "DescriptionRequired")]
    [StringLength(10000, MinimumLength = 5, ErrorMessage = "DescriptionLength")]
    public string Description { get; set; } = string.Empty;
}

public class TicketDetailVm
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public string? CreatedByEmail { get; set; }
    public string? CreatedByDepartment { get; set; }
    public string? AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryNameAr { get; set; } = string.Empty;
    public int PriorityId { get; set; }
    public string PriorityName { get; set; } = string.Empty;
    public string PriorityNameAr { get; set; } = string.Empty;
    public int PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusCode { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public string StatusNameAr { get; set; } = string.Empty;
    public bool StatusIsFinal { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public int ReopenCount { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public SlaInfoVm Sla { get; set; } = new();
    public List<TicketCommentVm> Comments { get; set; } = new();
    public List<TicketAttachmentVm> Attachments { get; set; } = new();
    public List<TicketHistoryVm> History { get; set; } = new();
    public List<TicketAssignmentHistoryVm> AssignmentHistory { get; set; } = new();
}

public class TicketCommentVm
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public string CommentText { get; set; } = string.Empty;
    public bool IsInternal { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TicketAttachmentVm> Attachments { get; set; } = new();
}

public class TicketAttachmentVm
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int? CommentId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}

public class TicketHistoryVm
{
    public int Id { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TicketAssignmentHistoryVm
{
    public int Id { get; set; }
    public string? AssignedFromName { get; set; }
    public string AssignedToName { get; set; } = string.Empty;
    public string AssignedByName { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public string? Notes { get; set; }
}

public class SlaInfoVm
{
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public TimeSpan? FirstResponseDuration { get; set; }
    public TimeSpan? ResolutionDuration { get; set; }
    public bool IsResponseBreached { get; set; }
    public bool IsResolutionBreached { get; set; }
    public bool IsAtRisk { get; set; }
    public string StatusCode { get; set; } = "OnTrack"; // OnTrack, AtRisk, Breached, Met
}
