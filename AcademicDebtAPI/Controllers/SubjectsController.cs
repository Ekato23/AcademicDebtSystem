using AcademicDebtAPI.Services;
using Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
public sealed class SubjectsController(ScheduleService schedule) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Subject>>> GetAll(CancellationToken ct) =>
        Ok(await schedule.GetSubjectsAsync(ct));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Subject>> GetById(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID дисциплины");
        var subject = await schedule.GetSubjectAsync(id, ct);
        return subject == null ? NotFound("Дисциплина не найдена") : Ok(subject);
    }
}
