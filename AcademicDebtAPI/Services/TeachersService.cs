using System.Net;
using System.Text.Json;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class TeachersService(IHttpClientFactory clients)
{
    public async Task<long?> FindTeacherIdByEmployeeIdAsync(long employeeId, CancellationToken ct = default)
    {
        using var client = clients.CreateClient("TeachersApi");
        var links = await client.GetFromJsonAsync<List<TeacherLink>>("api/Teacher", ct)
            ?? throw new JsonException("Пустой ответ сервиса преподавателей.");
        if (links.Any(t => t.EmployeeId.HasValue && t.ExternalId.HasValue && t.EmployeeId != t.ExternalId))
            throw new JsonException("В расписании указаны противоречивые идентификаторы сотрудника.");
        var matches = links.Where(t => (t.ExternalId ?? t.EmployeeId) == employeeId && t.Id > 0).ToList();
        if (matches.Count > 1) throw new JsonException("Сотрудник связан с несколькими преподавателями.");
        return matches.SingleOrDefault()?.Id;
    }

    private sealed record TeacherLink(long Id, long? EmployeeId, long? ExternalId);

    public async Task<List<Teacher>> GetAllTeachersAsync(CancellationToken ct = default)
    {
        using var client = clients.CreateClient("TeachersApi");
        return await client.GetFromJsonAsync<List<Teacher>>("api/Teacher", ct)
            ?? throw new JsonException("Пустой ответ сервиса преподавателей.");
    }

    public async Task<Teacher?> GetTeacherByIdAsync(long id, CancellationToken ct = default)
    {
        using var client = clients.CreateClient("TeachersApi");
        using var response = await client.GetAsync($"api/Teacher/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Teacher>(ct)
            ?? throw new JsonException("Пустой ответ сервиса преподавателей.");
    }
}
