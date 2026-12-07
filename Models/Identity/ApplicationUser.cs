using IThelp.Models.Departments;
using IThelp.Models.Notifications;
using IThelp.Models.Tickets;
using Microsoft.AspNetCore.Identity;

namespace IThelp.Models.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public bool IsActive { get; set; } = true;
    public string PreferredLanguage { get; set; } = "ar-EG";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketAttachment> UploadedAttachments { get; set; } = new List<TicketAttachment>();
    public ICollection<TicketHistory> HistoryEntries { get; set; } = new List<TicketHistory>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
