using AcademicDebtAPI.Data;
using AcademicDebtAPI.Models;
using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using System.Net;
using System.Net.Http.Json;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Authorize]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [Route("api/bookings")]
    [Tags("Запись на консультации")]
    public class ConsultationBookingsController : ControllerBase
    {
        AppDbContext context;
        AdmissionAPI admissionAPI;
        ScheduleAPI scheduleAPI;

        public ConsultationBookingsController(
            AppDbContext context,
            IOptions<AdmissionAPI> admissionAPI,
            IOptions<ScheduleAPI> scheduleAPI)
        {
            this.context = context;
            this.admissionAPI = admissionAPI.Value;
            this.scheduleAPI = scheduleAPI.Value;
        }

        /// <summary>
        /// Получение записей текущего студента
        /// </summary>
        /// <returns>Список консультаций студента</returns>
        /// <response code="200">Список получен</response>
        /// <response code="401">Необходима авторизация</response>
        /// <response code="403">Недостаточно прав</response>
        /// <response code="500">Ошибка сервера</response>
        /// <response code="503">Сервис расписания недоступен</response>
        [HttpGet("my")]
        [Authorize(Roles = "student")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> GetMyBookings()
        {
            try
            {
                if (!long.TryParse(
                    User.FindFirst("student_id")?.Value,
                    out long studentId))
                    return StatusCode(403,
                        "Не удалось определить студента");

                var bookings = await (
                    from b in context.ConsultationBookings
                    join c in context.Consultations
                        on b.ConsultationId equals c.Id
                    where b.StudentId == studentId
                    orderby c.Date, c.StartTime
                    select new
                    {
                        b.Id,
                        b.ConsultationId,
                        b.CreatedAt,
                        c.SubjectId,
                        c.TeacherId,
                        c.Date,
                        c.StartTime,
                        c.EndTime,
                        c.Room
                    }).ToListAsync();

                List<Subject> subjects = new List<Subject>();

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            scheduleAPI.Url.TrimEnd('/') +
                            "/api/Subjects"))
                    {
                        using var response =
                            await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            subjects = await response.Content
                                .ReadFromJsonAsync<List<Subject>>()
                                ?? throw new System.Text.Json.JsonException(
                                    "Пустой ответ сервиса");
                        }
                        else
                            return StatusCode(503,
                                "Сервис расписания недоступен");
                    }
                }

                var result = bookings.Select(b => new
                {
                    b.Id,
                    b.ConsultationId,
                    b.CreatedAt,
                    b.SubjectId,

                    SubjectName = subjects
                        .FirstOrDefault(s => s.Id == b.SubjectId)
                        ?.Name ?? "Дисциплина не найдена",

                    b.TeacherId,
                    b.Date,
                    b.StartTime,
                    b.EndTime,
                    b.Room
                }).ToList();

                return StatusCode(200, result);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к сервису расписания");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервис расписания не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Сервис расписания вернул некорректные данные");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения записей");
            }
        }

        /// <summary>
        /// Получение студентов, записанных на консультацию
        /// </summary>
        /// <param name="id">ID консультации</param>
        /// <returns>Список записавшихся студентов</returns>
        /// <response code="200">Список получен</response>
        /// <response code="400">Некорректный ID</response>
        /// <response code="403">Недостаточно прав</response>
        /// <response code="404">Консультация не найдена</response>
        /// <response code="500">Ошибка сервера</response>
        /// <response code="503">Сервис студентов недоступен</response>
        [HttpGet("consultation/{id:long}")]
        [Authorize(Roles = "teacher,department_head,admin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> GetByConsultation(long id)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400,
                        "Некорректный ID консультации");

                var consultation = await context.Consultations
                    .FindAsync(id);

                if (consultation == null)
                    return StatusCode(404,
                        "Консультация не найдена");

                if (User.IsInRole("teacher") &&
                    User.FindFirst("teacher_id")?.Value !=
                    consultation.TeacherId.ToString())
                    return StatusCode(403,
                        "Вы не являетесь преподавателем данной консультации");

                var bookings = await context.ConsultationBookings
                    .Where(b => b.ConsultationId == id)
                    .ToListAsync();

                List<Applicant> students = new List<Applicant>();

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Students"))
                    {
                        using var response =
                            await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            students = await response.Content
                                .ReadFromJsonAsync<List<Applicant>>()
                                ?? throw new System.Text.Json.JsonException(
                                    "Пустой ответ сервиса");
                        }
                        else
                            return StatusCode(503,
                                "Сервис студентов недоступен");
                    }
                }

                var result = (
                    from b in bookings
                    join s in students
                        on b.StudentId equals s.Id into studentGroup
                    from s in studentGroup.DefaultIfEmpty()
                    orderby s?.LastName
                    select new
                    {
                        BookingId = b.Id,
                        StudentId = b.StudentId,
                        LastName = s?.LastName,
                        FirstName = s?.FirstName,
                        MiddleName = s?.MiddleName,
                        GroupId = s?.GroupId,
                        b.CreatedAt
                    }).ToList();

                return StatusCode(200, result);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к сервису студентов");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервис студентов не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Сервис студентов вернул некорректные данные");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения списка студентов");
            }
        }

        /// <summary>
        /// Запись студента на консультацию
        /// </summary>
        /// <param name="consultationId">ID консультации</param>
        /// <returns>Созданная запись</returns>
        /// <response code="201">Запись успешно создана</response>
        /// <response code="400">Некорректные данные</response>
        /// <response code="403">Недостаточно прав</response>
        /// <response code="404">Студент или консультация не найдены</response>
        /// <response code="409">Конфликт записи</response>
        /// <response code="500">Ошибка сервера</response>
        /// <response code="503">Сервис студентов недоступен</response>
        [HttpPost]
        [Authorize(Roles = "student")]
        [ProducesResponseType(typeof(ConsultationBooking), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        [ProducesResponseType(500)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> CreateBooking(
            [FromQuery] long consultationId)
        {
            try
            {
                if (consultationId <= 0)
                    return StatusCode(400,
                        "Некорректный ID консультации");

                if (!long.TryParse(
                    User.FindFirst("student_id")?.Value,
                    out long studentId))
                    return StatusCode(403,
                        "Не удалось определить студента");

                Applicant? student = null;

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Students/" + studentId))
                    {
                        using var response =
                            await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            student = await response.Content
                                .ReadFromJsonAsync<Applicant>();
                        }
                        else if (response.StatusCode ==
                                 HttpStatusCode.NotFound)
                        {
                            return StatusCode(404,
                                "Студент не найден");
                        }
                        else
                            return StatusCode(503,
                                "Сервис студентов недоступен");
                    }
                }

                if (student == null || student.Id != studentId)
                    return StatusCode(502,
                        "Сервис студентов вернул некорректные данные");

                if (student.Status != "student")
                    return StatusCode(403,
                        "Запись доступна только студентам");

                await using var transaction =
                    await context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var consultation = await context.Consultations
                    .FindAsync(consultationId);

                if (consultation == null)
                    return StatusCode(404,
                        "Консультация не найдена");

                if (consultation.Date.ToDateTime(
                    consultation.StartTime) <= DateTime.Now)
                    return StatusCode(400,
                        "Консультация уже началась или завершилась");

                bool exists = await context.ConsultationBookings
                    .AnyAsync(b =>
                        b.ConsultationId == consultationId &&
                        b.StudentId == studentId);

                if (exists)
                    return StatusCode(409,
                        "Вы уже записаны на эту консультацию");

                int count = await context.ConsultationBookings
                    .CountAsync(b =>
                        b.ConsultationId == consultationId);

                if (count >= consultation.Capacity)
                    return StatusCode(409,
                        "На консультации нет свободных мест");

                bool conflict = await (
                    from b in context.ConsultationBookings
                    join c in context.Consultations
                        on b.ConsultationId equals c.Id
                    where b.StudentId == studentId &&
                          c.Date == consultation.Date &&
                          c.StartTime < consultation.EndTime &&
                          c.EndTime > consultation.StartTime
                    select b.Id).AnyAsync();

                if (conflict)
                    return StatusCode(409,
                        "На это время уже назначена другая консультация");

                ConsultationBooking booking =
                    new ConsultationBooking()
                    {
                        ConsultationId = consultationId,
                        StudentId = studentId,
                        CreatedAt = DateTime.Now
                    };

                context.ConsultationBookings.Add(booking);

                await context.SaveChangesAsync();
                await transaction.CommitAsync();

                return StatusCode(201, booking);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к сервису студентов");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервис студентов не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Сервис студентов вернул некорректные данные");
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Не удалось сохранить запись в базе данных");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка при записи на консультацию");
            }
        }

        /// <summary>
        /// Отмена записи на консультацию
        /// </summary>
        /// <param name="id">ID записи</param>
        /// <response code="200">Запись успешно отменена</response>
        /// <response code="400">Отмена невозможна</response>
        /// <response code="403">Недостаточно прав</response>
        /// <response code="404">Запись не найдена</response>
        /// <response code="500">Ошибка сервера</response>
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "student")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<ActionResult> DeleteBooking(long id)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400,
                        "Некорректный ID записи");

                if (!long.TryParse(
                    User.FindFirst("student_id")?.Value,
                    out long studentId))
                    return StatusCode(403,
                        "Не удалось определить студента");

                var booking = await context.ConsultationBookings
                    .FirstOrDefaultAsync(b =>
                        b.Id == id &&
                        b.StudentId == studentId);

                if (booking == null)
                    return StatusCode(404,
                        "Запись не найдена");

                var consultation = await context.Consultations
                    .FindAsync(booking.ConsultationId);

                if (consultation == null)
                    return StatusCode(404,
                        "Консультация не найдена");

                if (consultation.Date.ToDateTime(
                    consultation.StartTime) <= DateTime.Now)
                    return StatusCode(400,
                        "Нельзя отменить запись после начала консультации");

                context.ConsultationBookings.Remove(booking);

                await context.SaveChangesAsync();

                return StatusCode(200,
                    "Запись успешно отменена");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка отмены записи");
            }
        }
    }
}