using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using hr_api.Models;

namespace hr_api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TemplatesController : ControllerBase
{
    private readonly AppDbContext _context;

    public TemplatesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? lang)
    {
        var query = _context.Templates.AsQueryable();
        if (!string.IsNullOrEmpty(lang))
        {
            query = query.Where(t => t.Language == lang);
        }

        return Ok(await query.ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Template template)
    {
        _context.Templates.Add(template);
        await _context.SaveChangesAsync();
        return Ok(template);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTemplateRequest request)
    {
        var template = await _context.Templates.FindAsync(id);
        if (template == null) return NotFound();

        template.Title = request.Title;
        template.Content = request.Content;
        await _context.SaveChangesAsync();

        return Ok(template);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var template = await _context.Templates.FindAsync(id);
        if (template == null) return NotFound();

        _context.Templates.Remove(template);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

public record UpdateTemplateRequest(string Title, string Content);