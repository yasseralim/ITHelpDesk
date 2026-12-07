namespace IThelp.Models.Constants;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string ITSupervisor = "ITSupervisor";
    public const string SupportAgent = "SupportAgent";
    public const string Employee = "Employee";

    public static readonly string[] All = [Admin, ITSupervisor, SupportAgent, Employee];
    public static readonly string[] SupportStaff = [Admin, ITSupervisor, SupportAgent];
    public static readonly string[] SupervisorsAndAdmins = [Admin, ITSupervisor];
}

public static class TicketStatusCodes
{
    public const string New = "New";
    public const string Assigned = "Assigned";
    public const string InProgress = "InProgress";
    public const string Pending = "Pending";
    public const string Resolved = "Resolved";
    public const string Closed = "Closed";
}

public static class TicketActionTypes
{
    public const string TicketCreated = "Ticket Created";
    public const string StatusChanged = "Status Changed";
    public const string PriorityChanged = "Priority Changed";
    public const string CategoryChanged = "Category Changed";
    public const string TicketAssigned = "Ticket Assigned";
    public const string TicketReassigned = "Ticket Reassigned";
    public const string CommentAdded = "Comment Added";
    public const string AttachmentAdded = "Attachment Added";
    public const string TicketResolved = "Ticket Resolved";
    public const string TicketReopened = "Ticket Reopened";
    public const string TicketClosed = "Ticket Closed";
}

public static class SettingKeys
{
    public const string TicketPrefix = "TicketPrefix";
    public const string MaxAttachmentSizeMB = "MaxAttachmentSizeMB";
    public const string DefaultPriorityId = "DefaultPriorityId";
    public const string AllowEmployeeReopen = "AllowEmployeeReopen";
    public const string DefaultLanguage = "DefaultLanguage";
    public const string SlaLowResponseHours = "SlaLowResponseHours";
    public const string SlaLowResolutionHours = "SlaLowResolutionHours";
    public const string SlaNormalResponseHours = "SlaNormalResponseHours";
    public const string SlaNormalResolutionHours = "SlaNormalResolutionHours";
    public const string SlaHighResponseHours = "SlaHighResponseHours";
    public const string SlaHighResolutionHours = "SlaHighResolutionHours";
    public const string SlaCriticalResponseHours = "SlaCriticalResponseHours";
    public const string SlaCriticalResolutionHours = "SlaCriticalResolutionHours";
}
