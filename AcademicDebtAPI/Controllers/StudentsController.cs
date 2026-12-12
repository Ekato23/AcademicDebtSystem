using Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Authorize(Roles = "teacher,department_head,admin")]
    [Route("api/students")]
    [Tags("Студенты")]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    [ProducesResponseType(502)]
    [ProducesResponseType(503)]
    public class StudentsController : ControllerBase
    {
        AdmissionAPI admissionAPI;

        public StudentsController(IOptions<AdmissionAPI> admissionAPI)
        {
            this.admissionAPI = admissionAPI.Value;
        }

        /// <summary>
        /// Получение списка студентов
        /// </summary>
        /// <returns>Список студентов</returns>
        [HttpGet]
        [ProducesResponseType(typeof(List<Applicant>), 200)]
        public async Task<ActionResult> GetStudents()
        {
            try
            {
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
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            students = await response.Content
                                .ReadFromJsonAsync<List<Applicant>>();

                            if (students == null)
                                return StatusCode(502,
                                    "Некорректный ответ сервера");
                        }
                        else
                            return StatusCode(503,
                                "Сервис студентов недоступен");
                    }
                }

                students = students
                    .Where(s => s.Status == "student")
                    .OrderBy(s => s.LastName)
                    .ToList();

                return StatusCode(200, students);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу студентов");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервер студентов не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Некорректный формат данных студентов");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения списка студентов");
            }
        }

        /// <summary>
        /// Получение студента по ID
        /// </summary>
        /// <param name="id">ID студента</param>
        /// <returns>Информация о студенте</returns>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(Applicant), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetStudent(long id)
        {
            try
            {
                if (id <= 0)
                    return StatusCode(400,
                        "Некорректный ID студента");

                Applicant? student = null;

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Students/" + id))
                    {
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            student = await response.Content
                                .ReadFromJsonAsync<Applicant>();
                        }
                        else if (response.StatusCode ==
                                 HttpStatusCode.NotFound)
                            return StatusCode(404,
                                "Студент не найден");

                        else
                            return StatusCode(503,
                                "Сервис студентов недоступен");
                    }
                }

                if (student == null || student.Id != id)
                    return StatusCode(502,
                        "Некорректный ответ сервера");

                if (student.Status != "student")
                    return StatusCode(404,
                        "Студент не найден");

                return StatusCode(200, student);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу студентов");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервер студентов не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Некорректный формат данных студента");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения студента");
            }
        }

        /// <summary>
        /// Получение студентов определённой группы
        /// </summary>
        /// <param name="groupId">ID учебной группы</param>
        /// <returns>Список студентов группы</returns>
        [HttpGet("group/{groupId:long}")]
        [ProducesResponseType(typeof(List<Applicant>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> GetByGroup(long groupId)
        {
            try
            {
                if (groupId <= 0)
                    return StatusCode(400,
                        "Некорректный ID группы");

                List<Applicant> students = new List<Applicant>();

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    // Проверяем существование группы
                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Groups/" + groupId))
                    {
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode ==
                            HttpStatusCode.NotFound)
                            return StatusCode(404,
                                "Учебная группа не найдена");

                        if (response.StatusCode != HttpStatusCode.OK)
                            return StatusCode(503,
                                "Сервис учебных групп недоступен");

                        var group = await response.Content
                            .ReadFromJsonAsync<Group>();

                        if (group == null || group.Id != groupId)
                            return StatusCode(502,
                                "Некорректные данные группы");
                    }

                    // Получаем список студентов
                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Get,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/Students"))
                    {
                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            students = await response.Content
                                .ReadFromJsonAsync<List<Applicant>>();

                            if (students == null)
                                return StatusCode(502,
                                    "Некорректный ответ сервера");
                        }
                        else
                            return StatusCode(503,
                                "Сервис студентов недоступен");
                    }
                }

                students = students
                    .Where(s => s.GroupId == groupId &&
                                s.Status == "student")
                    .OrderBy(s => s.LastName)
                    .ToList();

                return StatusCode(200, students);
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к внешнему серверу");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Внешний сервер не отвечает");
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(502,
                    "Некорректный формат данных");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Ошибка получения студентов группы");
            }
        }
    }
}