using FluentValidation;
using NotificationService.Application.DTOs;
using NotificationService.Core.Enums;

namespace NotificationService.Application.Validators;

public class SendNotificationRequestValidator : AbstractValidator<SendNotificationRequest>
{
    public SendNotificationRequestValidator()
    {
        RuleFor(x => x.RecipientId)
            .NotEmpty()
            .WithMessage("RecipientId is required");

        RuleFor(x => x.RecipientEmail)
            .EmailAddress()
            .When(x => x.Type == NotificationType.Email && !string.IsNullOrEmpty(x.RecipientEmail))
            .WithMessage("Valid email address is required for email notifications");

        RuleFor(x => x.RecipientPhone)
            .NotEmpty()
            .When(x => x.Type == NotificationType.Sms)
            .WithMessage("Phone number is required for SMS notifications");

        RuleFor(x => x.RecipientDeviceToken)
            .NotEmpty()
            .When(x => x.Type == NotificationType.Push)
            .WithMessage("Device token is required for push notifications");

        RuleFor(x => x.Content)
            .NotEmpty()
            .When(x => string.IsNullOrEmpty(x.TemplateCode))
            .WithMessage("Content is required when template is not specified");

        RuleFor(x => x.Subject)
            .NotEmpty()
            .When(x => x.Type == NotificationType.Email && string.IsNullOrEmpty(x.TemplateCode))
            .WithMessage("Subject is required for email notifications when template is not specified");
    }
}

public class CreateTemplateRequestValidator : AbstractValidator<CreateTemplateRequest>
{
    public CreateTemplateRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .WithMessage("Template name is required and must not exceed 200 characters");

        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(100)
            .WithMessage("Template code is required and must not exceed 100 characters");

        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Template content is required");

        RuleFor(x => x.Subject)
            .NotEmpty()
            .When(x => x.Type == NotificationType.Email)
            .WithMessage("Subject is required for email templates");
    }
}

public class UpsertUserPreferenceRequestValidator : AbstractValidator<UpsertUserPreferenceRequest>
{
    public UpsertUserPreferenceRequestValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("UserId is required");

        RuleFor(x => x.MaxNotificationsPerHour)
            .GreaterThan(0)
            .When(x => x.MaxNotificationsPerHour.HasValue)
            .WithMessage("MaxNotificationsPerHour must be greater than 0");

        RuleFor(x => x.MaxNotificationsPerDay)
            .GreaterThan(0)
            .When(x => x.MaxNotificationsPerDay.HasValue)
            .WithMessage("MaxNotificationsPerDay must be greater than 0");
    }
}
