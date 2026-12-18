using AcademicDebtAPI.Services;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
[Tags("Учебные группы")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
[ProducesResponseType(typeof(ProblemDetails), 502)]
[ProducesResponseType(typeof(ProblemDetails), 503)]
public sealed class GroupsController(AdmissionsService admissions) : ControllerBase
{
    /// <summary>Группы, к которым привязаны студенты Admissions API.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Group>>> GetGroups(CancellationToken ct) =>
        Ok(await admissions.GetGroupsAsync(ct));

    /// <summary>Получение группы по ID.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Group>> GetGroup(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest("Некорректный ID группы");
        var group = await admissions.GetGroupAsync(id, ct);
        return group == null ? NotFound("Учебная группа не найдена") : Ok(group);
    }
}
