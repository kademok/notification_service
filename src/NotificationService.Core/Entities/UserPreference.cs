using NotificationService.Core.Common;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Entities;

public class UserPreference : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public NotificationType NotificationType { get; set; }
    
    public bool IsEnabled { get; set; } = true;
    public TimeSpan? QuietHoursStart { get; set; }
    public TimeSpan? QuietHoursEnd { get; set; }
    
    // Frequency limits (notifications per hour/day)
    public int? MaxNotificationsPerHour { get; set; }
    public int? MaxNotificationsPerDay { get; set; }
    
    public string? TimeZone { get; set; } // IANA time zone identifier
}
