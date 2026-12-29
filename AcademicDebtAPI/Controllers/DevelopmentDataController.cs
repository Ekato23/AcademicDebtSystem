using System.Security.Claims;
using System.Text.Json;
using AcademicDebtAPI.Classes;
using AcademicDebtAPI.Data;
using AcademicDebtAPI.Services;
using Common.Enums;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Controllers;

[ApiController]
[Authorize(Roles = "teacher")]
[Route("api/development/test-data")]
public sealed class DevelopmentDataController(
    AppDbContext db, ScheduleService schedule, AdmissionsService admissions, TeachersService teachers, LocalCatalogService catalog,
    IWebHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!long.TryParse(User.FindFirstValue("teacher_id"), out var teacherId) || teacherId <= 0)
            return Forbid();
        try
        {
            if (!await db.Database.CanConnectAsync(ct)) return DatabaseUnavailable();
            var assignments = (await schedule.GetAssignmentsAsync(ct))
                .Where(a => a.TeacherId == teacherId).OrderBy(a => a.GroupId).ThenBy(a => a.SubjectId).ToList();
            if (assignments.Count == 0)
                return Conflict(new { message = "В расписании нет дисциплин и групп, закреплённых за вашим преподавателем." });
            var teacher = await teachers.GetTeacherByIdAsync(teacherId, ct);
            if (teacher == null) return Conflict(new { message = "Преподаватель не найден в справочнике." });
            var warnings = new List<string>();
            var students = new List<Applicant>();
            if (string.IsNullOrWhiteSpace(configuration["AdmissionAPI:Email"]) ||
                string.IsNullOrWhiteSpace(configuration["AdmissionAPI:Password"]))
                warnings.Add("Для создания задолженностей заполните AdmissionAPI:Email и Password — данные доступа к API студентов.");
            else
            {
                try { students = await admissions.GetStudentsAsync(ct); }
                catch (Exception ex) when (ex is HttpRequestException or JsonException ||
                    ex is OperationCanceledException && !ct.IsCancellationRequested)
                {
                    warnings.Add("Не удалось загрузить студентов. Проверьте AdmissionAPI:Url, Email, Password и запуск сервиса студентов.");
                }
            }
            var today = DateOnly.FromDateTime(DateTime.Today);
            var debtsAdded = 0;
            var retakesAdded = 0;
            var consultationsAdded = 0;
            var examples = (from assignment in assignments
                            from student in students
                            where student.GroupId == assignment.GroupId
                            select new { assignment, student }).Take(2).ToList();
            if (students.Count > 0 && examples.Count == 0)
                warnings.Add("В группах вашего преподавателя нет студентов из сервиса приёмной комиссии.");
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            foreach (var example in examples)
            {
                var assignment = example.assignment;
                if (await db.Debts.AnyAsync(d => d.StudentId == example.student.Id &&
                    d.TeacherId == teacherId && d.SubjectId == assignment.SubjectId && d.GroupId == assignment.GroupId, ct))
                    continue;
                var group = await admissions.GetGroupAsync(assignment.GroupId, ct);
                var subject = await schedule.GetSubjectAsync(assignment.SubjectId, ct);
                if (group == null || subject == null) return Conflict(new { message = "Не найдена учебная группа или дисциплина." });
                await catalog.EnsureDebtAsync(example.student, group, teacher, subject, ct);
                var debt = new Debt
                {
                    StudentId = example.student.Id, TeacherId = teacherId,
                    SubjectId = assignment.SubjectId, GroupId = assignment.GroupId,
                    AttestationType = AttestationType.Exam, Semester = Semester.First,
                    CreatedAt = DateTime.UtcNow, Deadline = today.AddDays(14)
                };
                db.Debts.Add(debt);
                await db.SaveChangesAsync(ct);
                db.RetakeAttempts.Add(new RetakeAttempt
                {
                    DebtId = debt.Id, AttemptNumber = 1,
                    ScheduledAt = DateTime.Today.AddDays(7).AddHours(15), Room = "Тестовая",
                    Comment = "[Тестовые данные RetakeFlow] Повторите основные понятия дисциплины, исправьте ошибки в практической работе и объясните выбранное решение."
                });
                debtsAdded++;
                retakesAdded++;
            }
            var subjectId = assignments[0].SubjectId;
            var consultationSubject = await schedule.GetSubjectAsync(subjectId, ct);
            if (consultationSubject == null) return Conflict(new { message = "Не найдена дисциплина консультации." });
            await catalog.EnsureTeachingAsync(teacher, consultationSubject, ct);
            if (!await db.Consultations.AnyAsync(c => c.TeacherId == teacherId &&
                c.SubjectId == subjectId && c.Room == "Тестовая" && c.Date >= today, ct))
            {
                db.Consultations.Add(new Consultation
                {
                    TeacherId = teacherId, SubjectId = subjectId, Date = today.AddDays(2),
                    StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(16, 0),
                    Capacity = 10, Room = "Тестовая"
                });
                consultationsAdded++;
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Ok(new
            {
                message = $"Добавлено: задолженностей — {debtsAdded}, пересдач — {retakesAdded}, консультаций — {consultationsAdded}. Откройте нужный раздел заново, чтобы обновить данные.",
                debtsAdded, retakesAdded, consultationsAdded, warnings
            });
        }
        catch (Exception ex) when (DatabaseInitializer.IsDatabaseError(ex)) { return DatabaseUnavailable(); }
        catch (HttpRequestException) { return StatusCode(503, new { message = "Сервис расписания недоступен. Проверьте ScheduleAPI:Url." }); }
        catch (JsonException) { return StatusCode(502, new { message = "Сервис расписания вернул некорректные данные." }); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return StatusCode(503, new { message = "Внешний сервис не отвечает. Повторите позже." }); }
    }

    private ObjectResult DatabaseUnavailable() => StatusCode(503, new
    {
        message = "Нет подключения к MySQL или не создана схема. Проверьте ConnectionStrings:DefaultConnection, включая пароль, и перезапустите API."
    });
}
