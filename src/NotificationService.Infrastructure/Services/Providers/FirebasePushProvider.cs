using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using NotificationService.Core.Interfaces;

namespace NotificationService.Infrastructure.Services.Providers;

public class FirebasePushProvider : INotificationProvider
{
    private readonly ILogger<FirebasePushProvider> _logger;
    private readonly FirebaseMessaging _messaging;

    public FirebasePushProvider(
        IConfiguration configuration,
        ILogger<FirebasePushProvider> logger)
    {
        _logger = logger;
        
        var credentialsPath = configuration["Firebase:CredentialsPath"];
        
        if (FirebaseApp.DefaultInstance == null)
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromFile(credentialsPath)
            });
        }
        
        _messaging = FirebaseMessaging.DefaultInstance;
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
            var message = new Message
            {
                Token = recipient,
                Notification = new Notification
                {
                    Title = subject,
                    Body = content
                },
                Data = metadata
            };

            var response = await _messaging.SendAsync(message, cancellationToken);
            
            _logger.LogInformation("Push notification sent successfully to {Recipient}. MessageId: {MessageId}", 
                recipient, response);
            return (true, response, null);
        }
        catch (FirebaseMessagingException ex)
        {
            _logger.LogError(ex, "Firebase error sending push notification to {Recipient}. ErrorCode: {ErrorCode}", 
                recipient, ex.MessagingErrorCode);
            return (false, null, $"ErrorCode: {ex.MessagingErrorCode}, Message: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending push notification to {Recipient}", recipient);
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

        // Firebase supports batch sending up to 500 messages
        var messages = notifications.Select(n => new Message
        {
            Token = n.Recipient,
            Notification = new Notification
            {
                Title = n.Subject,
                Body = n.Content
            },
            Data = metadata
        }).ToList();

        try
        {
            var response = await _messaging.SendAllAsync(messages, cancellationToken);
            
            _logger.LogInformation("Batch push notifications sent. Success: {SuccessCount}, Failed: {FailureCount}", 
                response.SuccessCount, response.FailureCount);

            for (int i = 0; i < response.Responses.Count; i++)
            {
                var result = response.Responses[i];
                if (result.IsSuccess)
                {
                    externalIds.Add(result.MessageId);
                }
                else
                {
                    errors.Add($"Token {notifications[i].Recipient}: {result.Exception?.Message}");
                }
            }

            var success = errors.Count == 0;
            var errorMessage = errors.Any() ? string.Join("; ", errors) : null;

            return (success, externalIds, errorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending batch push notifications");
            return (false, externalIds, ex.Message);
        }
    }
}
