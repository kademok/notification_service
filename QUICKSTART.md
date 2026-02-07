# Quick Start Guide

## 1. Prerequisites Setup

### Install Required Software
```bash
# .NET 8 SDK
winget install Microsoft.DotNet.SDK.8

# Docker Desktop
winget install Docker.DockerDesktop

# (Optional) SQL Server Management Studio
winget install Microsoft.SQLServerManagementStudio
```

## 2. Get API Credentials

### SendGrid (Email)
1. Sign up at https://sendgrid.com
2. Create API Key in Settings → API Keys
3. Verify sender email in Settings → Sender Authentication

### Twilio (SMS)
1. Sign up at https://www.twilio.com
2. Get Account SID and Auth Token from Console
3. Get a phone number from Phone Numbers section

### Firebase (Push)
1. Go to https://console.firebase.google.com
2. Create a project
3. Go to Project Settings → Service Accounts
4. Generate new private key (downloads JSON file)

## 3. Quick Start with Docker

```bash
# Clone/Download the project
cd NotificationService

# Start infrastructure only
docker-compose up sqlserver rabbitmq redis -d

# Wait 30 seconds for SQL Server to initialize

# Update configuration files with your API keys
# Edit: src/NotificationService.API/appsettings.json
# Edit: src/NotificationService.EmailWorker/appsettings.json
# Edit: src/NotificationService.SmsWorker/appsettings.json
# Edit: src/NotificationService.PushWorker/appsettings.json

# Build and start all services
docker-compose up --build
```

## 4. Initialize Database

### Option A: Using EF Core Migrations

```bash
# Install EF Core tools
dotnet tool install --global dotnet-ef

# Navigate to API project
cd src/NotificationService.API

# Create migration
dotnet ef migrations add InitialCreate

# Apply migration
dotnet ef database update
```

### Option B: Using SQL Script

```bash
# Connect to SQL Server
sqlcmd -S localhost -U sa -P YourStrong@Password

# Run the schema script
:r database-schema.sql
GO
```

## 5. Test the API

### Check API is running
```bash
curl http://localhost:5000/api/notifications
```

### Send test email
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "test-user",
    "recipientEmail": "your-email@example.com",
    "subject": "Test Notification",
    "content": "<h1>Hello World!</h1>",
    "priority": 2
  }'
```

### Check notification status
```bash
# Replace {id} with the returned notification ID
curl http://localhost:5000/api/notifications/{id}
```

## 6. Access Management Dashboards

- **Swagger UI**: http://localhost:5000/swagger
- **Hangfire Dashboard**: http://localhost:5000/hangfire
- **RabbitMQ Management**: http://localhost:15672 (guest/guest)

## 7. View Logs

```bash
# API logs
docker-compose logs -f notification-api

# Worker logs
docker-compose logs -f email-worker
docker-compose logs -f sms-worker
docker-compose logs -f push-worker

# All logs
docker-compose logs -f
```

## 8. Stop Services

```bash
# Stop all services
docker-compose down

# Stop and remove volumes (WARNING: Deletes all data)
docker-compose down -v
```

## Common Issues

### SQL Server not starting
- Ensure you have enough memory (minimum 2GB for SQL Server)
- Check Docker Desktop settings

### Workers not processing
- Verify RabbitMQ is running: `docker-compose ps`
- Check queue has messages: http://localhost:15672
- Review worker logs for errors

### API key errors
- Double-check API keys in appsettings.json
- Ensure no extra spaces or quotes
- Verify keys are valid in provider dashboards

## Next Steps

1. Read [README.md](README.md) for detailed documentation
2. Review [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) for architecture details
3. Customize templates in the database
4. Set up monitoring and alerting
5. Implement authentication for production use

## Production Checklist

- [ ] Replace default passwords in connection strings
- [ ] Set up proper authentication (JWT/API Keys)
- [ ] Configure proper rate limiting
- [ ] Set up monitoring and alerting
- [ ] Implement backup strategy
- [ ] Use Azure Key Vault or AWS Secrets Manager
- [ ] Configure SSL/TLS certificates
- [ ] Set up CI/CD pipeline
- [ ] Load test the system
- [ ] Document runbooks for operations team
