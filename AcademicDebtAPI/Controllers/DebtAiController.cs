using AcademicDebtAPI.Classes;
using AcademicDebtAPI.Data;
using AcademicDebtAPI.GigaChat;
using AcademicDebtAPI.Services;
using Common.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Authorize(Roles = "student")]
[Route("api/debts/{id:long}/ai")]
[Tags("Анализ ИИ")]
[ServiceFilter(typeof(ExternalApiExceptionFilter))]
public sealed class DebtAiController(AppDbContext db, ScheduleService schedule, GigaChatService ai) : ControllerBase
{
    /// <summary>Комментарий преподавателя и описание дисциплины по своей задолженности.</summary>
    [HttpGet("context")]
    public async Task<ActionResult<DebtAiContext>> GetContext(long id, CancellationToken ct)
    {
        try
        {
            var (context, error) = await LoadContextAsync(id, ct);
            return error ?? Ok(context);
        }
        catch (Exception ex) when (DatabaseInitializer.IsDatabaseError(ex))
        { return StatusCode(503, new { message = "База недоступна. Проверьте запуск MySQL и строку подключения API." }); }
    }

    /// <summary>Рекомендации GigaChat по замечанию преподавателя и описанию дисциплины.</summary>
    [HttpPost("analysis")]
    public async Task<ActionResult<DebtAiAnalysis>> Analyze(long id, CancellationToken ct)
    {
        try
        {
            var (context, error) = await LoadContextAsync(id, ct);
            if (error != null) return error;
            var analysis = await ai.AnalyzeAsync(context!, ct);
            return Ok(new DebtAiAnalysis(context!, analysis, DateTime.UtcNow));
        }
        catch (AiProviderException ex) { return StatusCode(503, new { message = ex.Message }); }
        catch (Exception ex) when (DatabaseInitializer.IsDatabaseError(ex))
        { return StatusCode(503, new { message = "База недоступна. Проверьте запуск MySQL и строку подключения API." }); }
    }

    private async Task<(DebtAiContext? Context, ActionResult? Error)> LoadContextAsync(long id, CancellationToken ct)
    {
        if (!long.TryParse(User.FindFirst("student_id")?.Value, out var studentId) || studentId <= 0)
            return (null, StatusCode(403, new { message = "В токене отсутствует идентификатор студента." }));
        var debt = await db.Debts.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id && d.StudentId == studentId, ct);
        if (debt == null) return (null, NotFound(new { message = "Задолженность не найдена." }));
        var comment = await db.RetakeAttempts.AsNoTracking()
            .Where(a => a.DebtId == id && a.Comment != null && a.Comment.Trim() != "")
            .OrderByDescending(a => a.AttemptNumber).ThenByDescending(a => a.Id)
            .Select(a => a.Comment).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(comment))
            return (null, Conflict(new { message = "Преподаватель ещё не оставил комментарий к пересдаче." }));
        var subject = await schedule.GetSubjectAsync(debt.SubjectId, ct);
        if (subject == null || string.IsNullOrWhiteSpace(subject.Description))
            return (null, Conflict(new { message = "У дисциплины пока нет описания для анализа." }));
        if (comment.Length > 12000 || subject.Description.Length > 20000 || subject.AssessmentCriteria?.Length > 10000)
            return (null, Conflict(new { message = "Текст комментария или описания слишком большой для одного анализа." }));
        return (new DebtAiContext(id, subject.Id, subject.Name, comment.Trim(), subject.Description, subject.AssessmentCriteria), null);
    }
}
