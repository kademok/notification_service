namespace NotificationService.Core.Interfaces;

public interface INotificationProvider
{
    Task<(bool Success, string? ExternalId, string? ErrorMessage)> SendAsync(
        string recipient, 
        string subject, 
        string content, 
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);
    
    Task<(bool Success, List<string> ExternalIds, string? ErrorMessage)> SendBatchAsync(
        List<(string Recipient, string Subject, string Content)> notifications,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);
}
