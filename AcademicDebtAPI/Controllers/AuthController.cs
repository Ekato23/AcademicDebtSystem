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
        readonly ApplicationTokenService tokens;
        readonly OfflineFallback fallback;
        public class LoginData
        {
            public string? Email { get; set; }
            public string? Login { get; set; }
            public string Password { get; set; } = null!;
        }
        public AuthController(IOptions<AdmissionAPI> admissionAPI, IHttpClientFactory clients, HiringAuthenticationService hiring, ApplicationTokenService tokens, OfflineFallback fallback)
        {
            this.admissionAPI = admissionAPI.Value;
            this.clients = clients;
            this.hiring = hiring;
            this.tokens = tokens;
            this.fallback = fallback;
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

            if (login == OfflineFallback.LocalTeacherLogin)
            {
                if (!fallback.Enabled)
                    return Unauthorized(new { message = "Локальный тестовый вход выключен. Запустите API в Development и включите OfflineFallback:Enabled." });
                var local = fallback.TryTeacherLogin(login, data.Password, tokens);
                return local == null
                    ? Unauthorized(new { message = "Неверный пароль локального тестового преподавателя." })
                    : Ok(local.Body);
            }

            var admissions = fallback.Enabled && login == "demo.teacher"
                ? new LoginAttempt(401) : await TryAdmissionsLogin(login, data.Password, ct);
            if (admissions.StatusCode == 200) return Ok(admissions.Body);
            var employee = await hiring.LoginAsync(login, data.Password, ct);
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
            if (!Uri.TryCreate(admissionAPI.Url?.Trim(), UriKind.Absolute, out var address) ||
                (address.Scheme != "https" && !(address.Scheme == "http" && address.IsLoopback)))
                return new(503);
            address = AdmissionsService.NormalizeBaseAddress(address);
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
                    var token = document.RootElement.EnumerateObject()
                        .First(p => p.Name.Equals("token", StringComparison.OrdinalIgnoreCase)).Value.GetString();
                    using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(address, "api/Auth/me"));
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    using var profileResponse = await client.SendAsync(request, ct);
                    if (profileResponse.StatusCode == HttpStatusCode.Unauthorized)
                        return new(502, new { message = "Приёмная комиссия не подтвердила выданный токен." });
                    profileResponse.EnsureSuccessStatusCode();
                    var profile = await profileResponse.Content.ReadFromJsonAsync<AdmissionsProfile>(ct);
                    if (profile == null || profile.Id <= 0 || string.IsNullOrWhiteSpace(profile.Email))
                        return new(502);
                    if (!profile.IsActive || profile.IsStudent != true || profile.ApplicantId is not > 0)
                        return new(403, new { message = "Вход доступен активным зачисленным студентам. Проверьте статус в приёмной комиссии." });
                    return new(200, tokens.IssueStudent(profile.Id, profile.ApplicantId.Value, profile.Email, profile.DisplayName));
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
            catch (InvalidOperationException ex) { return new(503, new { message = ex.Message }); }
        }

        private sealed record AdmissionsProfile(long Id, string? Email, bool IsActive, long? ApplicantId, bool? IsStudent, string? DisplayName);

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
                    TeacherId = User.FindFirst("teacher_id")?.Value,
                    IsOffline = User.FindFirst("auth_source")?.Value == "offline"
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
