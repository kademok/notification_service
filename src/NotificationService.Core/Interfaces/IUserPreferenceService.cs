using NotificationService.Core.Entities;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Interfaces;

public interface IUserPreferenceService
{
    Task<UserPreference?> GetPreferenceAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default);
    Task<bool> CanSendNotificationAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default);
    Task<UserPreference> UpsertPreferenceAsync(UserPreference preference, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserPreference>> GetUserPreferencesAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> IsInQuietHoursAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default);
    Task<bool> HasExceededFrequencyLimitAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default);
}
