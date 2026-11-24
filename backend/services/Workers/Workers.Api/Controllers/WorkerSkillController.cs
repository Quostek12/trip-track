using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Workers.Api.Context;
using Workers.Api.DTOs;
using Workers.Api.Models;

namespace Workers.Api.Controllers;

[ApiController]
[Route("/skills")]
public class WorkerSkillController : ControllerBase
{
    private readonly WorkersDbContext _context;
    
    public WorkerSkillController(WorkersDbContext context)
    {
        _context = context;
    }

    [HttpGet("{workerId:guid}")]
    public async Task<ActionResult<IEnumerable<WorkerSkillDTOResponse>>> GetWorkerSkills([FromRoute] Guid workerId)
    {
        var query = _context.WorkerSkills.Where(ws => ws.WorkerId == workerId).Select(ws =>
            new WorkerSkillDTOResponse(ws.Id, ws.WorkerId, ws.SkillName, ws.ValidUntil));

        return await query.ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult> AddSkillToWorker([FromBody] WorkerSkillDTORequest body)
    {
        if (body.ValidUntil < DateTime.UtcNow) return BadRequest("Licencja wygasła!!");
        
        var worker = await _context.Workers.AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == body.WorkerId, HttpContext.RequestAborted);
        if (worker is null) return NotFound("Nie ma takiego Workera!!");
        if (!worker.IsActive) return BadRequest("Worker jest nieaktywny!");

        var licenseQuery = await _context.WorkerSkills.AnyAsync(ws => ws.LicenseNumber == body.LicenseNumber);
        if (licenseQuery) return BadRequest("Licencja została już wykorzystana");

        var newSkill = new WorkerSkill
        {
            Id = Guid.NewGuid(),
            WorkerId = body.WorkerId,
            SkillName = body.SkillName,
            LicenseNumber = body.LicenseNumber,
            ValidUntil = body.ValidUntil
        };

        await _context.WorkerSkills.AddAsync(newSkill, HttpContext.RequestAborted);
        await _context.SaveChangesAsync(HttpContext.RequestAborted);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSkill([FromRoute] Guid id)
    {
        var query = await _context.WorkerSkills.FindAsync(id);
        if (query == null) return BadRequest("Nie ma takiej umiejętności!");

        _context.WorkerSkills.Remove(query);
        await _context.SaveChangesAsync();

        return Ok();
    }
}