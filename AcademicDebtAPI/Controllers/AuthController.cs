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

        public AuthController(IOptions<AdmissionAPI> admissionAPI)
        {
            this.admissionAPI = admissionAPI.Value;
        }

        /// <summary>
        /// Авторизация пользователя
        /// </summary>
        /// <param name="data">Почта и пароль пользователя</param>
        /// <returns>Данные авторизованного пользователя</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(500)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> Login([FromBody] JsonElement data)
        {
            try
            {
                if (data.ValueKind != JsonValueKind.Object)
                    return StatusCode(400, "Некорректные данные");

                if (!data.TryGetProperty("email", out var email) ||
                    email.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(email.GetString()))
                    return StatusCode(400, "Введите почту");

                if (!data.TryGetProperty("password", out var password) ||
                    password.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(password.GetString()))
                    return StatusCode(400, "Введите пароль");

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);

                    using (HttpRequestMessage request =
                        new HttpRequestMessage(
                            HttpMethod.Post,
                            admissionAPI.Url.TrimEnd('/') +
                            "/api/auth/login"))
                    {
                        request.Content = JsonContent.Create(new
                        {
                            email = email.GetString(),
                            password = password.GetString()
                        });

                        using var response = await client.SendAsync(request);

                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            string result = await response.Content
                                .ReadAsStringAsync();

                            return Content(result, "application/json");
                        }
                        else if (response.StatusCode ==
                                 HttpStatusCode.BadRequest)
                            return StatusCode(400, "Некорректные данные");

                        else if (response.StatusCode ==
                                 HttpStatusCode.Unauthorized)
                            return StatusCode(401, "Неверная почта или пароль");

                        else if (response.StatusCode ==
                                 HttpStatusCode.Forbidden)
                            return StatusCode(403, "Доступ запрещён");

                        else
                            return StatusCode(503,
                                "Сервис авторизации недоступен");
                    }
                }
            }
            catch (HttpRequestException)
            {
                return StatusCode(503,
                    "Не удалось подключиться к серверу авторизации");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(503,
                    "Сервер авторизации не отвечает");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return StatusCode(500,
                    "Внутренняя ошибка сервера");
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