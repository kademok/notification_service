using NotificationService.Core.Common;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Entities;

public class Template : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty; // Unique identifier
    public NotificationType Type { get; set; }
    public TemplateLanguage Language { get; set; }
    
    public string? Subject { get; set; } // For email templates
    public string Content { get; set; } = string.Empty; // HTML for email, text for SMS
    
    public string? Variables { get; set; } // JSON array of variable names
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
    
    public string? Description { get; set; }
}
