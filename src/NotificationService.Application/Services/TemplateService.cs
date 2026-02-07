using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;

namespace NotificationService.Application.Services;

public class TemplateService : ITemplateService
{
    private readonly IRepository<Template> _templateRepository;
    private readonly ICacheService _cacheService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<TemplateService> _logger;

    public TemplateService(
        IRepository<Template> templateRepository,
        ICacheService cacheService,
        IUnitOfWork unitOfWork,
        ILogger<TemplateService> logger)
    {
        _templateRepository = templateRepository;
        _cacheService = cacheService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Template?> GetTemplateAsync(string code, TemplateLanguage language, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"template:{code}:{language}";
        
        return await _cacheService.GetOrSetAsync(
            cacheKey,
            async () =>
            {
                var templates = await _templateRepository.FindAsync(
                    t => t.Code == code && t.Language == language && t.IsActive,
                    cancellationToken);
                
                // Get the latest version
                return templates.OrderByDescending(t => t.Version).FirstOrDefault();
            },
            TimeSpan.FromHours(2),
            cancellationToken);
    }

    public async Task<Template?> GetTemplateByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _templateRepository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<string> RenderTemplateAsync(Template template, Dictionary<string, object> data, CancellationToken cancellationToken = default)
    {
        try
        {
            var content = template.Content;

            // Simple template rendering using {{variableName}} syntax
            foreach (var kvp in data)
            {
                var placeholder = $"{{{{{kvp.Key}}}}}";
                content = content.Replace(placeholder, kvp.Value?.ToString() ?? string.Empty);
            }

            // Also support {{variable.property}} for nested objects
            var pattern = @"\{\{([^}]+)\}\}";
            content = Regex.Replace(content, pattern, match =>
            {
                var key = match.Groups[1].Value.Trim();
                
                if (key.Contains('.'))
                {
                    var parts = key.Split('.');
                    object? value = data.ContainsKey(parts[0]) ? data[parts[0]] : null;
                    
                    for (int i = 1; i < parts.Length && value != null; i++)
                    {
                        var prop = value.GetType().GetProperty(parts[i]);
                        value = prop?.GetValue(value);
                    }
                    
                    return value?.ToString() ?? string.Empty;
                }
                
                return data.ContainsKey(key) ? data[key]?.ToString() ?? string.Empty : match.Value;
            });

            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rendering template {TemplateId}", template.Id);
            throw;
        }
    }

    public async Task<Template> CreateTemplateAsync(Template template, CancellationToken cancellationToken = default)
    {
        template.Id = Guid.NewGuid();
        template.CreatedAt = DateTime.UtcNow;
        template.IsActive = true;
        
        await _templateRepository.AddAsync(template, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        _logger.LogInformation("Template created: {TemplateCode} ({TemplateId})", template.Code, template.Id);
        
        return template;
    }

    public async Task<Template> UpdateTemplateAsync(Template template, CancellationToken cancellationToken = default)
    {
        template.UpdatedAt = DateTime.UtcNow;
        
        await _templateRepository.UpdateAsync(template, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        // Invalidate cache
        var cacheKey = $"template:{template.Code}:{template.Language}";
        await _cacheService.RemoveAsync(cacheKey, cancellationToken);
        
        _logger.LogInformation("Template updated: {TemplateCode} ({TemplateId})", template.Code, template.Id);
        
        return template;
    }

    public async Task<IEnumerable<Template>> GetTemplatesByTypeAsync(NotificationType type, CancellationToken cancellationToken = default)
    {
        return await _templateRepository.FindAsync(
            t => t.Type == type && t.IsActive,
            cancellationToken);
    }
}
