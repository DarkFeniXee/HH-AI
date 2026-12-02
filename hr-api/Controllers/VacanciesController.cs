using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using hr_api.Models;
using hr_api.Services;

namespace hr_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VacanciesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAiService _aiService;

    public VacanciesController(AppDbContext context, IAiService aiService)
    {
        _context = context;
        _aiService = aiService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var vacancies = await _context.Vacancies
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();
        return Ok(vacancies);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var vacancy = await _context.Vacancies.FindAsync(id);
        return vacancy == null ? NotFound() : Ok(vacancy);
    }

    [HttpPost("analyze")]
    public async Task<IActionResult> CreateAndAnalyze([FromBody] CreateVacancyRequest request)
    {
        string parsedCriteriaJson = await _aiService.AnalyzeVacancyAsync(request.RawDescription, request.Language);

        var vacancy = new Vacancy
        {
            Title = request.Title,
            RawDescription = request.RawDescription,
            ParsedCriteria = parsedCriteriaJson,
            Language = request.Language ?? "ru",
            CreatedAt = DateTime.UtcNow
        };

        _context.Vacancies.Add(vacancy);
        await _context.SaveChangesAsync();

        return Ok(vacancy);
    }

    [HttpPut("{id}/criteria")]
    public async Task<IActionResult> UpdateCriteria(int id, [FromBody] UpdateCriteriaRequest request)
    {
        var vacancy = await _context.Vacancies.FindAsync(id);
        if (vacancy == null) return NotFound();

        vacancy.ParsedCriteria = request.ParsedCriteriaJson;
        await _context.SaveChangesAsync();

        return Ok(vacancy);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var vacancy = await _context.Vacancies.FindAsync(id);
        if (vacancy == null) return NotFound();

        _context.Vacancies.Remove(vacancy);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

public record CreateVacancyRequest(string Title, string RawDescription, string? Language);
public record UpdateCriteriaRequest(string ParsedCriteriaJson);