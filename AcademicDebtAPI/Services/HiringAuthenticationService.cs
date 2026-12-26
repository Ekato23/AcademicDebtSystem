using System.Net;
using System.Text.Json;

namespace AcademicDebtAPI.Services;

public record LoginAttempt(int StatusCode, object? Body = null, string? Json = null);

public sealed class HiringAuthenticationService(
    IHttpClientFactory clients, IConfiguration configuration,
    TeachersService teachers, ApplicationTokenService tokens, OfflineFallback fallback)
{
    public async Task<LoginAttempt> LoginAsync(string login, string password, CancellationToken ct)
    {
        var url = configuration["HiringAPI:Url"];
        if (string.IsNullOrWhiteSpace(url))
            return fallback.TryTeacherLogin(login, password, tokens) ?? Error(503, "Не задан адрес HiringAPI:Url системы найма.");
        if (!Uri.TryCreate(url.TrimEnd('/') + "/", UriKind.Absolute, out var address) ||
            (address.Scheme != "https" && !(address.Scheme == "http" && address.IsLoopback)))
            return Error(503, "Для HiringAPI:Url укажите корень HTTPS API найма.");
        var service = "Система найма";
        try
        {
            using var client = clients.CreateClient("HiringLogin");
            using var response = await client.PostAsJsonAsync(new Uri(address, "api/integration/employee"),
                new { login, password }, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return Error(401, "Неверный логин или пароль сотрудника.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return Error(403, "Система найма запретила вход. Проверьте статус сотрудника и необходимость смены временного пароля.");
            if (response.StatusCode == HttpStatusCode.NotFound)
                return fallback.TryTeacherLogin(login, password, tokens) ?? Error(503, "В системе найма не найден POST /api/integration/employee. Проверьте HiringAPI:Url и запуск нужного API.");
            response.EnsureSuccessStatusCode();
            var employee = await response.Content.ReadFromJsonAsync<EmployeeInfo>(ct);
            if (employee == null || employee.UserId <= 0 || employee.EmployeeId <= 0 ||
                string.IsNullOrWhiteSpace(employee.Login) || string.IsNullOrWhiteSpace(employee.Position))
                return Error(502, "Некорректный ответ авторизации системы найма.");
            if (!employee.Position.Contains("преподаватель", StringComparison.OrdinalIgnoreCase))
                return Error(403, "Учётная запись подтверждена, но должность не предоставляет роль преподавателя.");
            if (fallback.Enabled && employee.Login == "demo.teacher" &&
                configuration.GetValue<long?>("OfflineFallback:DemoEmployeeId") == employee.EmployeeId)
                return new LoginAttempt(200, tokens.IssueTeacher(employee.UserId, employee.EmployeeId,
                    OfflineFallback.DemoId, employee.Login, employee.FullName, "offline"));
            service = "Сервис расписания";
            var teacherId = await teachers.FindTeacherIdByEmployeeIdAsync(employee.EmployeeId, ct);
            if (teacherId == null)
                return Error(403, "Сотрудник не связан с преподавателем в расписании. Синхронизируйте преподавателей и проверьте externalId — ID сотрудника из системы найма.");
            return new LoginAttempt(200, tokens.IssueTeacher(employee.UserId, employee.EmployeeId,
                teacherId.Value, employee.Login, employee.FullName));
        }
        catch (JsonException) { return (service == "Система найма" ? fallback.TryTeacherLogin(login, password, tokens) : null)
            ?? Error(502, $"{service} вернул пустой или некорректный ответ. Проверьте адрес и данные сервиса."); }
        catch (HttpRequestException ex)
        {
            return (service == "Система найма" && OfflineFallback.IsUnavailable(ex, ct)
                ? fallback.TryTeacherLogin(login, password, tokens) : null)
                ?? Error(503, $"{service} недоступен. Проверьте адрес туннеля и запуск API.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return (service == "Система найма" ? fallback.TryTeacherLogin(login, password, tokens) : null)
            ?? Error(503, $"{service} не отвечает. Проверьте адрес туннеля и запуск API."); }
        catch (InvalidOperationException ex) { return Error(503, ex.Message); }
    }

    private static LoginAttempt Error(int status, string message) => new(status, new { message });
    private sealed record EmployeeInfo(long UserId, long EmployeeId, string Login, string FullName, string Position);
}
