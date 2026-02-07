using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.DTOs;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;

namespace NotificationService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserPreferencesController : ControllerBase
{
    private readonly IUserPreferenceService _userPreferenceService;
    private readonly ILogger<UserPreferencesController> _logger;

    public UserPreferencesController(
        IUserPreferenceService userPreferenceService,
        ILogger<UserPreferencesController> logger)
    {
        _userPreferenceService = userPreferenceService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult> UpsertPreference([FromBody] UpsertUserPreferenceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var preference = new UserPreference
            {
                UserId = request.UserId,
                NotificationType = request.NotificationType,
                IsEnabled = request.IsEnabled,
                QuietHoursStart = request.QuietHoursStart,
                QuietHoursEnd = request.QuietHoursEnd,
                MaxNotificationsPerHour = request.MaxNotificationsPerHour,
                MaxNotificationsPerDay = request.MaxNotificationsPerDay,
                TimeZone = request.TimeZone
            };

            var result = await _userPreferenceService.UpsertPreferenceAsync(preference, cancellationToken);

            return Ok(new { Id = result.Id, Message = "Preference saved successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting user preference");
            return StatusCode(500, new { Error = "An error occurred while processing your request" });
        }
    }

    [HttpGet("{userId}")]
    public async Task<ActionResult<IEnumerable<UserPreference>>> GetUserPreferences(string userId, CancellationToken cancellationToken)
    {
        var preferences = await _userPreferenceService.GetUserPreferencesAsync(userId, cancellationToken);
        return Ok(preferences);
    }

    [HttpGet("{userId}/{notificationType}")]
    public async Task<ActionResult<UserPreference>> GetPreference(string userId, NotificationType notificationType, CancellationToken cancellationToken)
    {
        var preference = await _userPreferenceService.GetPreferenceAsync(userId, notificationType, cancellationToken);

        if (preference == null)
            return NotFound();

        return Ok(preference);
    }

    [HttpGet("{userId}/{notificationType}/can-send")]
    public async Task<ActionResult<bool>> CanSendNotification(string userId, NotificationType notificationType, CancellationToken cancellationToken)
    {
        var canSend = await _userPreferenceService.CanSendNotificationAsync(userId, notificationType, cancellationToken);
        return Ok(new { CanSend = canSend });
    }
}
