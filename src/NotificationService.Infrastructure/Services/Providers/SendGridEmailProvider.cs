using SendGrid;
using SendGrid.Helpers.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using NotificationService.Core.Interfaces;

namespace NotificationService.Infrastructure.Services.Providers;

public class SendGridEmailProvider : INotificationProvider
{
    private readonly ISendGridClient _client;
    private readonly ILogger<SendGridEmailProvider> _logger;
    private readonly string _fromEmail;
    private readonly string _fromName;

    public SendGridEmailProvider(
        IConfiguration configuration,
        ILogger<SendGridEmailProvider> logger)
    {
        var apiKey = configuration["SendGrid:ApiKey"] ?? throw new ArgumentNullException("SendGrid:ApiKey");
        _fromEmail = configuration["SendGrid:FromEmail"] ?? throw new ArgumentNullException("SendGrid:FromEmail");
        _fromName = configuration["SendGrid:FromName"] ?? "Notification Service";
        
        _client = new SendGridClient(apiKey);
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
            var from = new EmailAddress(_fromEmail, _fromName);
            var to = new EmailAddress(recipient);
            var msg = MailHelper.CreateSingleEmail(from, to, subject, content, content);

            // Add custom headers for tracking
            if (metadata != null)
            {
                foreach (var item in metadata)
                {
                    msg.AddCustomArg(item.Key, item.Value);
                }
            }

            var response = await _client.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault();
                _logger.LogInformation("Email sent successfully to {Recipient}. MessageId: {MessageId}", recipient, messageId);
                return (true, messageId, null);
            }

            var errorBody = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to send email to {Recipient}. Status: {StatusCode}, Error: {Error}", 
                recipient, response.StatusCode, errorBody);
            return (false, null, errorBody);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending email to {Recipient}", recipient);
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
