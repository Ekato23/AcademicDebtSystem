using AcademicDebtAPI.Services;
using Common.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
public sealed class TeachingAssignmentsController(ScheduleService schedule) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TeachingAssignmentDto>>> GetAll(CancellationToken ct) =>
        Ok(await schedule.GetAssignmentsAsync(ct));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<TeachingAssignmentDto>> GetById(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID закрепления");
        var assignment = await schedule.GetAssignmentAsync(id, ct);
        return assignment == null ? NotFound("Назначение не найдено") : Ok(assignment);
    }

    [HttpGet("teacher/{teacherId:long}")]
    public async Task<ActionResult<List<TeachingAssignmentDto>>> GetByTeacher(long teacherId, CancellationToken ct) =>
        Ok((await schedule.GetAssignmentsAsync(ct)).Where(a => a.TeacherId == teacherId).ToList());

    [HttpGet("group/{groupId:long}")]
    public async Task<ActionResult<List<TeachingAssignmentDto>>> GetByGroup(long groupId, CancellationToken ct) =>
        Ok((await schedule.GetAssignmentsAsync(ct)).Where(a => a.GroupId == groupId).ToList());
}
