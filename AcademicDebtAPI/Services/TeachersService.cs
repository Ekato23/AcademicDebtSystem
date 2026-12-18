using System.Net;
using System.Text.Json;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class TeachersService(IHttpClientFactory clients)
{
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
