using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Workers.Api.Context;
using Workers.Api.DTOs;

namespace Workers.Api.Controllers;

[ApiController]
[Route("")]
public class WorkerController : ControllerBase
{
    private readonly WorkersDbContext _context;

    public WorkerController(WorkersDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public ActionResult<IEnumerable<WorkerDTOResponse>> GetWorkers()
    {
        var query = _context.Workers.Select(w => new WorkerDTOResponse(w.Id, w.FirstName, w.LastName, w.Email, w.JobTitle, w.PhoneNumber, w.HiredAt, w.WorkerSchedules.Select(schedule => new WorkerScheduleDTOResponse(
                schedule.Id, schedule.WorkerId, schedule.Date, schedule.StartTime,
                schedule.EndTime, schedule.Type, schedule.AbsenceType)).ToList(),
            w.WorkerSkills.Select(skill => new WorkerSkillDTOResponse(
                skill.Id, skill.WorkerId, skill.SkillName, skill.ValidUntil)).ToList()));
        return Ok(query);
    }

    [HttpPost]
    public async Task<ActionResult<WorkerDTOResponse>> CreateWorker([FromBody] WorkerDTORequest request)
    {
        var query = await _context.Workers.Where(w => w.FirstName == request.FirstName && w.LastName == request.LastName)
            .FirstOrDefaultAsync();
        if (query != null) return BadRequest("Taki użytkownik już istnieje!");

        var worker = new Models.Worker
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            JobTitle = request.JobTitle,
            PhoneNumber = request.PhoneNumber,
            HiredAt = DateTime.UtcNow,
            IsActive = true
        };
        
        _context.Workers.Add(worker);
        await _context.SaveChangesAsync();
        return Ok(new WorkerDTOResponse(worker.Id, worker.FirstName, worker.LastName, worker.Email, worker.JobTitle, worker.PhoneNumber,  worker.HiredAt, worker.WorkerSchedules.Select(schedule => new WorkerScheduleDTOResponse(
                schedule.Id, schedule.WorkerId, schedule.Date, schedule.StartTime,
                schedule.EndTime, schedule.Type, schedule.AbsenceType)).ToList(),
            worker.WorkerSkills.Select(skill => new WorkerSkillDTOResponse(
                skill.Id, skill.WorkerId, skill.SkillName, skill.ValidUntil)).ToList()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkerDTOResponse>> GetWorkerById([FromRoute] Guid id)
    {
        var query = await _context.Workers.AsNoTracking().Include(w => w.WorkerSchedules).Include(w => w.WorkerSkills).AsSplitQuery().FirstOrDefaultAsync(w => w.Id == id);
        if (query == null) return NotFound("Nie ma takiego użytkownika!");
        
        return Ok(new WorkerDTOResponse(query.Id, query.FirstName, query.LastName, query.Email, query.JobTitle, query.PhoneNumber, query.HiredAt, query.WorkerSchedules.Select(schedule => new WorkerScheduleDTOResponse(
                schedule.Id, schedule.WorkerId, schedule.Date, schedule.StartTime,
                schedule.EndTime, schedule.Type, schedule.AbsenceType)).ToList(),
            query.WorkerSkills.Select(skill => new WorkerSkillDTOResponse(
                skill.Id, skill.WorkerId, skill.SkillName, skill.ValidUntil)).ToList()));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateWorker([FromRoute] Guid id, [FromBody] WorkerDTORequest request)
    {
        var query = await _context.Workers.FindAsync(id);
        if (query == null) return NotFound("Nie ma takiego użytkownika!");

        query.FirstName = request.FirstName;
        query.LastName = request.LastName;
        query.Email = request.Email;
        query.JobTitle = request.JobTitle;
        query.PhoneNumber = request.PhoneNumber;
        
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Workers.AnyAsync(r => r.Id == id))
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteWorker([FromRoute] Guid id)
    {
        var query = await _context.Workers.FindAsync(id);
        if (query is null) return NotFound("Nie ma takeigo użytkownika!");

        _context.Remove(query);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            return BadRequest("Coś poszło nie tak podczas usuwania!");
        }

        return NoContent();
    }
}