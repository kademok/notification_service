# Notification Service - Implementation Guide

## Architecture Overview

This notification service follows **Clean Architecture** principles with clear separation of concerns:

### Layer Dependencies
```
API/Workers → Application → Infrastructure → Core
                    ↓
                  Core (No dependencies)
```

### Key Design Patterns

1. **Repository Pattern**: Abstracts data access
2. **Unit of Work**: Manages transactions
3. **Dependency Injection**: Loose coupling
4. **Factory Pattern**: Provider instantiation
5. **Strategy Pattern**: Multiple notification providers
6. **Circuit Breaker**: Fault tolerance
7. **Retry Pattern**: Transient fault handling

## Scalability Features

### 1. Horizontal Scaling

Each worker can be scaled independently:

```bash
# Scale email workers to 5 instances
docker-compose up --scale email-worker=5

# Scale SMS workers to 3 instances
docker-compose up --scale sms-worker=3
```

### 2. Message Queue Architecture

**Priority Queues**: Separate queues for urgent notifications
```
notifications.email         (Normal priority)
notifications.email.urgent  (High/Urgent priority)
notifications.sms
notifications.sms.urgent
notifications.push
notifications.push.urgent
```

**Dead Letter Queue**: Failed messages go to DLQ for investigation
```
notifications.dead-letter
```

### 3. Rate Limiting

**API Level**:
- 100 requests per minute per client (configurable)
- Token bucket algorithm

**External API Level**:
- Respect third-party rate limits
- Implement token bucket in providers if needed

### 4. Caching Strategy

**Template Caching** (Redis):
- Cache Duration: 2 hours
- Key Format: `template:{code}:{language}`
- Invalidation: On template update

**User Preference Caching**:
- Cache Duration: 30 minutes
- Key Format: `user-preference:{userId}:{notificationType}`
- Invalidation: On preference update

### 5. Batch Processing

**Email Batching**:
- SendGrid supports up to 1000 recipients per API call
- Implement batch sending in provider

**SMS Batching**:
- Twilio processes one at a time
- Consider using Twilio's Bulk API for large batches

**Push Batching**:
- FCM supports up to 500 messages per batch
- Already implemented in FirebasePushProvider

## Reliability Features

### 1. Retry Logic with Exponential Backoff

```csharp
// Retry 3 times with exponential backoff
Retry 1: Wait 2 seconds
Retry 2: Wait 4 seconds
Retry 3: Wait 8 seconds
```

### 2. Circuit Breaker

```csharp
// Opens after 5 consecutive failures
// Stays open for 1 minute
// Allows one test request after timeout (half-open)
// Closes if test succeeds
```

### 3. Idempotency

Use `DeduplicationKey` to prevent duplicate notifications:

```json
{
  "deduplicationKey": "order-123-confirmation",
  ...
}
```

The system checks for existing notifications with the same key before creating a new one.

### 4. Dead Letter Queue

Failed notifications after max retries go to DLQ:
- Manually investigate and retry
- Analyze failure patterns
- Alert on DLQ depth

## User Preference Management

### Quiet Hours

Users can set quiet hours based on their timezone:

```csharp
QuietHoursStart: 22:00 (10 PM)
QuietHoursEnd: 08:00 (8 AM)
TimeZone: "America/New_York"
```

Notifications during quiet hours are:
- Delayed until quiet hours end (for non-urgent)
- Or respect quiet hours and don't send (for marketing)

### Frequency Limits

Prevent notification fatigue:

```csharp
MaxNotificationsPerHour: 5
MaxNotificationsPerDay: 20
```

The system checks notification history before sending.

## Template System

### Template Syntax

Use double curly braces for variables:

```html
<h1>Hello {{userName}}!</h1>
<p>Your order {{orderId}} is confirmed.</p>
<a href="{{trackingLink}}">Track your order</a>
```

### Nested Properties

```html
<p>{{user.firstName}} {{user.lastName}}</p>
<p>{{order.items.count}} items</p>
```

### Multi-Language Support

Create multiple versions of the same template:

```csharp
Code: "welcome-email"
Language: English (Version 1)
Language: French (Version 1)
Language: Spanish (Version 1)
```

## Scheduled Notifications

### Using Hangfire

Schedule notifications for future delivery:

```csharp
BackgroundJob.Schedule(
    () => SendNotification(...),
    TimeSpan.FromHours(24)
);
```

### Recurring Notifications

```csharp
RecurringJob.AddOrUpdate(
    "daily-digest",
    () => SendDailyDigest(),
    Cron.Daily(9) // 9 AM daily
);
```

## Monitoring & Alerting

### Key Metrics to Monitor

1. **Queue Depth**: Alert if > 1000 messages
2. **Processing Time**: Alert if > 5 seconds average
3. **Failure Rate**: Alert if > 5%
4. **Circuit Breaker Opens**: Alert on each open
5. **DLQ Depth**: Alert if > 100 messages

### Logging

Structured logging with correlation IDs:

```csharp
_logger.LogInformation(
    "Notification {NotificationId} sent to {RecipientId}",
    notificationId,
    recipientId
);
```

### Application Insights (Optional)

Add Application Insights for advanced monitoring:

```csharp
services.AddApplicationInsightsTelemetry();
```

## Security Best Practices

### 1. API Authentication

Implement JWT authentication:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { ... });
```

### 2. Secret Management

Use Azure Key Vault or AWS Secrets Manager:

```csharp
builder.Configuration.AddAzureKeyVault(
    new Uri(keyVaultUrl),
    new DefaultAzureCredential()
);
```

### 3. Input Validation

FluentValidation is already implemented:

```csharp
RuleFor(x => x.RecipientEmail)
    .EmailAddress()
    .When(x => x.Type == NotificationType.Email);
```

### 4. Rate Limiting

Prevent abuse with rate limiting:

```csharp
options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
    // 100 requests per minute
);
```

## Performance Optimization

### 1. Database Indexing

Already configured in DbContext:

```csharp
entity.HasIndex(e => e.RecipientId);
entity.HasIndex(e => e.Status);
entity.HasIndex(e => e.DeduplicationKey).IsUnique();
entity.HasIndex(e => new { e.Status, e.Type });
```

### 2. Connection Pooling

EF Core and RabbitMQ use connection pooling by default.

### 3. Async All The Way

All I/O operations use async/await:

```csharp
await _notificationRepository.AddAsync(notification, cancellationToken);
await _unitOfWork.SaveChangesAsync(cancellationToken);
await _messageQueue.PublishAsync(queueName, notification, priority, cancellationToken);
```

### 4. Caching Strategy

- Cache frequently accessed data (templates, preferences)
- Use appropriate TTL values
- Implement cache-aside pattern

## Deployment Strategies

### Blue-Green Deployment

1. Deploy new version to "green" environment
2. Test thoroughly
3. Switch traffic to green
4. Keep blue as rollback option

### Canary Deployment

1. Deploy to 10% of workers
2. Monitor metrics
3. Gradually increase to 50%, then 100%

### Rolling Updates

For Kubernetes:

```yaml
strategy:
  type: RollingUpdate
  rollingUpdate:
    maxSurge: 1
    maxUnavailable: 0
```

## Troubleshooting Guide

### Issue: Notifications not sending

1. Check RabbitMQ queues have messages
2. Verify workers are running
3. Check worker logs for errors
4. Inspect database for notification status

### Issue: High failure rate

1. Check external service status (SendGrid, Twilio, FCM)
2. Verify API credentials are valid
3. Check circuit breaker status
4. Review error messages in database

### Issue: Slow processing

1. Check queue depth
2. Scale up workers
3. Check database performance
4. Verify network latency

### Issue: Duplicate notifications

1. Ensure DeduplicationKey is used
2. Check for retry logic issues
3. Verify queue acknowledge/reject logic

## Testing Strategy

### Unit Tests

Test business logic in isolation:

```csharp
[Fact]
public async Task SendNotification_WithValidData_ReturnsNotificationId()
{
    // Arrange
    var service = CreateNotificationService();
    
    // Act
    var id = await service.SendNotificationAsync(...);
    
    // Assert
    Assert.NotEqual(Guid.Empty, id);
}
```

### Integration Tests

Test with real dependencies:

```csharp
[Fact]
public async Task EmailWorker_ProcessesQueue_Successfully()
{
    // Use TestContainers for RabbitMQ and SQL Server
}
```

### Load Tests

Use k6 or JMeter:

```javascript
import http from 'k6/http';

export default function() {
  http.post('http://localhost:5000/api/notifications', JSON.stringify({
    type: 1,
    recipientEmail: 'test@example.com',
    subject: 'Load Test',
    content: 'Testing...'
  }));
}
```

## Cost Optimization

### 1. Right-Size Resources

- Don't over-provision workers
- Use autoscaling based on queue depth

### 2. Batch Where Possible

- Reduces API calls
- Lower per-message cost

### 3. Cache Effectively

- Reduces database queries
- Faster response times

### 4. Use Appropriate Tiers

- SendGrid: Choose plan based on volume
- Twilio: Use messaging service for better rates
- Firebase: Free up to 10M messages/month

## Future Enhancements

1. **Webhook Support**: Delivery status callbacks
2. **A/B Testing**: Template variants
3. **Analytics Dashboard**: Real-time metrics
4. **AI-Powered**: Optimal send time prediction
5. **Multi-Region**: Geographic distribution
6. **Backup Providers**: Automatic failover
7. **Rich Content**: Images, attachments
8. **Two-Way Communication**: SMS replies
9. **Personalization Engine**: ML-based content
10. **GDPR Compliance**: Data retention policies
