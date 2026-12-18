using AcademicDebtAPI.Services;
using AcademicDebtAPI.Data;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/consultations")]
    [Tags("Консультации")]
    [ProducesResponseType(500)]
    [ProducesResponseType(502)]
    [ProducesResponseType(503)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public class ConsultationsController : ControllerBase
    {
        AppDbContext context;
        ScheduleAPI scheduleAPI;
        TeachersService teachers;

        public ConsultationsController(AppDbContext context, IOptions<ScheduleAPI> scheduleAPI, TeachersService teachers)
        {
            this.context = context;
            this.scheduleAPI = scheduleAPI.Value;
            this.teachers = teachers;
        }

        private bool CanEdit(long teacherId)
        {
            return User.IsInRole("admin") ||
                   User.IsInRole("department_head") ||
                   (User.IsInRole("teacher") &&
                    User.FindFirst("teacher_id")?.Value ==
                    teacherId.ToString());
        }

        // Формирование данных для отображения консультаций
        private IQueryable<object> GetDetails(long? subjectId = null)
        {
            return context.Consultations
                .Where(c => subjectId == null ||
                            c.SubjectId == subjectId)
                .OrderBy(c => c.Date)
                .ThenBy(c => c.StartTime)
                .Select(c => new
                {
                    c.Id,
                    c.SubjectId,
                    c.TeacherId,
                    c.Date,
                    c.StartTime,
                    c.EndTime,
                    c.Room,
                    c.Capacity,

                    BookedPlaces = context.ConsultationBookings
                        .Count(b => b.ConsultationId == c.Id),

                    FreePlaces = c.Capacity -
                        context.ConsultationBookings
                        .Count(b => b.ConsultationId == c.Id)
                });
        }

        /// <summary>
        /// Получение списка консультаций и свободных мест
        /// </summary>
        [HttpGet]
        [ProducesResponseType(200)]
        public async Task<ActionResult> GetConsultations()
        {
            try
            {
                return StatusCode(200, await GetDetails().ToListAsync());

            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Получение консультации по ID
        /// </summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetConsultation(long id)
        {
            try
            {
                var consultation = await context.Consultations
                    .FindAsync(id);

                if (consultation == null)
                    return StatusCode(404, "Консультация не найдена.");

                var booked = await context.ConsultationBookings
                    .CountAsync(b => b.ConsultationId == id);

                return StatusCode(200, new
                {
                    consultation.Id,
                    consultation.SubjectId,
                    consultation.TeacherId,
                    consultation.Date,
                    consultation.StartTime,
                    consultation.EndTime,
                    consultation.Room,
                    consultation.Capacity,
                    BookedPlaces = booked,
                    FreePlaces = consultation.Capacity - booked
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Получение консультаций по дисциплине
        /// </summary>
        [HttpGet("subject/{subjectId:long}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetBySubject(long subjectId)
        {
            try
            {
                if (!(await GetExternal<Subject>("/api/Subjects")).Any(s => s.Id == subjectId))
                    return StatusCode(404, "Дисциплина не найдена.");

                return StatusCode(200, await GetDetails(subjectId).ToListAsync());
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Создание новой консультации
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(typeof(Consultation), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult> CreateConsultation(
            [FromBody] Consultation data)
        {
            try
            {
                if (!CanEdit(data.TeacherId))
                    return StatusCode(403, "Недостаточно прав");

                await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var error = await ValidateConsultation(data);

                if (error != null)
                    return error;

                var consultation = new Consultation
                {
                    SubjectId = data.SubjectId,
                    TeacherId = data.TeacherId,
                    Date = data.Date,
                    StartTime = data.StartTime,
                    EndTime = data.EndTime,
                    Capacity = data.Capacity,
                    Room = data.Room
                };

                context.Consultations.Add(consultation);
                await context.SaveChangesAsync();

                await transaction.CommitAsync();
                return StatusCode(201, consultation);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Редактирование консультации
        /// </summary>
        [HttpPut("{id:long}")]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(typeof(Consultation), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult> UpdateConsultation(
            long id, [FromBody] Consultation data)
        {
            try
            {
                await using var transaction =
                    await context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var consultation = await context.Consultations
                    .FindAsync(id);

                if (consultation == null)
                    return StatusCode(404, "Консультация не найдена.");

                if (!CanEdit(consultation.TeacherId) ||
                    !CanEdit(data.TeacherId))
                    return StatusCode(403, "Недостаточно прав");

                if (consultation.Date.ToDateTime(consultation.StartTime)
                    <= DateTime.Now)
                    return StatusCode(409, "Консультация уже началась или завершилась.");

                var error = await ValidateConsultation(data, id);

                if (error != null)
                    return error;

                var booked = await context.ConsultationBookings
                    .CountAsync(b => b.ConsultationId == id);

                if (data.Capacity < booked)
                    return StatusCode(409, $"Уже записано студентов: {booked}. " +
                                  "Нельзя уменьшить количество мест.");

                if (booked > 0 &&
                    (consultation.SubjectId != data.SubjectId ||
                     consultation.TeacherId != data.TeacherId))
                    return StatusCode(409, "Нельзя изменить дисциплину или преподавателя после записи студентов.");

                consultation.SubjectId = data.SubjectId;
                consultation.TeacherId = data.TeacherId;
                consultation.Date = data.Date;
                consultation.StartTime = data.StartTime;
                consultation.EndTime = data.EndTime;
                consultation.Capacity = data.Capacity;
                consultation.Room = data.Room;

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                return StatusCode(200, consultation);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Удаление консультации без записавшихся студентов
        /// </summary>
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult> DeleteConsultation(long id)
        {
            try
            {
                await using var transaction =
                    await context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var consultation = await context.Consultations
                    .FindAsync(id);

                if (consultation == null)
                    return StatusCode(404, "Консультация не найдена.");

                if (!CanEdit(consultation.TeacherId))
                    return StatusCode(403, "Недостаточно прав");

                var exists = await context.ConsultationBookings
                    .AnyAsync(b => b.ConsultationId == id);

                if (exists)
                    return StatusCode(409, "На консультацию уже записаны студенты.");

                context.Consultations.Remove(consultation);
                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                return StatusCode(200, "Консультация удалена");
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, "Сервис расписания недоступен");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервис расписания не отвечает");
            }
            catch (JsonException)
            {
                return StatusCode(502, "Некорректный ответ сервиса расписания");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        // Проверка данных консультации
        private async Task<ActionResult?> ValidateConsultation(
            Consultation data, long id = 0)
        {
            if (data.TeacherId <= 0 || data.SubjectId <= 0 || data.Capacity <= 0 ||
                string.IsNullOrWhiteSpace(data.Room) || data.Room.Length > 50)
                return StatusCode(400, "Проверьте преподавателя, дисциплину, количество мест и аудиторию");

            if (data.Date.ToDateTime(data.StartTime) <= DateTime.Now)
                return StatusCode(400, "Нельзя назначить консультацию на прошедшее время.");

            if (data.EndTime <= data.StartTime)
                return StatusCode(400, "Время окончания должно быть позже времени начала.");

            if (!(await teachers.GetActiveTeachersAsync(onlyTeachers: true)).Any(t => t.EmployeeId == data.TeacherId))
                return StatusCode(404, "Преподаватель не найден.");

            if (!(await GetExternal<Subject>("/api/Subjects")).Any(s => s.Id == data.SubjectId))
                return StatusCode(404, "Дисциплина не найдена.");

            if (!(await GetExternal<TeachingAssignment>("/api/TeachingAssignments")).Any(a =>
                a.TeacherId == data.TeacherId &&
                a.SubjectId == data.SubjectId))
                return StatusCode(400, "Дисциплина не закреплена за преподавателем.");

            var conflict = await context.Consultations
                .AnyAsync(c =>
                    c.Id != id &&
                    c.Date == data.Date &&
                    (c.TeacherId == data.TeacherId ||
                     c.Room == data.Room) &&
                    c.StartTime < data.EndTime &&
                    c.EndTime > data.StartTime);

            if (conflict)
                return StatusCode(409, "Преподаватель или аудитория заняты в указанное время.");

            return null;
        }
        // Получение данных из сервиса расписания
        private async Task<List<T>> GetExternal<T>(string path)
        {
            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(15);
                using (HttpRequestMessage request = new HttpRequestMessage(
                    HttpMethod.Get, scheduleAPI.Url.TrimEnd('/') + path))
                {
                    using var response = await client.SendAsync(request);
                    if (response.StatusCode != HttpStatusCode.OK)
                        throw new HttpRequestException("Сервис расписания недоступен");
                    return await response.Content.ReadFromJsonAsync<List<T>>()
                        ?? throw new JsonException("Пустой ответ сервиса");
                }
            }
        }
    }
}
