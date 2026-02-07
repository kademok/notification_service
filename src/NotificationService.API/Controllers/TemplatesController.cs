using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.DTOs;
using NotificationService.Core.Entities;
using NotificationService.Core.Enums;
using NotificationService.Core.Interfaces;

namespace NotificationService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TemplatesController : ControllerBase
{
    private readonly ITemplateService _templateService;
    private readonly ILogger<TemplatesController> _logger;

    public TemplatesController(
        ITemplateService templateService,
        ILogger<TemplatesController> logger)
    {
        _templateService = templateService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateTemplate([FromBody] CreateTemplateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var template = new Template
            {
                Name = request.Name,
                Code = request.Code,
                Type = request.Type,
                Language = request.Language,
                Subject = request.Subject,
                Content = request.Content,
                Variables = request.Variables,
                Description = request.Description
            };

            var created = await _templateService.CreateTemplateAsync(template, cancellationToken);

            return Ok(new { Id = created.Id, Message = "Template created successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating template");
            return StatusCode(500, new { Error = "An error occurred while processing your request" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Template>> GetTemplate(Guid id, CancellationToken cancellationToken)
    {
        var template = await _templateService.GetTemplateByIdAsync(id, cancellationToken);

        if (template == null)
            return NotFound();

        return Ok(template);
    }

    [HttpGet("code/{code}")]
    public async Task<ActionResult<Template>> GetTemplateByCode(string code, [FromQuery] TemplateLanguage language = TemplateLanguage.English, CancellationToken cancellationToken = default)
    {
        var template = await _templateService.GetTemplateAsync(code, language, cancellationToken);

        if (template == null)
            return NotFound();

        return Ok(template);
    }

    [HttpGet("type/{type}")]
    public async Task<ActionResult<IEnumerable<Template>>> GetTemplatesByType(NotificationType type, CancellationToken cancellationToken)
    {
        var templates = await _templateService.GetTemplatesByTypeAsync(type, cancellationToken);
        return Ok(templates);
    }
}
