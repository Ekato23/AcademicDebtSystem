using AcademicDebtAPI.Services;
using Common.DTOs;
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
    /// <summary>Действующие сотрудники; onlyTeachers=true оставляет преподавателей, как в AttendanceApi Казакова.</summary>
    [HttpGet]
    public async Task<ActionResult<List<TeacherDto>>> GetAll([FromQuery] bool onlyTeachers = false) =>
        Ok(await teachers.GetActiveTeachersAsync(onlyTeachers));

    /// <summary>Получение преподавателя по ID сотрудника.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<TeacherDto>> GetById(long id)
    {
        if (id <= 0) return BadRequest("Некорректный ID преподавателя");
        var teacher = await teachers.GetTeacherByIdAsync(id);
        return teacher == null ? NotFound("Преподаватель не найден") : Ok(teacher);
    }
}
