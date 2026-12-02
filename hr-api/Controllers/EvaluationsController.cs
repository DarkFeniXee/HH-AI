using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using hr_api.Services;
using hr_api.Models;

namespace hr_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EvaluationsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAiService _aiService;

    public EvaluationsController(AppDbContext context, IAiService aiService)
    {
        _context = context;
        _aiService = aiService;
    }

    [HttpPatch("{id}/notes")]
    public async Task<IActionResult> UpdateNotes(int id, [FromBody] UpdateNotesRequest request)
    {
        var evaluation = await _context.Evaluations.FindAsync(id);
        if (evaluation == null) return NotFound();

        evaluation.RecruiterNotes = request.RecruiterNotes;
        await _context.SaveChangesAsync();

        return Ok(evaluation);
    }

    [HttpPost("{id}/generate-letter")]
    public async Task<IActionResult> GenerateLetter(int id, [FromBody] GenerateLetterRequest? request)
    {
        var evaluation = await _context.Evaluations
            .Include(e => e.Vacancy)
            .Include(e => e.Candidate)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evaluation == null) return NotFound();

        string letter = await _aiService.GenerateRecommendationLetterAsync(
            evaluation.Vacancy.RawDescription,
            evaluation.Candidate.RawResume,
            evaluation.RecruiterNotes,
            request?.TemplateStructure,
            evaluation.Vacancy.Language ?? "ru"
        );

        evaluation.CoverLetter = letter;
        await _context.SaveChangesAsync();

        return Ok(new { evaluation.Id, CoverLetter = letter });
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
    {
        var evaluation = await _context.Evaluations
            .Include(e => e.Vacancy)
            .Include(e => e.Candidate)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evaluation == null) return NotFound();

        evaluation.Status = request.Status;
        await _context.SaveChangesAsync();

        string templateType = request.Status == "invited" ? "invitation" : "rejection";
        var template = await _context.Templates
            .FirstOrDefaultAsync(t => t.Type == templateType && t.Language == (evaluation.Vacancy.Language ?? "ru"));

        string renderedMessage = string.Empty;
        if (template != null)
        {
            renderedMessage = template.Content
                .Replace("{{candidate_name}}", evaluation.Candidate.FullName)
                .Replace("{{vacancy_title}}", evaluation.Vacancy.Title);
        }

        return Ok(new
        {
            evaluation.Status,
            RenderedMessage = renderedMessage,
            Contacts = new
            {
                evaluation.Candidate.Email,
                evaluation.Candidate.Telegram,
                evaluation.Candidate.Whatsapp,
                evaluation.Candidate.HhResumeUrl
            }
        });
    }
}

public record UpdateNotesRequest(string RecruiterNotes);
public record GenerateLetterRequest(string? TemplateStructure);
public record UpdateStatusRequest(string Status);