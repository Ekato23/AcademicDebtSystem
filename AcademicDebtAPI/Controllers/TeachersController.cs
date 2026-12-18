using AcademicDebtAPI.Services;
using Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Route("api/teachers")]
[Tags("Преподаватели")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
[ProducesResponseType(typeof(ProblemDetails), 502)]
[ProducesResponseType(typeof(ProblemDetails), 503)]
public sealed class TeachersController(TeachersService teachers) : ControllerBase
{
    /// <summary>Преподаватели из API расписания StudyBD.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Teacher>>> GetAll(CancellationToken ct) =>
        Ok(await teachers.GetAllTeachersAsync(ct));

    /// <summary>Получение преподавателя по ID в расписании.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Teacher>> GetById(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID преподавателя");
        var teacher = await teachers.GetTeacherByIdAsync(id, ct);
        return teacher == null ? NotFound("Преподаватель не найден") : Ok(teacher);
    }
}
