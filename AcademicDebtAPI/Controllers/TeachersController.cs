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
    /// <summary>Действующие преподаватели из API сотрудников.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Teacher>>> GetAll(CancellationToken ct) =>
        Ok(await teachers.GetActiveTeachersAsync(ct));

    /// <summary>Получение преподавателя по ID сотрудника.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Teacher>> GetById(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID преподавателя");
        var teacher = await teachers.GetTeacherAsync(id, ct);
        return teacher == null ? NotFound("Преподаватель не найден") : Ok(teacher);
    }
}
