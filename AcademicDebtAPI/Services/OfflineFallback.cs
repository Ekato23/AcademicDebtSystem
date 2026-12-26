using System.Text.Json;
using Common.DTOs;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed record OfflineTeacher(long Id, long? EmployeeId, long? ExternalId,
    string LastName, string FirstName, string? MiddleName);

public sealed class OfflineFallback
{
    public const long DemoId = 900000001;
    public const string LocalTeacherLogin = "local.teacher";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Dictionary<string, string> cache = new();
    private readonly object gate = new();
    private readonly string cachePath;
    private readonly string teachersSource;
    private readonly string scheduleSource;
    private readonly IHttpContextAccessor context;
    private readonly ILogger<OfflineFallback> logger;
    public bool Enabled { get; }
    private bool DemoSession => Enabled && context.HttpContext?.User.FindFirst("auth_source")?.Value == "offline";

    public OfflineFallback(IConfiguration configuration, IWebHostEnvironment environment,
        IHttpContextAccessor context, ILogger<OfflineFallback> logger)
    {
        this.context = context;
        this.logger = logger;
        teachersSource = configuration["ExternalApis:TeachersUrl"] ?? "";
        scheduleSource = configuration["ScheduleAPI:Url"] ?? "";
        Enabled = environment.IsDevelopment() && configuration.GetValue("OfflineFallback:Enabled", false);
        cachePath = Path.Combine(configuration["OfflineFallback:CacheDirectory"] ??
            Path.Combine(environment.ContentRootPath, "App_Data"), "offline-cache.json");
        if (Enabled && File.Exists(cachePath))
        {
            try { cache = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(cachePath), JsonOptions) ?? new(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            { logger.LogWarning("Не удалось прочитать резервные справочники: {Message}", ex.Message); }
        }
    }

    public async Task<T> ReadAsync<T>(string key, Func<Task<T>> live, Func<T> samples, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (DemoSession) { MarkOffline(); return samples(); }
        try
        {
            var result = await live();
            if (Enabled && result != null)
            {
                lock (gate)
                {
                    cache[ScopedKey(key)] = JsonSerializer.Serialize(result, JsonOptions);
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                        File.WriteAllText(cachePath + ".tmp", JsonSerializer.Serialize(cache, JsonOptions));
                        File.Move(cachePath + ".tmp", cachePath, true);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    { logger.LogWarning("Резервный справочник сохранён только в памяти: {Message}", ex.Message); }
                }
            }
            return result;
        }
        catch (Exception ex) when (Enabled && IsUnavailable(ex, ct))
        {
            MarkOffline();
            logger.LogWarning("Внешний справочник {Catalog} недоступен. Используются резервные данные.", key);
            return Cached(key, samples);
        }
    }

    public T Cached<T>(string key, Func<T> samples)
    {
        lock (gate)
        {
            if (cache.TryGetValue(ScopedKey(key), out var json))
            {
                try { if (JsonSerializer.Deserialize<T>(json, JsonOptions) is T result) return result; }
                catch (JsonException) { }
            }
        }
        return samples();
    }

    private string ScopedKey(string key) =>
        (key == "teachers" || key.StartsWith("teacher/") ? teachersSource : scheduleSource) + "|" + key;

    public LoginAttempt? TryTeacherLogin(string login, string password, ApplicationTokenService tokens)
    {
        if (!Enabled || (login != "demo.teacher" && login != LocalTeacherLogin) || password != "Demo123!") return null;
        MarkOffline();
        return new(200, tokens.IssueTeacher(DemoId, DemoId, DemoId, login, "Тестовый преподаватель", "offline"));
    }

    public static bool IsUnavailable(Exception ex, CancellationToken ct) =>
        !ct.IsCancellationRequested && (ex is JsonException ||
        ex is OperationCanceledException || ex is HttpRequestException http &&
        (http.StatusCode == null || http.StatusCode == System.Net.HttpStatusCode.NotFound ||
         http.StatusCode == System.Net.HttpStatusCode.RequestTimeout ||
         http.StatusCode == System.Net.HttpStatusCode.TooManyRequests || (int)http.StatusCode >= 500));

    private void MarkOffline()
    {
        if (context.HttpContext is { Response.HasStarted: false } http)
            http.Response.Headers["X-Offline-Data"] = "true";
    }

    public List<OfflineTeacher> Teachers() =>
    [
        new(2, null, 3, "Суслова", "Мария", "Сергеевна"),
        new(DemoId, null, DemoId, "Тестовый", "Преподаватель", null)
    ];

    public List<Subject> Subjects() =>
    [
        new() { Id = 2, Name = "Базы данных", Code = "ОП.02", Description = "Проектирование таблиц, связей и SQL-запросов.", AssessmentCriteria = "Корректность схемы и запросов" },
        new() { Id = DemoId, Name = "Тестовая дисциплина", Code = "TEST.01", Description = "Основы проектирования баз данных: таблицы, ключи, связи и SQL-запросы.", AssessmentCriteria = "Правильные связи между таблицами, работающие запросы и объяснение решения" }
    ];

    public List<TeachingAssignmentDto> Assignments() =>
    [
        new(900000010, 2, 2, 1),
        new(900000011, DemoId, DemoId, 1),
        new(900000012, DemoId, DemoId, 2),
        new(900000013, DemoId, DemoId, 4)
    ];
}
