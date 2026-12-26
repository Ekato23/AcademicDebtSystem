using System.Net;
using System.Text.Json;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class TeachersService(IHttpClientFactory clients, OfflineFallback fallback)
{
    public async Task<long?> FindTeacherIdByEmployeeIdAsync(long employeeId, CancellationToken ct = default)
    {
        var links = await GetLinksAsync(ct, true);
        if (links.Any(t => t.EmployeeId.HasValue && t.ExternalId.HasValue && t.EmployeeId != t.ExternalId))
            throw new JsonException("В расписании указаны противоречивые идентификаторы сотрудника.");
        var matches = links.Where(t => (t.ExternalId ?? t.EmployeeId) == employeeId && t.Id > 0).ToList();
        if (matches.Count > 1) throw new JsonException("Сотрудник связан с несколькими преподавателями.");
        return matches.SingleOrDefault()?.Id;
    }

    public async Task<List<Teacher>> GetAllTeachersAsync(CancellationToken ct = default)
        => (await GetLinksAsync(ct)).Select(Map).ToList();

    private Task<List<OfflineTeacher>> GetLinksAsync(CancellationToken ct, bool forAuthentication = false) =>
        fallback.ReadAsync("teachers", async () =>
    {
        using var client = clients.CreateClient("TeachersApi");
        return await client.GetFromJsonAsync<List<OfflineTeacher>>("api/Teacher", ct)
            ?? throw new JsonException("Пустой ответ сервиса преподавателей.");
    }, () => forAuthentication ? new List<OfflineTeacher>() : fallback.Teachers(), ct);

    public Task<Teacher?> GetTeacherByIdAsync(long id, CancellationToken ct = default)
    {
        if (fallback.Enabled && id == OfflineFallback.DemoId)
            return Task.FromResult<Teacher?>(Map(fallback.Teachers().Single(t => t.Id == id)));
        return fallback.ReadAsync<Teacher?>($"teacher/{id}", async () =>
        {
            using var client = clients.CreateClient("TeachersApi");
            using var response = await client.GetAsync($"api/Teacher/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<Teacher>(ct)
                ?? throw new JsonException("Пустой ответ сервиса преподавателей.");
        }, () => fallback.Cached("teachers", fallback.Teachers).FirstOrDefault(t => t.Id == id) is { } t ? Map(t) : null, ct);
    }

    private static Teacher Map(OfflineTeacher t) => new() { Id = t.Id, LastName = t.LastName, FirstName = t.FirstName, MiddleName = t.MiddleName };
}
