using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AcademicDebtAPI.Controllers
{
    public class ScheduleAPI
    {
        public string Url { get; set; } = null!;
    }

    public class AdmissionAPI
    {
        public string Url { get; set; } = null!;
    }

    [ApiController]
    [Route("api/auth")]
    [Tags("Авторизация")]
    public class AuthController : ControllerBase
    {
        AdmissionAPI admissionAPI;
        public class LoginData
        {
            public string Email { get; set; } = null!;
            public string Password { get; set; } = null!;
        }
        public AuthController(IOptions<AdmissionAPI> admissionAPI)
        {
            this.admissionAPI = admissionAPI.Value;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> Login([FromBody] LoginData data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.Email))
                    return StatusCode(400, "Введите почту");

                if (string.IsNullOrWhiteSpace(data.Password))
                    return StatusCode(400, "Введите пароль");

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    var response = await client.PostAsJsonAsync(
                        admissionAPI.Url.TrimEnd('/') + "/api/auth/login",
                        new
                        {
                            email = data.Email,
                            password = data.Password
                        });

                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        string result = await response.Content.ReadAsStringAsync();

                        return Content(result, "application/json");
                    }
                    else if (response.StatusCode == HttpStatusCode.BadRequest)
                        return StatusCode(400, "Некорректные данные");

                    else if (response.StatusCode == HttpStatusCode.Unauthorized)
                        return StatusCode(401, "Неверная почта или пароль");

                    else if (response.StatusCode == HttpStatusCode.Forbidden)
                        return StatusCode(403, "Доступ запрещён");

                    else
                        return StatusCode(503, "Сервис авторизации недоступен");
                }
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу авторизации");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503, "Сервер авторизации не отвечает");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        /// <summary>
        /// Получение информации о текущем пользователе
        /// </summary>
        /// <returns>Информация о пользователе</returns>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public ActionResult GetCurrentUser()
        {
            try
            {
                if (User.Identity?.IsAuthenticated != true)
                    return StatusCode(401,
                        "Пользователь не авторизован");

                return StatusCode(200, new
                {
                    Id = User.FindFirst("sub")?.Value,
                    Email = User.FindFirst("email")?.Value,
                    Role = User.FindFirst("role")?.Value,
                    StudentId = User.FindFirst("student_id")?.Value,
                    TeacherId = User.FindFirst("teacher_id")?.Value
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Внутренняя ошибка сервера");
            }
        }
    }
}