using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using NotificationService.Core.Interfaces;
using NotificationService.Core.Enums;

namespace NotificationService.Infrastructure.Services.Messaging;

public class RabbitMQService : IMessageQueue, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMQService> _logger;

    public RabbitMQService(string connectionString, ILogger<RabbitMQService> logger)
    {
        _logger = logger;
        var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        
        // Declare exchanges and queues
        InitializeQueues();
    }

    private void InitializeQueues()
    {
        // Declare dead letter exchange
        _channel.ExchangeDeclare("notifications.dlx", ExchangeType.Direct, durable: true);
        _channel.QueueDeclare("notifications.dead-letter", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("notifications.dead-letter", "notifications.dlx", "dead-letter");

        // Declare main exchange
        _channel.ExchangeDeclare("notifications", ExchangeType.Direct, durable: true);

        // Declare queues for each notification type with priority support
        DeclareQueueWithPriority("notifications.email");
        DeclareQueueWithPriority("notifications.sms");
        DeclareQueueWithPriority("notifications.push");
        
        // Priority queues
        DeclareQueueWithPriority("notifications.email.urgent");
        DeclareQueueWithPriority("notifications.sms.urgent");
        DeclareQueueWithPriority("notifications.push.urgent");
    }

    private void DeclareQueueWithPriority(string queueName)
    {
        var args = new Dictionary<string, object>
        {
            { "x-max-priority", 10 },
            { "x-dead-letter-exchange", "notifications.dlx" },
            { "x-dead-letter-routing-key", "dead-letter" }
        };
        
        _channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false, arguments: args);
        _channel.QueueBind(queueName, "notifications", queueName);
    }

    public Task PublishAsync<T>(string queueName, T message, NotificationPriority priority = NotificationPriority.Normal, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.Priority = (byte)priority;
            properties.ContentType = "application/json";
            properties.DeliveryMode = 2; // Persistent

            _channel.BasicPublish(
                exchange: "notifications",
                routingKey: queueName,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published message to queue {QueueName}", queueName);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing message to queue {QueueName}", queueName);
            throw;
        }
    }

    public async Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, NotificationPriority priority = NotificationPriority.Normal, CancellationToken cancellationToken = default)
    {
        foreach (var message in messages)
        {
            await PublishAsync(queueName, message, priority, cancellationToken);
        }
    }

    public Task<T?> ConsumeAsync<T>(string queueName, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = _channel.BasicGet(queueName, autoAck: false);
            
            if (result == null)
                return Task.FromResult<T?>(default);

            var body = result.Body.ToArray();
            var json = Encoding.UTF8.GetString(body);
            var message = JsonSerializer.Deserialize<T>(json);

            return Task.FromResult(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consuming message from queue {QueueName}", queueName);
            throw;
        }
    }

    public Task AcknowledgeAsync(string queueName, object deliveryTag)
    {
        try
        {
            _channel.BasicAck((ulong)deliveryTag, multiple: false);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error acknowledging message");
            throw;
        }
    }

    public Task RejectAsync(string queueName, object deliveryTag, bool requeue = false)
    {
        try
        {
            _channel.BasicNack((ulong)deliveryTag, multiple: false, requeue: requeue);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting message");
            throw;
        }
    }

    public void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
    }
}
