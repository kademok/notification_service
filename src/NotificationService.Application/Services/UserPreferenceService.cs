using Microsoft.Extensions.Logging;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;

namespace NotificationService.Application.Services;

public class UserPreferenceService : IUserPreferenceService
{
    private readonly IRepository<UserPreference> _preferenceRepository;
    private readonly IRepository<Notification> _notificationRepository;
    private readonly ICacheService _cacheService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UserPreferenceService> _logger;

    public UserPreferenceService(
        IRepository<UserPreference> preferenceRepository,
        IRepository<Notification> notificationRepository,
        ICacheService cacheService,
        IUnitOfWork unitOfWork,
        ILogger<UserPreferenceService> logger)
    {
        _preferenceRepository = preferenceRepository;
        _notificationRepository = notificationRepository;
        _cacheService = cacheService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UserPreference?> GetPreferenceAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"user-preference:{userId}:{notificationType}";
        
        return await _cacheService.GetOrSetAsync(
            cacheKey,
            async () =>
            {
                var preferences = await _preferenceRepository.FindAsync(
                    p => p.UserId == userId && p.NotificationType == notificationType,
                    cancellationToken);
                
                return preferences.FirstOrDefault();
            },
            TimeSpan.FromMinutes(30),
            cancellationToken);
    }

    public async Task<bool> CanSendNotificationAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default)
    {
        var preference = await GetPreferenceAsync(userId, notificationType, cancellationToken);
        
        // If no preference exists, assume user accepts notifications
        if (preference == null)
            return true;

        // Check if notifications are enabled
        if (!preference.IsEnabled)
        {
            _logger.LogInformation("User {UserId} has disabled {NotificationType} notifications", userId, notificationType);
            return false;
        }

        // Check quiet hours
        if (await IsInQuietHoursAsync(userId, notificationType, cancellationToken))
        {
            _logger.LogInformation("User {UserId} is in quiet hours for {NotificationType}", userId, notificationType);
            return false;
        }

        // Check frequency limits
        if (await HasExceededFrequencyLimitAsync(userId, notificationType, cancellationToken))
        {
            _logger.LogInformation("User {UserId} has exceeded frequency limit for {NotificationType}", userId, notificationType);
            return false;
        }

        return true;
    }

    public async Task<UserPreference> UpsertPreferenceAsync(UserPreference preference, CancellationToken cancellationToken = default)
    {
        var existing = await GetPreferenceAsync(preference.UserId, preference.NotificationType, cancellationToken);

        if (existing != null)
        {
            // Update existing preference
            existing.IsEnabled = preference.IsEnabled;
            existing.QuietHoursStart = preference.QuietHoursStart;
            existing.QuietHoursEnd = preference.QuietHoursEnd;
            existing.MaxNotificationsPerHour = preference.MaxNotificationsPerHour;
            existing.MaxNotificationsPerDay = preference.MaxNotificationsPerDay;
            existing.TimeZone = preference.TimeZone;
            existing.UpdatedAt = DateTime.UtcNow;

            await _preferenceRepository.UpdateAsync(existing, cancellationToken);
            preference = existing;
        }
        else
        {
            // Create new preference
            preference.Id = Guid.NewGuid();
            preference.CreatedAt = DateTime.UtcNow;
            await _preferenceRepository.AddAsync(preference, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate cache
        var cacheKey = $"user-preference:{preference.UserId}:{preference.NotificationType}";
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);

        _logger.LogInformation("User preference upserted for {UserId}, {NotificationType}", 
            preference.UserId, preference.NotificationType);

        return preference;
    }

    public async Task<IEnumerable<UserPreference>> GetUserPreferencesAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _preferenceRepository.FindAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task<bool> IsInQuietHoursAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default)
    {
        var preference = await GetPreferenceAsync(userId, notificationType, cancellationToken);
        
        if (preference?.QuietHoursStart == null || preference.QuietHoursEnd == null)
            return false;

        var userTimeZone = string.IsNullOrEmpty(preference.TimeZone) 
            ? TimeZoneInfo.Utc 
            : TimeZoneInfo.FindSystemTimeZoneById(preference.TimeZone);

        var currentTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, userTimeZone).TimeOfDay;

        var start = preference.QuietHoursStart.Value;
        var end = preference.QuietHoursEnd.Value;

        // Handle cases where quiet hours span midnight
        if (start < end)
        {
            return currentTime >= start && currentTime <= end;
        }
        else
        {
            return currentTime >= start || currentTime <= end;
        }
    }

    public async Task<bool> HasExceededFrequencyLimitAsync(string userId, NotificationType notificationType, CancellationToken cancellationToken = default)
    {
        var preference = await GetPreferenceAsync(userId, notificationType, cancellationToken);
        
        if (preference == null)
            return false;

        var now = DateTime.UtcNow;

        // Check hourly limit
        if (preference.MaxNotificationsPerHour.HasValue)
        {
            var hourAgo = now.AddHours(-1);
            var recentNotifications = await _notificationRepository.FindAsync(
                n => n.RecipientId == userId 
                     && n.Type == notificationType 
                     && n.CreatedAt >= hourAgo 
                     && n.Status != NotificationStatus.Failed
                     && n.Status != NotificationStatus.Cancelled,
                cancellationToken);

            if (recentNotifications.Count() >= preference.MaxNotificationsPerHour.Value)
                return true;
        }

        // Check daily limit
        if (preference.MaxNotificationsPerDay.HasValue)
        {
            var dayAgo = now.AddDays(-1);
            var recentNotifications = await _notificationRepository.FindAsync(
                n => n.RecipientId == userId 
                     && n.Type == notificationType 
                     && n.CreatedAt >= dayAgo 
                     && n.Status != NotificationStatus.Failed
                     && n.Status != NotificationStatus.Cancelled,
                cancellationToken);

            if (recentNotifications.Count() >= preference.MaxNotificationsPerDay.Value)
                return true;
        }

        return false;
    }
}
