using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.DTOs;
using NotificationService.Application.Services;

namespace NotificationService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> SendNotification([FromBody] SendNotificationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var notificationId = await _notificationService.SendNotificationAsync(
                request.Type,
                request.RecipientId,
                request.RecipientEmail,
                request.RecipientPhone,
                request.RecipientDeviceToken,
                request.TemplateCode,
                request.TemplateData,
                request.Subject,
                request.Content,
                request.Priority,
                request.ScheduledAt,
                request.DeduplicationKey,
                cancellationToken);

            return Ok(new { Id = notificationId, Message = "Notification queued successfully" });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid notification request");
            return BadRequest(new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification");
            return StatusCode(500, new { Error = "An error occurred while processing your request" });
        }
    }

    [HttpPost("batch")]
    public async Task<ActionResult<IEnumerable<Guid>>> SendBatchNotifications([FromBody] SendBatchNotificationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var notifications = request.Notifications.Select(n => (
                n.Type,
                n.RecipientId,
                n.RecipientEmail,
                n.RecipientPhone,
                n.RecipientDeviceToken,
                n.TemplateCode,
                n.TemplateData,
                n.Subject,
                n.Content
            )).ToList();

            var notificationIds = await _notificationService.SendBatchNotificationsAsync(
                notifications,
                request.Priority,
                request.BatchId,
                cancellationToken);

            return Ok(new { Ids = notificationIds, Count = notificationIds.Count(), Message = "Batch notifications queued successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending batch notifications");
            return StatusCode(500, new { Error = "An error occurred while processing your request" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<NotificationResponse>> GetNotification(Guid id, CancellationToken cancellationToken)
    {
        var notification = await _notificationService.GetNotificationAsync(id, cancellationToken);

        if (notification == null)
            return NotFound();

        var response = new NotificationResponse
        {
            Id = notification.Id,
            Type = notification.Type,
            Status = notification.Status,
            Priority = notification.Priority,
            RecipientId = notification.RecipientId,
            Subject = notification.Subject,
            CreatedAt = notification.CreatedAt,
            ScheduledAt = notification.ScheduledAt,
            SentAt = notification.SentAt,
            DeliveredAt = notification.DeliveredAt,
            ErrorMessage = notification.ErrorMessage
        };

        return Ok(response);
    }

    [HttpGet("recipient/{recipientId}")]
    public async Task<ActionResult<IEnumerable<NotificationResponse>>> GetNotificationsByRecipient(string recipientId, CancellationToken cancellationToken)
    {
        var notifications = await _notificationService.GetNotificationsByRecipientAsync(recipientId, cancellationToken);

        var response = notifications.Select(n => new NotificationResponse
        {
            Id = n.Id,
            Type = n.Type,
            Status = n.Status,
            Priority = n.Priority,
            RecipientId = n.RecipientId,
            Subject = n.Subject,
            CreatedAt = n.CreatedAt,
            ScheduledAt = n.ScheduledAt,
            SentAt = n.SentAt,
            DeliveredAt = n.DeliveredAt,
            ErrorMessage = n.ErrorMessage
        });

        return Ok(response);
    }
}
