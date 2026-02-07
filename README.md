# Notification Service

A robust, scalable, enterprise-grade notification service built with .NET 8 that supports Email, SMS, and Push notifications with advanced features like templates, user preferences, scheduling, and comprehensive monitoring.

## 🚀 Features

### Core Capabilities
- **Multi-Channel Support**: Email (SendGrid), SMS (Twilio), and Push Notifications (Firebase Cloud Messaging)
- **Async Processing**: Non-blocking API with message queue-based processing
- **Template Engine**: Dynamic template rendering with variable substitution and multi-language support
- **User Preferences**: Per-user notification preferences with quiet hours and frequency limits
- **Scheduled Notifications**: Support for delayed/scheduled notifications using Hangfire
- **Batch Processing**: Efficient bulk notification sending

### Scalability & Reliability
- **Message Queue**: RabbitMQ with priority queues and dead letter handling
- **Horizontal Scaling**: Multiple worker instances per notification type
- **Retry Logic**: Exponential backoff strategy for failed notifications
- **Circuit Breaker**: Polly-based circuit breaker to handle external service failures
- **Idempotency**: Deduplication keys to prevent duplicate notifications
- **Rate Limiting**: Built-in API rate limiting

### Monitoring & Observability
- **Status Tracking**: Comprehensive notification status lifecycle (Queued → Processing → Sent → Delivered/Failed)
- **Attempt History**: Detailed logging of all delivery attempts
- **Hangfire Dashboard**: Visual monitoring of scheduled jobs and background processing
- **Structured Logging**: Serilog with file and console outputs

## 🏗 Architecture

```
┌─────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│  Client Apps    │────▶│  Notification    │────▶│   RabbitMQ      │
│                 │     │      API         │     │   (Queues)      │
└─────────────────┘     └──────────────────┘     └─────────────────┘
                              │                            │
                              ▼                            ▼
                        ┌──────────────┐         ┌─────────────────┐
                        │   SQL Server │         │  Email Worker   │
                        │   (Database) │         │  SMS Worker     │
                        │              │         │  Push Worker    │
                        └──────────────┘         └─────────────────┘
                              │                            │
                              ▼                            ▼
                        ┌──────────────┐         ┌─────────────────┐
                        │    Redis     │         │  SendGrid       │
                        │   (Cache)    │         │  Twilio         │
                        └──────────────┘         │  Firebase       │
                                                 └─────────────────┘
```

## 📦 Project Structure

```
NotificationService/
├── src/
│   ├── NotificationService.Core/          # Domain entities, enums, interfaces
│   ├── NotificationService.Application/   # Business logic, services, DTOs
│   ├── NotificationService.Infrastructure/# Data access, external services
│   ├── NotificationService.API/           # REST API controllers
│   ├── NotificationService.EmailWorker/   # Email processing worker
│   ├── NotificationService.SmsWorker/     # SMS processing worker
│   └── NotificationService.PushWorker/    # Push notification worker
├── docker-compose.yml
└── README.md
```

## 🛠 Technology Stack

- **.NET 8**: Latest .NET framework
- **ASP.NET Core Web API**: RESTful API
- **Entity Framework Core**: ORM with SQL Server
- **RabbitMQ**: Message queue for async processing
- **Redis**: Distributed caching
- **Polly**: Resilience and transient fault-handling
- **Hangfire**: Background job processing and scheduling
- **Serilog**: Structured logging
- **FluentValidation**: Request validation
- **SendGrid**: Email delivery
- **Twilio**: SMS delivery
- **Firebase Cloud Messaging**: Push notifications

## 🚦 Getting Started

### Prerequisites

- .NET 8 SDK
- Docker Desktop (for containerized deployment)
- SQL Server (or use Docker)
- RabbitMQ (or use Docker)
- Redis (or use Docker)
- SendGrid API Key
- Twilio Account (SID, Auth Token, Phone Number)
- Firebase Service Account JSON

### Configuration

1. **Update appsettings.json** in each project with your credentials:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=NotificationService;...",
    "Redis": "localhost:6379",
    "RabbitMQ": "amqp://guest:guest@localhost:5672"
  },
  "SendGrid": {
    "ApiKey": "YOUR_SENDGRID_API_KEY",
    "FromEmail": "noreply@yourapp.com",
    "FromName": "Your App"
  },
  "Twilio": {
    "AccountSid": "YOUR_TWILIO_ACCOUNT_SID",
    "AuthToken": "YOUR_TWILIO_AUTH_TOKEN",
    "FromNumber": "+1234567890"
  },
  "Firebase": {
    "CredentialsPath": "firebase-credentials.json"
  }
}
```

2. **Place Firebase credentials** file in the worker project root

### Running with Docker Compose

```bash
# Build and start all services
docker-compose up --build

# Run in detached mode
docker-compose up -d

# View logs
docker-compose logs -f

# Stop services
docker-compose down
```

### Running Locally

```bash
# Start infrastructure services
docker-compose up sqlserver rabbitmq redis -d

# Run database migrations
cd src/NotificationService.API
dotnet ef database update

# Start API
dotnet run --project src/NotificationService.API

# Start workers (in separate terminals)
dotnet run --project src/NotificationService.EmailWorker
dotnet run --project src/NotificationService.SmsWorker
dotnet run --project src/NotificationService.PushWorker
```

## 📚 API Endpoints

### Notifications

- `POST /api/notifications` - Send a single notification
- `POST /api/notifications/batch` - Send batch notifications
- `GET /api/notifications/{id}` - Get notification status
- `GET /api/notifications/recipient/{recipientId}` - Get user's notifications

### Templates

- `POST /api/templates` - Create a new template
- `GET /api/templates/{id}` - Get template by ID
- `GET /api/templates/code/{code}` - Get template by code
- `GET /api/templates/type/{type}` - Get templates by type

### User Preferences

- `POST /api/userpreferences` - Create/update user preference
- `GET /api/userpreferences/{userId}` - Get user preferences
- `GET /api/userpreferences/{userId}/{type}` - Get specific preference
- `GET /api/userpreferences/{userId}/{type}/can-send` - Check if can send

## 🔍 Example Usage

### Send an Email Notification

```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "subject": "Welcome!",
    "content": "<h1>Welcome to our service!</h1>",
    "priority": 2
  }'
```

### Send Using a Template

```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "templateCode": "welcome-email",
    "templateData": {
      "userName": "John Doe",
      "activationLink": "https://example.com/activate"
    },
    "priority": 2
  }'
```

### Set User Preferences

```bash
curl -X POST http://localhost:5000/api/userpreferences \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "user123",
    "notificationType": 1,
    "isEnabled": true,
    "quietHoursStart": "22:00:00",
    "quietHoursEnd": "08:00:00",
    "maxNotificationsPerHour": 5,
    "maxNotificationsPerDay": 20,
    "timeZone": "America/New_York"
  }'
```

## 📊 Monitoring

- **Hangfire Dashboard**: http://localhost:5000/hangfire
- **RabbitMQ Management**: http://localhost:15672 (guest/guest)
- **Logs**: Check `logs/` directory in each service

## 🔐 Security Considerations

- **API Authentication**: Implement JWT or API key authentication (not included)
- **Secret Management**: Use Azure Key Vault or similar for production
- **Rate Limiting**: Already configured per-client rate limiting
- **Input Validation**: FluentValidation for all API requests

## 🚀 Performance Optimization

- **Caching**: Templates and user preferences cached in Redis
- **Connection Pooling**: Database and RabbitMQ connections pooled
- **Batch Processing**: External APIs support bulk operations
- **Horizontal Scaling**: Deploy multiple worker instances
- **Priority Queues**: Urgent notifications processed first

## 📈 Scaling Guidelines

1. **Worker Scaling**: Scale workers based on queue depth
2. **Database**: Consider read replicas for reporting queries
3. **Message Queue**: Use RabbitMQ clustering for high availability
4. **Cache**: Use Redis Cluster for distributed caching
5. **API**: Deploy multiple API instances behind load balancer

## 🧪 Testing

```bash
# Run tests (create test project as needed)
dotnet test

# Load testing
# Use tools like k6, JMeter, or Artillery
```

## 📝 License

This project is licensed under the MIT License.

## 🤝 Contributing

Contributions welcome! Please follow standard .NET coding conventions.

## 📧 Support

For issues and questions, please create an issue in the repository.
