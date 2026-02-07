-- Notification Service Database Schema
-- Run this script to manually create the database schema

USE master;
GO

-- Create database if not exists
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'NotificationService')
BEGIN
    CREATE DATABASE NotificationService;
END
GO

USE NotificationService;
GO

-- Notifications Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Notifications')
BEGIN
    CREATE TABLE Notifications (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        [Type] INT NOT NULL,
        [Status] INT NOT NULL,
        Priority INT NOT NULL DEFAULT 2,
        
        RecipientId NVARCHAR(100) NOT NULL,
        RecipientEmail NVARCHAR(256) NOT NULL,
        RecipientPhone NVARCHAR(20) NULL,
        RecipientDeviceToken NVARCHAR(500) NULL,
        
        TemplateId UNIQUEIDENTIFIER NULL,
        TemplateData NVARCHAR(MAX) NULL,
        
        [Subject] NVARCHAR(500) NULL,
        Content NVARCHAR(MAX) NULL,
        
        ExternalId NVARCHAR(100) NULL,
        ErrorMessage NVARCHAR(MAX) NULL,
        RetryCount INT NOT NULL DEFAULT 0,
        MaxRetries INT NOT NULL DEFAULT 3,
        
        ScheduledAt DATETIME2 NULL,
        SentAt DATETIME2 NULL,
        DeliveredAt DATETIME2 NULL,
        
        DeduplicationKey NVARCHAR(100) NULL,
        BatchId NVARCHAR(50) NULL,
        
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt DATETIME2 NULL,
        CreatedBy NVARCHAR(256) NULL,
        UpdatedBy NVARCHAR(256) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        
        CONSTRAINT FK_Notifications_Templates FOREIGN KEY (TemplateId) 
            REFERENCES Templates(Id) ON DELETE SET NULL
    );
    
    CREATE INDEX IX_Notifications_RecipientId ON Notifications(RecipientId);
    CREATE INDEX IX_Notifications_Status ON Notifications([Status]);
    CREATE INDEX IX_Notifications_Type ON Notifications([Type]);
    CREATE INDEX IX_Notifications_Priority ON Notifications(Priority);
    CREATE INDEX IX_Notifications_ScheduledAt ON Notifications(ScheduledAt);
    CREATE INDEX IX_Notifications_Status_Type ON Notifications([Status], [Type]);
    CREATE UNIQUE INDEX IX_Notifications_DeduplicationKey ON Notifications(DeduplicationKey) 
        WHERE DeduplicationKey IS NOT NULL AND IsDeleted = 0;
END
GO

-- NotificationAttempts Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'NotificationAttempts')
BEGIN
    CREATE TABLE NotificationAttempts (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        NotificationId UNIQUEIDENTIFIER NOT NULL,
        [Status] INT NOT NULL,
        
        ExternalId NVARCHAR(100) NULL,
        Response NVARCHAR(MAX) NULL,
        ErrorMessage NVARCHAR(MAX) NULL,
        
        AttemptedAt DATETIME2 NOT NULL,
        AttemptNumber INT NOT NULL,
        
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt DATETIME2 NULL,
        CreatedBy NVARCHAR(256) NULL,
        UpdatedBy NVARCHAR(256) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0,
        
        CONSTRAINT FK_NotificationAttempts_Notifications FOREIGN KEY (NotificationId) 
            REFERENCES Notifications(Id) ON DELETE CASCADE
    );
    
    CREATE INDEX IX_NotificationAttempts_NotificationId ON NotificationAttempts(NotificationId);
    CREATE INDEX IX_NotificationAttempts_Status ON NotificationAttempts([Status]);
    CREATE INDEX IX_NotificationAttempts_NotificationId_AttemptNumber 
        ON NotificationAttempts(NotificationId, AttemptNumber);
END
GO

-- Templates Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Templates')
BEGIN
    CREATE TABLE Templates (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        [Name] NVARCHAR(200) NOT NULL,
        Code NVARCHAR(100) NOT NULL,
        [Type] INT NOT NULL,
        [Language] INT NOT NULL,
        
        [Subject] NVARCHAR(500) NULL,
        Content NVARCHAR(MAX) NOT NULL,
        
        Variables NVARCHAR(MAX) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        [Version] INT NOT NULL DEFAULT 1,
        
        [Description] NVARCHAR(MAX) NULL,
        
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt DATETIME2 NULL,
        CreatedBy NVARCHAR(256) NULL,
        UpdatedBy NVARCHAR(256) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0
    );
    
    CREATE INDEX IX_Templates_Code ON Templates(Code);
    CREATE INDEX IX_Templates_Type ON Templates([Type]);
    CREATE INDEX IX_Templates_IsActive ON Templates(IsActive);
    CREATE UNIQUE INDEX IX_Templates_Code_Language_Version 
        ON Templates(Code, [Language], [Version]) WHERE IsDeleted = 0;
END
GO

-- UserPreferences Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserPreferences')
BEGIN
    CREATE TABLE UserPreferences (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        UserId NVARCHAR(100) NOT NULL,
        NotificationType INT NOT NULL,
        
        IsEnabled BIT NOT NULL DEFAULT 1,
        QuietHoursStart TIME NULL,
        QuietHoursEnd TIME NULL,
        
        MaxNotificationsPerHour INT NULL,
        MaxNotificationsPerDay INT NULL,
        
        TimeZone NVARCHAR(50) NULL,
        
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt DATETIME2 NULL,
        CreatedBy NVARCHAR(256) NULL,
        UpdatedBy NVARCHAR(256) NULL,
        IsDeleted BIT NOT NULL DEFAULT 0
    );
    
    CREATE INDEX IX_UserPreferences_UserId ON UserPreferences(UserId);
    CREATE UNIQUE INDEX IX_UserPreferences_UserId_NotificationType 
        ON UserPreferences(UserId, NotificationType) WHERE IsDeleted = 0;
END
GO

-- Insert sample templates
IF NOT EXISTS (SELECT * FROM Templates WHERE Code = 'welcome-email')
BEGIN
    INSERT INTO Templates (Id, [Name], Code, [Type], [Language], [Subject], Content, Variables, IsActive, [Version], CreatedAt)
    VALUES 
    (NEWID(), 'Welcome Email', 'welcome-email', 1, 1, 
     'Welcome to {{appName}}!', 
     '<html><body><h1>Hello {{userName}}!</h1><p>Welcome to {{appName}}. We''re excited to have you on board.</p><p><a href="{{activationLink}}">Activate your account</a></p></body></html>',
     '["userName", "appName", "activationLink"]',
     1, 1, GETUTCDATE()),
     
    (NEWID(), 'Order Confirmation', 'order-confirmation', 1, 1,
     'Order {{orderId}} Confirmed',
     '<html><body><h1>Thank you for your order!</h1><p>Order ID: {{orderId}}</p><p>Total: {{totalAmount}}</p><p><a href="{{trackingLink}}">Track your order</a></p></body></html>',
     '["orderId", "totalAmount", "trackingLink"]',
     1, 1, GETUTCDATE()),
     
    (NEWID(), 'Password Reset', 'password-reset', 1, 1,
     'Reset Your Password',
     '<html><body><h1>Password Reset Request</h1><p>Click the link below to reset your password:</p><p><a href="{{resetLink}}">Reset Password</a></p><p>This link expires in {{expiryMinutes}} minutes.</p></body></html>',
     '["resetLink", "expiryMinutes"]',
     1, 1, GETUTCDATE());
END
GO

-- Insert sample SMS templates
IF NOT EXISTS (SELECT * FROM Templates WHERE Code = 'sms-verification')
BEGIN
    INSERT INTO Templates (Id, [Name], Code, [Type], [Language], [Subject], Content, Variables, IsActive, [Version], CreatedAt)
    VALUES 
    (NEWID(), 'SMS Verification Code', 'sms-verification', 2, 1,
     NULL,
     'Your verification code is {{code}}. Valid for {{expiryMinutes}} minutes.',
     '["code", "expiryMinutes"]',
     1, 1, GETUTCDATE()),
     
    (NEWID(), 'SMS Order Update', 'sms-order-update', 2, 1,
     NULL,
     'Your order {{orderId}} has been {{status}}. Track here: {{trackingLink}}',
     '["orderId", "status", "trackingLink"]',
     1, 1, GETUTCDATE());
END
GO

PRINT 'Database schema created successfully!';
