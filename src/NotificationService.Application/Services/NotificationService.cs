using Microsoft.Extensions.Logging;
using System.Text.Json;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;

namespace NotificationService.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IRepository<Notification> _notificationRepository;
    private readonly ITemplateService _templateService;
    private readonly IUserPreferenceService _userPreferenceService;
    private readonly IMessageQueue _messageQueue;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<NotificationService> _logger;

    private const string EmailQueueName = "notifications.email";
    private const string SmsQueueName = "notifications.sms";
    private const string PushQueueName = "notifications.push";

    public NotificationService(
        IRepository<Notification> notificationRepository,
        ITemplateService templateService,
        IUserPreferenceService userPreferenceService,
        IMessageQueue messageQueue,
        IUnitOfWork unitOfWork,
        ILogger<NotificationService> logger)
    {
        _notificationRepository = notificationRepository;
        _templateService = templateService;
        _userPreferenceService = userPreferenceService;
        _messageQueue = messageQueue;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Guid> SendNotificationAsync(
        NotificationType type,
        string recipientId,
        string? recipientEmail,
        string? recipientPhone,
        string? recipientDeviceToken,
        string? templateCode,
        Dictionary<string, object>? templateData,
        string? subject,
        string? content,
        NotificationPriority priority = NotificationPriority.Normal,
        DateTime? scheduledAt = null,
        string? deduplicationKey = null,
        CancellationToken cancellationToken = default)
    {
        // Check user preferences
        var canSend = await _userPreferenceService.CanSendNotificationAsync(recipientId, type, cancellationToken);
        if (!canSend)
        {
            _logger.LogWarning("Notification blocked by user preferences for {RecipientId}", recipientId);
            throw new InvalidOperationException("Notification blocked by user preferences");
        }

        // Check for duplicate
        if (!string.IsNullOrEmpty(deduplicationKey))
        {
            var isDuplicate = await _notificationRepository.ExistsAsync(
                n => n.DeduplicationKey == deduplicationKey && n.Status != NotificationStatus.Failed,
                cancellationToken);

            if (isDuplicate)
            {
                _logger.LogInformation("Duplicate notification detected for key {DeduplicationKey}", deduplicationKey);
                throw new InvalidOperationException("Duplicate notification");
            }
        }

        // Create notification entity
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Type = type,
            Status = scheduledAt.HasValue ? NotificationStatus.Queued : NotificationStatus.Queued,
            Priority = priority,
            RecipientId = recipientId,
            RecipientEmail = recipientEmail ?? string.Empty,
            RecipientPhone = recipientPhone,
            RecipientDeviceToken = recipientDeviceToken,
            Subject = subject,
            Content = content,
            ScheduledAt = scheduledAt,
            DeduplicationKey = deduplicationKey,
            CreatedAt = DateTime.UtcNow
        };

        // If template is specified, render it
        if (!string.IsNullOrEmpty(templateCode))
        {
            var template = await _templateService.GetTemplateAsync(templateCode, TemplateLanguage.English, cancellationToken);
            if (template == null)
            {
                throw new InvalidOperationException($"Template not found: {templateCode}");
            }

            notification.TemplateId = template.Id;
            notification.TemplateData = templateData != null ? JsonSerializer.Serialize(templateData) : null;

            var renderedContent = await _templateService.RenderTemplateAsync(template, templateData ?? new Dictionary<string, object>(), cancellationToken);
            
            if (type == NotificationType.Email)
            {
                notification.Subject = template.Subject;
                notification.Content = renderedContent;
            }
            else
            {
                notification.Content = renderedContent;
            }
        }

        // Save to database
        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Publish to appropriate queue
        if (!scheduledAt.HasValue || scheduledAt.Value <= DateTime.UtcNow)
        {
            await PublishToQueueAsync(notification, cancellationToken);
        }

        _logger.LogInformation("Notification created: {NotificationId}, Type: {Type}, Priority: {Priority}", 
            notification.Id, type, priority);

        return notification.Id;
    }

    public async Task<IEnumerable<Guid>> SendBatchNotificationsAsync(
        List<(NotificationType Type, string RecipientId, string? RecipientEmail, string? RecipientPhone, 
              string? RecipientDeviceToken, string? TemplateCode, Dictionary<string, object>? TemplateData, 
              string? Subject, string? Content)> notifications,
        NotificationPriority priority = NotificationPriority.Normal,
        string? batchId = null,
        CancellationToken cancellationToken = default)
    {
        var notificationIds = new List<Guid>();
        var batchIdToUse = batchId ?? Guid.NewGuid().ToString();

        foreach (var notif in notifications)
        {
            try
            {
                var id = await SendNotificationAsync(
                    notif.Type,
                    notif.RecipientId,
                    notif.RecipientEmail,
                    notif.RecipientPhone,
                    notif.RecipientDeviceToken,
                    notif.TemplateCode,
                    notif.TemplateData,
                    notif.Subject,
                    notif.Content,
                    priority,
                    null,
                    null,
                    cancellationToken);

                // Update batch ID
                var notification = await _notificationRepository.GetByIdAsync(id, cancellationToken);
                if (notification != null)
                {
                    notification.BatchId = batchIdToUse;
                    await _notificationRepository.UpdateAsync(notification, cancellationToken);
                }

                notificationIds.Add(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating notification in batch for {RecipientId}", notif.RecipientId);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Batch notifications created: {Count} notifications, BatchId: {BatchId}", 
            notificationIds.Count, batchIdToUse);

        return notificationIds;
    }

    public async Task<Notification?> GetNotificationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _notificationRepository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetNotificationsByRecipientAsync(string recipientId, CancellationToken cancellationToken = default)
    {
        return await _notificationRepository.FindAsync(n => n.RecipientId == recipientId, cancellationToken);
    }

    private async Task PublishToQueueAsync(Notification notification, CancellationToken cancellationToken)
    {
        var queueName = notification.Type switch
        {
            NotificationType.Email => notification.Priority == NotificationPriority.Urgent ? $"{EmailQueueName}.urgent" : EmailQueueName,
            NotificationType.Sms => notification.Priority == NotificationPriority.Urgent ? $"{SmsQueueName}.urgent" : SmsQueueName,
            NotificationType.Push => notification.Priority == NotificationPriority.Urgent ? $"{PushQueueName}.urgent" : PushQueueName,
            _ => throw new ArgumentException($"Unknown notification type: {notification.Type}")
        };

        await _messageQueue.PublishAsync(queueName, notification, notification.Priority, cancellationToken);
    }
}

public interface INotificationService
{
    Task<Guid> SendNotificationAsync(
        NotificationType type,
        string recipientId,
        string? recipientEmail,
        string? recipientPhone,
        string? recipientDeviceToken,
        string? templateCode,
        Dictionary<string, object>? templateData,
        string? subject,
        string? content,
        NotificationPriority priority = NotificationPriority.Normal,
        DateTime? scheduledAt = null,
        string? deduplicationKey = null,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Guid>> SendBatchNotificationsAsync(
        List<(NotificationType Type, string RecipientId, string? RecipientEmail, string? RecipientPhone, 
              string? RecipientDeviceToken, string? TemplateCode, Dictionary<string, object>? TemplateData, 
              string? Subject, string? Content)> notifications,
        NotificationPriority priority = NotificationPriority.Normal,
        string? batchId = null,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetNotificationAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Notification>> GetNotificationsByRecipientAsync(string recipientId, CancellationToken cancellationToken = default);
}
