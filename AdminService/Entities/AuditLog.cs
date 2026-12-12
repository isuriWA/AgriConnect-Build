namespace AdminService.Entities;

///Record of an administrative action
public class AuditLog
{
    public int Id { get; set; }

    public int? AdminId { get; set; }
    public AdminUser? Admin { get; set; }

    ///Copy of the admin's name 
    public string AdminName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;
    public string TargetService { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
