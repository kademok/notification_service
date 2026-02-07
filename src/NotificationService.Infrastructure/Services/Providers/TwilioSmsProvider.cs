using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using NotificationService.Core.Interfaces;

namespace NotificationService.Infrastructure.Services.Providers;

public class TwilioSmsProvider : INotificationProvider
{
    private readonly ILogger<TwilioSmsProvider> _logger;
    private readonly string _fromNumber;

    public TwilioSmsProvider(
        IConfiguration configuration,
        ILogger<TwilioSmsProvider> logger)
    {
        var accountSid = configuration["Twilio:AccountSid"] ?? throw new ArgumentNullException("Twilio:AccountSid");
        var authToken = configuration["Twilio:AuthToken"] ?? throw new ArgumentNullException("Twilio:AuthToken");
        _fromNumber = configuration["Twilio:FromNumber"] ?? throw new ArgumentNullException("Twilio:FromNumber");
        
        TwilioClient.Init(accountSid, authToken);
        _logger = logger;
    }

    public async Task<(bool Success, string? ExternalId, string? ErrorMessage)> SendAsync(
        string recipient,
        string subject,
        string content,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var message = await MessageResource.CreateAsync(
                to: new PhoneNumber(recipient),
                from: new PhoneNumber(_fromNumber),
                body: content);

            if (message.Status == MessageResource.StatusEnum.Failed || 
                message.Status == MessageResource.StatusEnum.Undelivered)
            {
                _logger.LogError("Failed to send SMS to {Recipient}. Status: {Status}, ErrorCode: {ErrorCode}", 
                    recipient, message.Status, message.ErrorCode);
                return (false, null, $"Status: {message.Status}, ErrorCode: {message.ErrorCode}");
            }

            _logger.LogInformation("SMS sent successfully to {Recipient}. SID: {Sid}", recipient, message.Sid);
            return (true, message.Sid, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending SMS to {Recipient}", recipient);
            return (false, null, ex.Message);
        }
    }

    public async Task<(bool Success, List<string> ExternalIds, string? ErrorMessage)> SendBatchAsync(
        List<(string Recipient, string Subject, string Content)> notifications,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var externalIds = new List<string>();
        var errors = new List<string>();

        foreach (var notification in notifications)
        {
            var result = await SendAsync(notification.Recipient, notification.Subject, notification.Content, metadata, cancellationToken);
            
            if (result.Success && result.ExternalId != null)
            {
                externalIds.Add(result.ExternalId);
            }
            else if (result.ErrorMessage != null)
            {
                errors.Add(result.ErrorMessage);
            }
        }

        var success = errors.Count == 0;
        var errorMessage = errors.Any() ? string.Join("; ", errors) : null;

        return (success, externalIds, errorMessage);
    }
}
