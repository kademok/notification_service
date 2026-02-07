using NotificationService.Core.Entities;
using NotificationService.Core.Enums;

namespace NotificationService.Core.Interfaces;

public interface ITemplateService
{
    Task<Template?> GetTemplateAsync(string code, TemplateLanguage language, CancellationToken cancellationToken = default);
    Task<Template?> GetTemplateByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<string> RenderTemplateAsync(Template template, Dictionary<string, object> data, CancellationToken cancellationToken = default);
    Task<Template> CreateTemplateAsync(Template template, CancellationToken cancellationToken = default);
    Task<Template> UpdateTemplateAsync(Template template, CancellationToken cancellationToken = default);
    Task<IEnumerable<Template>> GetTemplatesByTypeAsync(NotificationType type, CancellationToken cancellationToken = default);
}
