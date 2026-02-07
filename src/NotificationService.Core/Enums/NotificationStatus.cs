namespace NotificationService.Core.Enums;

public enum NotificationStatus
{
    Queued = 1,
    Processing = 2,
    Sent = 3,
    Delivered = 4,
    Failed = 5,
    Bounced = 6,
    Cancelled = 7
}
