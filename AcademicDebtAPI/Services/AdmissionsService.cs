using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Common.DTOs;
using Common.Models;

namespace AcademicDebtAPI.Services;

public class AdmissionsService
{
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private readonly string BaseUrl;
    private readonly string AdminEmail;
    private readonly string AdminPassword;

    private string? _cachedToken;
    private DateTime _tokenExpiresAt = DateTime.MinValue;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AdmissionsService(HttpClient http, IConfiguration configuration)
    {
        BaseUrl = configuration["AdmissionAPI:Url"]!;
        AdminEmail = configuration["AdmissionAPI:Email"]!;
        AdminPassword = configuration["AdmissionAPI:Password"]!;
        _http = http;
        _http.BaseAddress = NormalizeBaseAddress(new Uri(BaseUrl.Trim()));
        _http.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
    }

    internal static Uri NormalizeBaseAddress(Uri address)
    {
        var builder = new UriBuilder(address);
        var swaggerIndex = builder.Path.IndexOf("/swagger", StringComparison.OrdinalIgnoreCase);
        var path = swaggerIndex < 0 ? builder.Path : builder.Path[..swaggerIndex];
        builder.Path = path.TrimEnd('/') + "/";
        builder.Query = string.Empty;
        builder.Fragment = string.Empty;
        return builder.Uri;
    }

    private async Task<string> GetTokenAsync()
    {
        if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiresAt.AddMinutes(-5))
            return _cachedToken;

        await _tokenLock.WaitAsync();
        try
        {
            if (!string.IsNullOrEmpty(_cachedToken) && DateTime.UtcNow < _tokenExpiresAt.AddMinutes(-5))
                return _cachedToken;

            var response = await _http.PostAsJsonAsync("api/Auth/token", new
            {
                email = AdminEmail,
                password = AdminPassword
            });
            response.EnsureSuccessStatusCode();

            var authData = await response.Content.ReadFromJsonAsync<AdmissionsTokenResponse>(JsonOptions)
                           ?? throw new InvalidOperationException("Пустой ответ при авторизации в Admissions.Api");

            _cachedToken = authData.Token;
            _tokenExpiresAt = authData.ExpiresAt.ToUniversalTime();
            return _cachedToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task<List<ExternalStudentDto>>GetAllStudentsAsync()
    {
        var token = await GetTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/Students");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ExternalStudentDto>>(JsonOptions) ?? new List<ExternalStudentDto>();
    }

    public async Task<StudentGroupDto?> GetStudentGroupAsync(int studentId)
    {
        var token = await GetTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/Students/{studentId}/group");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<StudentGroupDto>(JsonOptions);
    }

    public async Task<List<Applicant>> GetStudentsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return (await GetAllStudentsAsync()).Where(s => s.IsStudent)
            .Select(MapStudent).OrderBy(s => s.LastName).ToList();
    }

    public async Task<Applicant?> GetStudentAsync(long id, CancellationToken ct = default) =>
        (await GetStudentsAsync(ct)).FirstOrDefault(s => s.Id == id);

    public Task<StudentGroupDto?> GetStudentGroupAsync(long id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return id is > 0 and <= int.MaxValue
            ? GetStudentGroupAsync((int)id) : Task.FromResult<StudentGroupDto?>(null);
    }

    public async Task<List<Group>> GetGroupsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var students = await GetAllStudentsAsync();
        var groups = new List<Group>();
        foreach (var group in students.Where(s => s.GroupId > 0).GroupBy(s => s.GroupId!.Value))
        {
            var name = group.Select(s => s.GroupName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
            if (string.IsNullOrWhiteSpace(name))
                name = (await GetStudentGroupAsync(group.First().Id))?.GroupName;
            if (string.IsNullOrWhiteSpace(name))
                throw new JsonException("Не получено название учебной группы.");
            groups.Add(new Group { Id = group.Key, Name = name });
        }
        return groups.OrderBy(g => g.Name).ToList();
    }

    public async Task<Group?> GetGroupAsync(long id, CancellationToken ct = default) =>
        (await GetGroupsAsync(ct)).FirstOrDefault(g => g.Id == id);

    private static Applicant MapStudent(ExternalStudentDto student)
    {
        var name = student.FullName.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        return new Applicant
        {
            Id = student.Id, UserId = student.UserId, Email = student.Email, GroupId = student.GroupId, Status = "student",
            LastName = name.ElementAtOrDefault(0) ?? "",
            FirstName = name.ElementAtOrDefault(1) ?? "",
            MiddleName = name.ElementAtOrDefault(2)
        };
    }
}
