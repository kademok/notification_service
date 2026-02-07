# API Examples Collection

## Base URL
```
http://localhost:5000
```

---

## 1. Send Email Notification

### Simple Email
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "subject": "Welcome to Our Service",
    "content": "<html><body><h1>Welcome!</h1><p>Thank you for joining us.</p></body></html>",
    "priority": 2
  }'
```

### Email with Template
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
      "appName": "MyApp",
      "activationLink": "https://myapp.com/activate?token=abc123"
    },
    "priority": 2
  }'
```

### Urgent Email
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "admin001",
    "recipientEmail": "admin@example.com",
    "subject": "URGENT: System Alert",
    "content": "<h1 style=\"color:red\">Critical System Alert</h1><p>Immediate action required.</p>",
    "priority": 4
  }'
```

### Scheduled Email
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "subject": "Reminder: Meeting Tomorrow",
    "content": "<p>Your meeting is scheduled for tomorrow at 10 AM.</p>",
    "priority": 2,
    "scheduledAt": "2026-02-08T10:00:00Z"
  }'
```

### Email with Idempotency
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "subject": "Order Confirmation",
    "content": "<p>Your order has been confirmed.</p>",
    "priority": 2,
    "deduplicationKey": "order-456-confirmation"
  }'
```

---

## 2. Send SMS Notification

### Simple SMS
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 2,
    "recipientId": "user123",
    "recipientPhone": "+1234567890",
    "content": "Your verification code is 123456. Valid for 10 minutes.",
    "priority": 3
  }'
```

### SMS with Template
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 2,
    "recipientId": "user123",
    "recipientPhone": "+1234567890",
    "templateCode": "sms-verification",
    "templateData": {
      "code": "789012",
      "expiryMinutes": "10"
    },
    "priority": 3
  }'
```

---

## 3. Send Push Notification

### Simple Push
```bash
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 3,
    "recipientId": "user123",
    "recipientDeviceToken": "fcm-device-token-here",
    "subject": "New Message",
    "content": "You have a new message from Jane.",
    "priority": 2
  }'
```

---

## 4. Batch Notifications

### Send to Multiple Recipients
```bash
curl -X POST http://localhost:5000/api/notifications/batch \
  -H "Content-Type: application/json" \
  -d '{
    "notifications": [
      {
        "type": 1,
        "recipientId": "user1",
        "recipientEmail": "user1@example.com",
        "subject": "Announcement",
        "content": "<p>Important announcement for all users.</p>",
        "priority": 2
      },
      {
        "type": 1,
        "recipientId": "user2",
        "recipientEmail": "user2@example.com",
        "subject": "Announcement",
        "content": "<p>Important announcement for all users.</p>",
        "priority": 2
      },
      {
        "type": 1,
        "recipientId": "user3",
        "recipientEmail": "user3@example.com",
        "subject": "Announcement",
        "content": "<p>Important announcement for all users.</p>",
        "priority": 2
      }
    ],
    "priority": 2,
    "batchId": "announcement-2026-02-07"
  }'
```

---

## 5. Query Notifications

### Get Notification by ID
```bash
curl http://localhost:5000/api/notifications/a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d
```

### Get All Notifications for User
```bash
curl http://localhost:5000/api/notifications/recipient/user123
```

---

## 6. Template Management

### Create Email Template
```bash
curl -X POST http://localhost:5000/api/templates \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Welcome Email V2",
    "code": "welcome-email-v2",
    "type": 1,
    "language": 1,
    "subject": "Welcome to {{appName}}!",
    "content": "<html><body><h1>Hello {{userName}}!</h1><p>Welcome aboard!</p></body></html>",
    "variables": "[\"userName\", \"appName\"]",
    "description": "Second version of welcome email with improved design"
  }'
```

### Create SMS Template
```bash
curl -X POST http://localhost:5000/api/templates \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Order Status Update",
    "code": "order-status-sms",
    "type": 2,
    "language": 1,
    "content": "Your order {{orderId}} is now {{status}}. Track: {{trackingUrl}}",
    "variables": "[\"orderId\", \"status\", \"trackingUrl\"]"
  }'
```

### Get Template by Code
```bash
curl http://localhost:5000/api/templates/code/welcome-email?language=1
```

### Get Template by ID
```bash
curl http://localhost:5000/api/templates/b2c3d4e5-f6a7-4b5c-8d9e-0f1a2b3c4d5e
```

### Get Templates by Type
```bash
# Get all email templates (type = 1)
curl http://localhost:5000/api/templates/type/1

# Get all SMS templates (type = 2)
curl http://localhost:5000/api/templates/type/2

# Get all push templates (type = 3)
curl http://localhost:5000/api/templates/type/3
```

---

## 7. User Preferences

### Set Email Preferences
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

### Disable SMS Notifications
```bash
curl -X POST http://localhost:5000/api/userpreferences \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "user123",
    "notificationType": 2,
    "isEnabled": false
  }'
```

### Get All User Preferences
```bash
curl http://localhost:5000/api/userpreferences/user123
```

### Get Specific Preference
```bash
# Get email preference (type = 1)
curl http://localhost:5000/api/userpreferences/user123/1
```

### Check if Can Send
```bash
curl http://localhost:5000/api/userpreferences/user123/1/can-send
```

---

## 8. Advanced Scenarios

### Multi-Channel Notification
```bash
# Send email
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 1,
    "recipientId": "user123",
    "recipientEmail": "user@example.com",
    "templateCode": "order-confirmation",
    "templateData": {"orderId": "12345", "totalAmount": "$99.99"},
    "priority": 2
  }'

# Send SMS
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 2,
    "recipientId": "user123",
    "recipientPhone": "+1234567890",
    "content": "Your order 12345 has been confirmed. Check your email for details.",
    "priority": 2
  }'

# Send push
curl -X POST http://localhost:5000/api/notifications \
  -H "Content-Type: application/json" \
  -d '{
    "type": 3,
    "recipientId": "user123",
    "recipientDeviceToken": "fcm-token",
    "subject": "Order Confirmed",
    "content": "Your order 12345 has been confirmed!",
    "priority": 2
  }'
```

---

## Response Examples

### Success Response
```json
{
  "id": "a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d",
  "message": "Notification queued successfully"
}
```

### Notification Status Response
```json
{
  "id": "a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d",
  "type": 1,
  "status": 3,
  "priority": 2,
  "recipientId": "user123",
  "subject": "Welcome to Our Service",
  "createdAt": "2026-02-07T10:30:00Z",
  "scheduledAt": null,
  "sentAt": "2026-02-07T10:30:05Z",
  "deliveredAt": "2026-02-07T10:30:10Z",
  "errorMessage": null
}
```

### Error Response
```json
{
  "error": "Notification blocked by user preferences"
}
```

---

## Status Codes

- `200 OK`: Request successful
- `400 Bad Request`: Invalid request data
- `404 Not Found`: Resource not found
- `429 Too Many Requests`: Rate limit exceeded
- `500 Internal Server Error`: Server error

---

## Notification Types

- `1`: Email
- `2`: SMS
- `3`: Push

## Priority Levels

- `1`: Low
- `2`: Normal (default)
- `3`: High
- `4`: Urgent

## Notification Statuses

- `1`: Queued
- `2`: Processing
- `3`: Sent
- `4`: Delivered
- `5`: Failed
- `6`: Bounced
- `7`: Cancelled

## Template Languages

- `1`: English
- `2`: French
- `3`: Spanish
- `4`: German
- `5`: Portuguese
