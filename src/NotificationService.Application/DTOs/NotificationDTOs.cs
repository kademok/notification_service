using NotificationService.Core.Enums;

namespace NotificationService.Application.DTOs;

public class SendNotificationRequest
{
    public NotificationType Type { get; set; }
    public string RecipientId { get; set; } = string.Empty;
    public string? RecipientEmail { get; set; }
    public string? RecipientPhone { get; set; }
    public string? RecipientDeviceToken { get; set; }
    public string? TemplateCode { get; set; }
    public Dictionary<string, object>? TemplateData { get; set; }
    public string? Subject { get; set; }
    public string? Content { get; set; }
    public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
    public DateTime? ScheduledAt { get; set; }
    public string? DeduplicationKey { get; set; }
}

public class SendBatchNotificationRequest
{
    public List<SendNotificationRequest> Notifications { get; set; } = new();
    public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
    public string? BatchId { get; set; }
}

public class NotificationResponse
{
    public Guid Id { get; set; }
    public NotificationType Type { get; set; }
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    public string RecipientId { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CreateTemplateRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public TemplateLanguage Language { get; set; }
    public string? Subject { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Variables { get; set; }
    public string? Description { get; set; }
}

public class UpsertUserPreferenceRequest
{
    public string UserId { get; set; } = string.Empty;
    public NotificationType NotificationType { get; set; }
    public bool IsEnabled { get; set; } = true;
    public TimeSpan? QuietHoursStart { get; set; }
    public TimeSpan? QuietHoursEnd { get; set; }
    public int? MaxNotificationsPerHour { get; set; }
    public int? MaxNotificationsPerDay { get; set; }
    public string? TimeZone { get; set; }
}
