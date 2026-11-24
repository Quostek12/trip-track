using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Workers.Api.Context;
using Workers.Api.DTOs;
using Workers.Api.Models;

namespace Workers.Api.Controllers;

[ApiController]
[Route("schedule")]
public class WorkerScheduleController : ControllerBase
{
    private readonly WorkersDbContext _context;

    public WorkerScheduleController(WorkersDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public ActionResult<IEnumerable<WorkerScheduleDTOResponse>> GetAll()
    {
        var query = _context.WorkerSchedules.Select(ws => new WorkerScheduleDTOResponse(ws.Id, ws.WorkerId, ws.Date, ws.StartTime, ws.EndTime, ws.Type, ws.AbsenceType));
        return Ok(query.ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkerScheduleDTOResponse>> Get(Guid id)
    {
        var query = await _context.WorkerSchedules.Select(ws => new WorkerScheduleDTOResponse(ws.Id, ws.WorkerId, ws.Date, ws.StartTime, ws.EndTime, ws.Type, ws.AbsenceType)).FirstOrDefaultAsync(ws => ws.Id == id);
        if (query == null) return NotFound("Nie ma takiego grafiku!!");
        
        return Ok(query);
    }

    [HttpPost]
    public async Task<ActionResult<WorkerScheduleDTOResponse>> CreateSchedule(
        [FromBody] WorkerScheduleDTORequest schedule)
    {
        if (!IsScheduleCorrect(schedule)) return BadRequest("Podany grafik jest niepoprawny!!");
        
        if (!await _context.Workers.AnyAsync(w => w.Id == schedule.WorkerId && w.IsActive))
            return BadRequest("Worker nie istnieje lub jest nieaktywny!");

        var query = await _context.WorkerSchedules.AnyAsync(ws => ws.WorkerId == schedule.WorkerId && schedule.EndTime.CompareTo(ws.StartTime) > 0 && ws.EndTime.CompareTo(schedule.StartTime) > 0);
        if (query) return BadRequest("Grafik koliduje!!");


        var newSchedule = new WorkerSchedule
        {
            Id = Guid.NewGuid(),
            WorkerId = schedule.WorkerId,
            Date = DateTime.UtcNow,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            Type = schedule.Type,
            AbsenceType = schedule.AbsenceType
        };
        await _context.WorkerSchedules.AddAsync(newSchedule);
        await _context.SaveChangesAsync();
        
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var query =  await _context.WorkerSchedules.FindAsync(id);
        if (query is null) return BadRequest("Nie ma takiego grafiku!!");
        _context.WorkerSchedules.Remove(query);
        await _context.SaveChangesAsync();
        
        return NoContent();
    }
    
    private static bool IsScheduleCorrect(WorkerScheduleDTORequest ws)
    {
       return ws.StartTime < ws.EndTime;
    }
    
}