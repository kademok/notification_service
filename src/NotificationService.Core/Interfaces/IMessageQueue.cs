using NotificationService.Core.Enums;

namespace NotificationService.Core.Interfaces;

public interface IMessageQueue
{
    Task PublishAsync<T>(string queueName, T message, NotificationPriority priority = NotificationPriority.Normal, CancellationToken cancellationToken = default);
    Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, NotificationPriority priority = NotificationPriority.Normal, CancellationToken cancellationToken = default);
    Task<T?> ConsumeAsync<T>(string queueName, CancellationToken cancellationToken = default);
    Task AcknowledgeAsync(string queueName, object deliveryTag);
    Task RejectAsync(string queueName, object deliveryTag, bool requeue = false);
}
