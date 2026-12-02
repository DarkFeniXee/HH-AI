using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using hr_api.Services;
using hr_api.Models;

namespace hr_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CandidatesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAiService _aiService;

    public CandidatesController(AppDbContext context, IAiService aiService)
    {
        _context = context;
        _aiService = aiService;
    }

    // Импорт резюме текстом или из расширения браузера (с hh.ru) + авто-скоринг
    [HttpPost("evaluate")]
    public async Task<IActionResult> ImportAndEvaluate([FromBody] EvaluateCandidateRequest request)
    {
        var vacancy = await _context.Vacancies.FindAsync(request.VacancyId);
        if (vacancy == null) return NotFound("Вакансия не найдена");

        var candidate = new Candidate
        {
            FullName = request.FullName,
            Email = request.Email,
            Telegram = request.Telegram,
            Whatsapp = request.Whatsapp,
            HhResumeUrl = request.HhResumeUrl,
            RawResume = request.RawResume,
            CreatedAt = DateTime.UtcNow
        };

        _context.Candidates.Add(candidate);
        await _context.SaveChangesAsync();

        var aiResult = await _aiService.EvaluateCandidateAsync(
            vacancy.ParsedCriteria ?? vacancy.RawDescription,
            candidate.RawResume,
            vacancy.Language ?? "ru"
        );

        var evaluation = new Evaluation
        {
            VacancyId = vacancy.Id,
            CandidateId = candidate.Id,
            RelevanceScore = aiResult.Score,
            AiSummary = aiResult.Summary,
            Status = "new"
        };

        _context.Evaluations.Add(evaluation);
        await _context.SaveChangesAsync();

        return Ok(new { Candidate = candidate, Evaluation = evaluation });
    }

    // Список откликов по конкретной вакансии
    [HttpGet("by-vacancy/{vacancyId}")]
    public async Task<IActionResult> GetByVacancy(int vacancyId)
    {
        var list = await _context.Evaluations
            .Where(e => e.VacancyId == vacancyId)
            .Include(e => e.Candidate)
            .OrderByDescending(e => e.RelevanceScore)
            .Select(e => new
            {
                e.Id,
                e.RelevanceScore,
                e.AiSummary,
                e.RecruiterNotes,
                e.CoverLetter,
                e.Status,
                Candidate = new
                {
                    e.Candidate.Id,
                    e.Candidate.FullName,
                    e.Candidate.Email,
                    e.Candidate.Telegram,
                    e.Candidate.Whatsapp,
                    e.Candidate.HhResumeUrl
                }
            })
            .ToListAsync();

        return Ok(list);
    }
}

public record EvaluateCandidateRequest(
    int VacancyId,
    string FullName,
    string RawResume,
    string? Email,
    string? Telegram,
    string? Whatsapp,
    string? HhResumeUrl
);