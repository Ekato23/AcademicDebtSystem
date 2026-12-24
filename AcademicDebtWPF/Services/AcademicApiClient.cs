using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Common.DTOs;
using Common.Models;

namespace AcademicDebtWPF.Services;

public sealed class AcademicApiClient : IDisposable
{
    private readonly HttpClient http;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AcademicApiClient(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var address) ||
            (address.Scheme != "https" && !(address.Scheme == "http" && address.IsLoopback)))
            throw new InvalidOperationException("Укажите HTTPS-адрес сервера или http://localhost:5208/ для локального запуска.");
        http = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(120) };
        http.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
    }

    public async Task<StudentProfile> LoginAsync(string login, string password, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new { login, password }, ct);
        await CheckAsync(response, ct);
        var session = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, ct);
        if (string.IsNullOrWhiteSpace(session?.Token)) throw new InvalidOperationException("Сервер не вернул токен входа.");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        var profile = await GetAsync<StudentProfile>("api/auth/me", ct);
        if (profile.Role != "student" || !long.TryParse(profile.StudentId, out var id) || id <= 0)
        {
            http.DefaultRequestHeaders.Authorization = null;
            throw new InvalidOperationException("Анализ доступен для подтверждённой учётной записи студента.");
        }
        return profile;
    }

    public Task<List<Debt>> GetDebtsAsync(CancellationToken ct) => GetAsync<List<Debt>>("api/debts", ct);
    public Task<List<Subject>> GetSubjectsAsync(CancellationToken ct) => GetAsync<List<Subject>>("api/Subjects", ct);
    public Task<DebtAiContext> GetContextAsync(long id, CancellationToken ct) => GetAsync<DebtAiContext>($"api/debts/{id}/ai/context", ct);

    public async Task<DebtAiAnalysis> AnalyzeAsync(long id, CancellationToken ct)
    {
        using var response = await http.PostAsync($"api/debts/{id}/ai/analysis", null, ct);
        await CheckAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<DebtAiAnalysis>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Сервер не вернул рекомендации.");
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        await CheckAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Получен пустой ответ сервера.");
    }

    private static async Task CheckAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync(ct);
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind == JsonValueKind.String)
                text = document.RootElement.GetString() ?? "";
            else if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                text = "";
                foreach (var key in new[] { "message", "detail", "title" })
                    if (document.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
                    { text = value.GetString() ?? ""; break; }
            }
        }
        catch (JsonException) { text = ""; }
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(text)
            ? $"Сервер недоступен или не выполнил запрос (HTTP {(int)response.StatusCode})." : text);
    }

    public void Dispose() => http.Dispose();
    private sealed record LoginResponse(string Token);
    public sealed record StudentProfile(string? Id, string? Email, string? Login, string Role, string? StudentId);
}
