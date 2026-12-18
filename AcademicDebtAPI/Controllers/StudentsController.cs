using AcademicDebtAPI.Services;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Route("api/students")]
[Authorize(Roles = "teacher,department_head,admin")]
[Tags("Студенты")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
[ProducesResponseType(typeof(ProblemDetails), 502)]
[ProducesResponseType(typeof(ProblemDetails), 503)]
public sealed class StudentsController(AdmissionsService admissions) : ControllerBase
{
    /// <summary>Получение студентов из Admissions API.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Applicant>>> GetStudents(CancellationToken ct) =>
        Ok(await admissions.GetStudentsAsync(ct));

    /// <summary>Получение студента по ID.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Applicant>> GetStudent(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID студента");
        var student = await admissions.GetStudentAsync(id, ct);
        return student == null ? NotFound("Студент не найден") : Ok(student);
    }

    /// <summary>Получение студентов учебной группы.</summary>
    [HttpGet("group/{groupId:long}")]
    public async Task<ActionResult<List<Applicant>>> GetByGroup(long groupId, CancellationToken ct)
    {
        if (groupId <= 0) return BadRequest("Некорректный ID группы");
        if (await admissions.GetGroupAsync(groupId, ct) == null)
            return NotFound("Учебная группа не найдена");
        return Ok((await admissions.GetStudentsAsync(ct)).Where(s => s.GroupId == groupId).ToList());
    }

    /// <summary>Группа, специальность, год поступления и курс студента.</summary>
    [HttpGet("{id:long}/group")]
    public async Task<ActionResult<AdmissionsService.StudentGroup>> GetStudentGroup(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID студента");
        var group = await admissions.GetStudentGroupAsync(id, ct);
        return group == null ? NotFound("Группа студента не найдена") : Ok(group);
    }
}
