using AcademicDebtAPI.Services;
using AcademicDebtAPI.Data;
using Common.Enums;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/debts")]
    [Tags("Академические задолженности")]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    [ProducesResponseType(502)]
    [ProducesResponseType(503)]
    public class DebtsController : ControllerBase
    {
        AppDbContext _context;
        AdmissionsService admissions;
        TeachersService teachers;
        ScheduleService schedule;
        LocalCatalogService catalog;

        public DebtsController(AppDbContext context,
            AdmissionsService admissions, TeachersService teachers,
            ScheduleService schedule, LocalCatalogService catalog)
        {
            _context = context;
            this.admissions = admissions;
            this.teachers = teachers;
            this.schedule = schedule;
            this.catalog = catalog;
        }

        // Ограничение доступа к задолженностям
        private IQueryable<Debt> AvailableDebts()
        {
            var query = _context.Debts.AsQueryable();

            if (User.IsInRole("admin") ||
                User.IsInRole("department_head"))
                return query;

            if (User.IsInRole("teacher") &&
                long.TryParse(User.FindFirst("teacher_id")?.Value,
                    out long teacherId))
                return query.Where(d => d.TeacherId == teacherId);

            if (User.IsInRole("student") &&
                long.TryParse(User.FindFirst("student_id")?.Value,
                    out long studentId))
                return query.Where(d => d.StudentId == studentId);

            return query.Where(d => false);
        }

        /// <summary>
        /// Получение списка доступных задолженностей
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<Debt>), 200)]
        public async Task<ActionResult> GetDebts()
        {
            try
            {
                var debts = await AvailableDebts()
                    .AsNoTracking()
                    .OrderBy(d => d.Deadline)
                    .ToListAsync();

                return StatusCode(200, debts);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        /// <summary>
        /// Получение задолженности по ID
        /// </summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(Debt), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetDebt(long id)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400, "Некорректный ID");

                var debt = await AvailableDebts()
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (debt == null)
                    return StatusCode(404, "Задолженность не найдена.");

                return StatusCode(200, debt);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        /// <summary>
        /// Получение задолженностей студента
        /// </summary>
        [HttpGet("student/{studentId:long}")]
        [ProducesResponseType(typeof(List<Debt>), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetByStudent(long studentId)
        {
            try
            {
                if (studentId <= 0)
                    return StatusCode(400, "Некорректный ID");

                if (User.IsInRole("student") &&
                    User.FindFirst("student_id")?.Value != studentId.ToString())
                    return StatusCode(403, "Недостаточно прав");

                var student = await admissions.GetStudentAsync(studentId);
                if (student == null || student.Status != "student")
                    return StatusCode(404, "Студент не найден.");

                var debts = await AvailableDebts()
                    .Where(d => d.StudentId == studentId)
                    .ToListAsync();

                return StatusCode(200, debts);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        /// <summary>
        /// Получение задолженностей учебной группы
        /// </summary>
        [HttpGet("group/{groupId:long}")]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(typeof(List<Debt>), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetByGroup(long groupId)
        {
            try
            {
                if (groupId <= 0)
                    return StatusCode(400, "Некорректный ID");

                var group = await admissions.GetGroupAsync(groupId);
                if (group == null)
                    return StatusCode(404, "Группа не найдена.");

                var debts = await AvailableDebts()
                    .Where(d => d.GroupId == groupId)
                    .ToListAsync();

                return StatusCode(200, debts);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        /// <summary>
        /// Регистрация новой академической задолженности
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(typeof(Debt), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult> CreateDebt([FromBody] Debt data)
        {
            try
            {
                if (User.IsInRole("teacher") &&
                    User.FindFirst("teacher_id")?.Value !=
                    data.TeacherId.ToString())
                    return StatusCode(403, "Недостаточно прав");

                var error = await ValidateDebt(data);

                if (error != null)
                    return error;

                var exists = await _context.Debts.AnyAsync(d =>
                    d.StudentId == data.StudentId &&
                    d.SubjectId == data.SubjectId &&
                    d.AttestationType == data.AttestationType);

                if (exists)
                    return StatusCode(409, "Такая задолженность уже существует.");

                var debt = new Debt
                {
                    StudentId = data.StudentId,
                    TeacherId = data.TeacherId,
                    SubjectId = data.SubjectId,
                    GroupId = data.GroupId,
                    AttestationType = data.AttestationType,
                    Semester = data.Semester,
                    Status = DebtStatus.Open,
                    CreatedAt = DateTime.Now,
                    Deadline = data.Deadline,
                    ClosedAt = null
                };

                _context.Debts.Add(debt);
                await _context.SaveChangesAsync();

                return StatusCode(201, debt);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        /// <summary>
        /// Редактирование академической задолженности
        /// </summary>
        [HttpPut("{id:long}")]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(typeof(Debt), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult> UpdateDebt(long id, [FromBody] Debt data)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400, "Некорректный ID");

                var debt = await AvailableDebts()
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (debt == null)
                    return StatusCode(404, "Задолженность не найдена.");

                if (debt.Status != DebtStatus.Open ||
                    await _context.RetakeAttempts.AnyAsync(a => a.DebtId == id))
                    return StatusCode(409, "Нельзя изменять задолженность после назначения пересдачи.");

                if (User.IsInRole("teacher") &&
                    User.FindFirst("teacher_id")?.Value !=
                    data.TeacherId.ToString())
                    return StatusCode(403, "Недостаточно прав");

                var error = await ValidateDebt(data);

                if (error != null)
                    return error;

                var exists = await _context.Debts.AnyAsync(d =>
                    d.Id != id &&
                    d.StudentId == data.StudentId &&
                    d.SubjectId == data.SubjectId &&
                    d.AttestationType == data.AttestationType);

                if (exists)
                    return StatusCode(409, "Такая задолженность уже существует.");

                debt.StudentId = data.StudentId;
                debt.TeacherId = data.TeacherId;
                debt.SubjectId = data.SubjectId;
                debt.GroupId = data.GroupId;
                debt.AttestationType = data.AttestationType;
                debt.Semester = data.Semester;
                debt.Deadline = data.Deadline;

                await _context.SaveChangesAsync();

                return StatusCode(200, debt);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Внешний сервис недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Внешний сервис не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ внешнего сервера");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Ошибка обработки задолженности");
            }
        }

        // Проверка данных задолженности
        private async Task<ActionResult?> ValidateDebt(Debt data)
        {
            if (data.StudentId <= 0 || data.TeacherId <= 0 || data.SubjectId <= 0 || data.GroupId <= 0 ||
                !Enum.IsDefined(data.AttestationType) || !Enum.IsDefined(data.Semester))
                return StatusCode(400, "Некорректные данные задолженности");

            if (data.AttestationType is AttestationType.CourseWork or AttestationType.CourseProject)
                return StatusCode(400, "В справочнике доступны экзамен, зачёт и дифференцированный зачёт.");

            if (data.Deadline < DateOnly.FromDateTime(DateTime.Today))
                return StatusCode(400, "Срок ликвидации не может быть в прошлом.");

            var student = await admissions.GetStudentAsync(data.StudentId);

            if (student == null || student.Status != "student")
                return StatusCode(404, "Студент не найден.");

            var group = await admissions.GetGroupAsync(data.GroupId);
            if (group == null)
                return StatusCode(404, "Группа не найдена.");

            if (student.GroupId != data.GroupId)
                return StatusCode(400, "Студент не относится к указанной группе.");

            var teacher = await teachers.GetTeacherByIdAsync(data.TeacherId);
            if (teacher == null)
                return StatusCode(404, "Преподаватель не найден.");

            var subject = await schedule.GetSubjectAsync(data.SubjectId, HttpContext.RequestAborted);
            if (subject == null)
                return StatusCode(404, "Дисциплина не найдена.");

            var assignments = await schedule.GetAssignmentsAsync(HttpContext.RequestAborted);
            if (assignments == null)
                return StatusCode(502, "Список закреплений недоступен");
            var assignment = assignments.Any(a =>
                    a.TeacherId == data.TeacherId &&
                    a.SubjectId == data.SubjectId &&
                    a.GroupId == data.GroupId);

            if (!assignment)
                return StatusCode(400, "Дисциплина не закреплена за преподавателем в данной группе.");

            await catalog.EnsureDebtAsync(student, group, teacher, subject, HttpContext.RequestAborted);
            return null;
        }
    }
}
