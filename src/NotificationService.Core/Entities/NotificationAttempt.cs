using NotificationService.Core.Common;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Entities;

public class NotificationAttempt : BaseEntity
{
    public Guid NotificationId { get; set; }
    public NotificationStatus Status { get; set; }
    
    public string? ExternalId { get; set; }
    public string? Response { get; set; }
    public string? ErrorMessage { get; set; }
    
    public DateTime AttemptedAt { get; set; }
    public int AttemptNumber { get; set; }
    
    // Navigation properties
    public Notification Notification { get; set; } = null!;
}
