using Microsoft.AspNetCore.Authorization;
using AcademicDebtAPI.Services;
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
        readonly AdmissionAPI admissionAPI;
        readonly IHttpClientFactory clients;
        readonly HiringAuthenticationService hiring;
        public class LoginData
        {
            public string? Email { get; set; }
            public string? Login { get; set; }
            public string Password { get; set; } = null!;
        }
        public AuthController(IOptions<AdmissionAPI> admissionAPI, IHttpClientFactory clients, HiringAuthenticationService hiring)
        {
            this.admissionAPI = admissionAPI.Value;
            this.clients = clients;
            this.hiring = hiring;
        }

        /// <summary>Вход через приёмную комиссию или систему найма.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(502)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> Login([FromBody] LoginData data, CancellationToken ct)
        {
            var login = (data.Login ?? data.Email)?.Trim();
            if (string.IsNullOrWhiteSpace(login)) return BadRequest("Введите логин или почту");
            if (string.IsNullOrWhiteSpace(data.Password)) return BadRequest("Введите пароль");

            var admissionsTask = TryAdmissionsLogin(login, data.Password, ct);
            var hiringTask = hiring.LoginAsync(login, data.Password, ct);
            await Task.WhenAll(admissionsTask, hiringTask);
            var admissions = await admissionsTask;
            var employee = await hiringTask;

            // Keep the existing Admissions response contract; teacher sessions are issued locally.
            if (admissions.StatusCode == 200) return Content(admissions.Json!, "application/json");
            if (employee.StatusCode == 200) return Ok(employee.Body);
            if (employee.StatusCode == 403) return StatusCode(403, employee.Body);
            if (admissions.StatusCode == 403) return StatusCode(403, admissions.Body);
            if (employee.StatusCode == 502) return StatusCode(502, employee.Body);
            if (admissions.StatusCode == 502)
                return StatusCode(502, new { message = "Некорректный ответ внешнего сервиса авторизации." });
            if (employee.StatusCode == 503) return StatusCode(503, employee.Body);
            if (admissions.StatusCode == 503)
                return StatusCode(503, new { message = "Один из сервисов авторизации недоступен или не настроен. Проверьте AdmissionAPI:Url и HiringAPI:Url." });
            return Unauthorized(new { message = "Неверный логин или пароль." });
        }

        private async Task<LoginAttempt> TryAdmissionsLogin(string login, string password, CancellationToken ct)
        {
            if (!Uri.TryCreate(admissionAPI.Url?.TrimEnd('/') + "/", UriKind.Absolute, out var address) ||
                (address.Scheme != "https" && !(address.Scheme == "http" && address.IsLoopback)))
                return new(503);
            try
            {
                using var client = clients.CreateClient("AdmissionsLogin");
                using var response = await client.PostAsJsonAsync(new Uri(address, "api/auth/login"),
                    new { email = login, password }, ct);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    var json = await response.Content.ReadAsStringAsync(ct);
                    using var document = JsonDocument.Parse(json);
                    if (document.RootElement.ValueKind != JsonValueKind.Object ||
                        !document.RootElement.EnumerateObject().Any(p =>
                            p.Name.Equals("token", StringComparison.OrdinalIgnoreCase) &&
                            p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString())))
                        return new(502);
                    return new(200, Json: json);
                }
                if (response.StatusCode == HttpStatusCode.Unauthorized) return new(401);
                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return new(403, new { message = "Система приёмной комиссии запретила вход." });
                if (response.StatusCode == HttpStatusCode.BadRequest) return new(400);
                return new(503);
            }
            catch (JsonException) { return new(502); }
            catch (HttpRequestException) { return new(503); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return new(503); }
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
                    Login = User.FindFirst("name")?.Value,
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
