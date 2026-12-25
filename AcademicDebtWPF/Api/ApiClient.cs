using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AcademicDebtWPF.Api;

public static class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HttpClient Http = CreateHttpClient(30);
    private static readonly HttpClient AiHttp = CreateHttpClient(120);
    private static string _baseUrl = LoadBaseUrl();
    private static string? _token;

    public static string BaseUrl => _baseUrl;
    public static string? Token => _token;
    public static JsonElement? CurrentUser { get; private set; }
    public static bool IsAuthenticated => !string.IsNullOrWhiteSpace(_token) && CurrentUser.HasValue;
    public static event Action? AuthenticationExpired;

    public static void SetBaseUrl(string value)
    {
        if (!Uri.TryCreate(value.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Введите полный адрес API, например http://localhost:5208/.");

        if (_baseUrl != uri.ToString()) Logout();
        _baseUrl = uri.ToString();
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new ApiSettings(_baseUrl)));
    }

    public static async Task LoginAsync(string login, string password, CancellationToken ct = default)
    {
        Logout();
        using var response = await Http.PostAsJsonAsync(new Uri(new Uri(_baseUrl), "api/auth/login"),
            new { login, password }, JsonOptions, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new ApiException(GetMessage(body, "Не удалось войти"), (int)response.StatusCode);

        using var document = JsonDocument.Parse(body);
        if (!FindString(document.RootElement, "token", out var token) || string.IsNullOrWhiteSpace(token))
            throw new ApiException("Сервер не вернул токен авторизации.");

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(_baseUrl), "api/auth/me"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var profileResponse = await Http.SendAsync(request, ct);
        var profileBody = await profileResponse.Content.ReadAsStringAsync(ct);
        if (!profileResponse.IsSuccessStatusCode)
            throw new ApiException(profileResponse.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "API не принял выданный токен. Проверьте адрес нашего API и обновите сервер до последней версии."
                : GetMessage(profileBody, "Не удалось получить профиль пользователя."), (int)profileResponse.StatusCode);
        using var profile = JsonDocument.Parse(profileBody);
        if (!FindString(profile.RootElement, "role", out var role) ||
            role.ToLowerInvariant() is not ("teacher" or "student" or "admin" or "department_head"))
            throw new ApiException("Сервер не подтвердил роль пользователя.");
        if ((role.Equals("teacher", StringComparison.OrdinalIgnoreCase) && !HasId(profile.RootElement, "teacherId")) ||
            (role.Equals("student", StringComparison.OrdinalIgnoreCase) && !HasId(profile.RootElement, "studentId")))
            throw new ApiException("В профиле отсутствует ID преподавателя или студента. Проверьте связь с внешним сервисом.");
        CurrentUser = profile.RootElement.Clone();
        _token = token;
    }

    public static void Logout()
    {
        _token = null;
        CurrentUser = null;
    }

    public static Task<T> GetAsync<T>(string path, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Get, path, null, ct);
    public static Task<T> PostAsync<T>(string path, object body, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Post, path, body, ct);
    public static Task<T> PutAsync<T>(string path, object body, CancellationToken ct = default) => SendAsync<T>(HttpMethod.Put, path, body, ct);
    public static Task DeleteAsync(string path, CancellationToken ct = default) => SendAsync<object?>(HttpMethod.Delete, path, null, ct);

    public static async Task<List<T>> GetDirectoryAsync<T>(string path, List<string> warnings)
    {
        var title = path.TrimStart('/').ToLowerInvariant() switch
        {
            "api/groups" => "Группы",
            "api/students" => "Студенты",
            "api/subjects" => "Дисциплины",
            "api/teachers" => "Преподаватели",
            _ => "Справочник"
        };
        try { return await GetAsync<List<T>>(path); }
        catch (ApiException ex) when (ex.StatusCode is not (401 or 403))
        { warnings.Add($"{title}: {ex.Message}. Недостающие названия показаны по ID."); }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        { warnings.Add($"{title}: справочник недоступен. Недостающие названия показаны по ID."); }
        return [];
    }

    private static async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body != null) request.Content = JsonContent.Create(body, options: JsonOptions);
        var requestToken = _token;
        if (!string.IsNullOrWhiteSpace(requestToken)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", requestToken);

        request.RequestUri = new Uri(new Uri(_baseUrl), path);
        var client = path.EndsWith("/ai/analysis", StringComparison.OrdinalIgnoreCase) ? AiHttp : Http;
        using var response = await client.SendAsync(request, ct);
        var content = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                if (requestToken != null && requestToken == _token)
                {
                    Logout();
                    AuthenticationExpired?.Invoke();
                }
                throw new ApiException("Сеанс завершён или API был перезапущен. Войдите заново.", 401);
            }
            throw new ApiException(GetMessage(content, $"Ошибка API ({(int)response.StatusCode})"), (int)response.StatusCode);
        }
        if (typeof(T) == typeof(object) || string.IsNullOrWhiteSpace(content)) return default!;
        return JsonSerializer.Deserialize<T>(content, JsonOptions)!;
    }

    private static HttpClient CreateHttpClient(int timeoutSeconds)
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
        return client;
    }

    private static bool HasId(JsonElement profile, string name) => profile.ValueKind == JsonValueKind.Object &&
        profile.EnumerateObject().Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
            long.TryParse(p.Value.ToString(), out var id) && id > 0);

    private static bool FindString(JsonElement element, string property, out string value)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var item in element.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase) && item.Value.ValueKind == JsonValueKind.String)
                { value = item.Value.GetString()!; return true; }
                if (item.Value.ValueKind == JsonValueKind.Object && FindString(item.Value, property, out value)) return true;
            }
        value = string.Empty;
        return false;
    }

    private static string GetMessage(string content, string fallback)
    {
        if (string.IsNullOrWhiteSpace(content)) return fallback;
        try
        {
            using var json = JsonDocument.Parse(content);
            if (json.RootElement.ValueKind == JsonValueKind.String) return json.RootElement.GetString() ?? fallback;
            if (json.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var key in new[] { "message", "detail", "title", "error" })
                    if (json.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
                        return value.GetString() ?? fallback;
        }
        catch { }
        return content.Length > 500 ? content[..500] : content;
    }

    private static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AcademicDebtWPF", "settings.json");
    private static string LoadBaseUrl()
    {
        try { return JsonSerializer.Deserialize<ApiSettings>(File.ReadAllText(SettingsPath))?.BaseUrl ?? "http://localhost:5208/"; }
        catch { return "http://localhost:5208/"; }
    }
    private sealed record ApiSettings(string BaseUrl);
}

public sealed class ApiException(string message, int? statusCode = null) : Exception(message)
{
    public int? StatusCode { get; } = statusCode;
}
