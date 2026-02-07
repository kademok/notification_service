using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;
using NotificationService.Infrastructure.Data;

namespace NotificationService.PushWorker;

public class PushWorker : BackgroundService
{
    private readonly ILogger<PushWorker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IMessageQueue _messageQueue;
    private readonly AsyncRetryPolicy _retryPolicy;
    private readonly AsyncCircuitBreakerPolicy _circuitBreakerPolicy;

    private const string QueueName = "notifications.push";
    private const string UrgentQueueName = "notifications.push.urgent";

    public PushWorker(
        ILogger<PushWorker> logger,
        IServiceProvider serviceProvider,
        IMessageQueue messageQueue)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _messageQueue = messageQueue;

        _retryPolicy = Policy
            .Handle<Exception>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (exception, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning(exception, 
                        "Retry {RetryCount} after {RetrySeconds}s due to: {ErrorMessage}", 
                        retryCount, timeSpan.TotalSeconds, exception.Message);
                });

        _circuitBreakerPolicy = Policy
            .Handle<Exception>()
            .CircuitBreakerAsync(
                exceptionsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromMinutes(1),
                onBreak: (exception, duration) =>
                {
                    _logger.LogError(exception, "Circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("Circuit breaker closed, resuming normal operation");
                },
                onHalfOpen: () =>
                {
                    _logger.LogInformation("Circuit breaker half-open, testing...");
                });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Push Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessQueueAsync(UrgentQueueName, stoppingToken);
                await ProcessQueueAsync(QueueName, stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Push Worker");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("Push Worker stopped");
    }

    private async Task ProcessQueueAsync(string queueName, CancellationToken stoppingToken)
    {
        var notification = await _messageQueue.ConsumeAsync<Notification>(queueName, stoppingToken);

        if (notification == null)
            return;

        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
        var pushProvider = scope.ServiceProvider.GetRequiredService<IEnumerable<INotificationProvider>>()
            .OfType<Infrastructure.Services.Providers.FirebasePushProvider>()
            .FirstOrDefault();

        if (pushProvider == null)
        {
            _logger.LogError("Push provider not found");
            return;
        }

        try
        {
            var dbNotification = await dbContext.Notifications.FindAsync(notification.Id);
            if (dbNotification == null)
            {
                _logger.LogWarning("Notification {NotificationId} not found in database", notification.Id);
                return;
            }

            dbNotification.Status = NotificationStatus.Processing;
            await dbContext.SaveChangesAsync(stoppingToken);

            var (success, externalId, errorMessage) = await _retryPolicy.WrapAsync(_circuitBreakerPolicy)
                .ExecuteAsync(async () =>
                {
                    return await pushProvider.SendAsync(
                        dbNotification.RecipientDeviceToken ?? string.Empty,
                        dbNotification.Subject ?? "Notification",
                        dbNotification.Content ?? string.Empty,
                        new Dictionary<string, string>
                        {
                            { "NotificationId", dbNotification.Id.ToString() },
                            { "RecipientId", dbNotification.RecipientId }
                        },
                        stoppingToken);
                });

            var attempt = new NotificationAttempt
            {
                Id = Guid.NewGuid(),
                NotificationId = dbNotification.Id,
                Status = success ? NotificationStatus.Sent : NotificationStatus.Failed,
                ExternalId = externalId,
                ErrorMessage = errorMessage,
                AttemptedAt = DateTime.UtcNow,
                AttemptNumber = dbNotification.RetryCount + 1,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.NotificationAttempts.Add(attempt);

            if (success)
            {
                dbNotification.Status = NotificationStatus.Sent;
                dbNotification.SentAt = DateTime.UtcNow;
                dbNotification.ExternalId = externalId;
                _logger.LogInformation("Push notification sent successfully: {NotificationId}", notification.Id);
            }
            else
            {
                dbNotification.RetryCount++;
                dbNotification.ErrorMessage = errorMessage;

                if (dbNotification.RetryCount >= dbNotification.MaxRetries)
                {
                    dbNotification.Status = NotificationStatus.Failed;
                    _logger.LogError("Push notification failed after {MaxRetries} attempts: {NotificationId}. Error: {Error}", 
                        dbNotification.MaxRetries, notification.Id, errorMessage);
                }
                else
                {
                    dbNotification.Status = NotificationStatus.Queued;
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, dbNotification.RetryCount)), stoppingToken);
                    await _messageQueue.PublishAsync(queueName, dbNotification, dbNotification.Priority, stoppingToken);
                    _logger.LogWarning("Push notification failed, re-queued: {NotificationId}. Retry: {RetryCount}/{MaxRetries}", 
                        notification.Id, dbNotification.RetryCount, dbNotification.MaxRetries);
                }
            }

            await dbContext.SaveChangesAsync(stoppingToken);
            await _messageQueue.AcknowledgeAsync(queueName, notification.Id);
        }
        catch (BrokenCircuitException ex)
        {
            _logger.LogError(ex, "Circuit breaker is open, re-queueing notification {NotificationId}", notification.Id);
            await _messageQueue.RejectAsync(queueName, notification.Id, requeue: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing notification {NotificationId}", notification.Id);
            
            var dbNotification = await dbContext.Notifications.FindAsync(notification.Id);
            if (dbNotification != null)
            {
                dbNotification.RetryCount++;
                if (dbNotification.RetryCount >= dbNotification.MaxRetries)
                {
                    dbNotification.Status = NotificationStatus.Failed;
                    dbNotification.ErrorMessage = ex.Message;
                    await _messageQueue.AcknowledgeAsync(queueName, notification.Id);
                }
                else
                {
                    await _messageQueue.RejectAsync(queueName, notification.Id, requeue: true);
                }
                
                await dbContext.SaveChangesAsync(stoppingToken);
            }
        }
    }
}
