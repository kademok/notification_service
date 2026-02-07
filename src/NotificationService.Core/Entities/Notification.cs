using NotificationService.Core.Common;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Entities;

public class Notification : BaseEntity
{
    public NotificationType Type { get; set; }
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    
    public string RecipientId { get; set; } = string.Empty;
    public string RecipientEmail { get; set; } = string.Empty;
    public string? RecipientPhone { get; set; }
    public string? RecipientDeviceToken { get; set; }
    
    public Guid? TemplateId { get; set; }
    public string? TemplateData { get; set; } // JSON string with template variables
    
    public string? Subject { get; set; }
    public string? Content { get; set; }
    
    public string? ExternalId { get; set; } // ID from external service (SendGrid, Twilio, etc.)
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    
    public string? DeduplicationKey { get; set; } // For idempotency
    public string? BatchId { get; set; } // For batch processing
    
    // Navigation properties
    public Template? Template { get; set; }
    public ICollection<NotificationAttempt> Attempts { get; set; } = new List<NotificationAttempt>();
}
