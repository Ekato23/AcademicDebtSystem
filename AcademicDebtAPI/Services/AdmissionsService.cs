using System.Net;
using System.Text.Json;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class AdmissionsService(HttpClient http)
{
    public async Task<List<Applicant>> GetStudentsAsync(CancellationToken ct = default)
    {
        var students = await GetAsync<List<ExternalStudent>>("api/Students", ct)
            ?? throw new JsonException("Пустой список студентов.");
        return students.Where(s => s.IsStudent == true || (s.IsStudent == null && s.Status == "student"))
            .Select(MapStudent).OrderBy(s => s.LastName).ToList();
    }

    public async Task<Applicant?> GetStudentAsync(long id, CancellationToken ct = default) =>
        (await GetStudentsAsync(ct)).FirstOrDefault(s => s.Id == id);

    public Task<StudentGroup?> GetStudentGroupAsync(long id, CancellationToken ct = default) =>
        GetAsync<StudentGroup>($"api/Students/{id}/group", ct);

    // The source integration exposes groups through students and /Students/{id}/group.
    public async Task<List<Group>> GetGroupsAsync(CancellationToken ct = default)
    {
        var students = await GetAsync<List<ExternalStudent>>("api/Students", ct)
            ?? throw new JsonException("Пустой список студентов.");
        var groups = new List<Group>();
        foreach (var group in students.Where(s => s.GroupId > 0).GroupBy(s => s.GroupId!.Value))
        {
            var name = group.Select(s => s.GroupName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
            if (string.IsNullOrWhiteSpace(name))
                name = (await GetStudentGroupAsync(group.First().Id, ct))?.GroupName;
            if (string.IsNullOrWhiteSpace(name))
                throw new JsonException("Не получено название учебной группы.");
            groups.Add(new Group { Id = group.Key, Name = name });
        }
        return groups.OrderBy(g => g.Name).ToList();
    }

    public async Task<Group?> GetGroupAsync(long id, CancellationToken ct = default) =>
        (await GetGroupsAsync(ct)).FirstOrDefault(g => g.Id == id);

    private async Task<T?> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    private static Applicant MapStudent(ExternalStudent student)
    {
        var name = (student.FullName ?? "").Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        return new Applicant
        {
            Id = student.Id, UserId = student.UserId, GroupId = student.GroupId, Status = "student",
            LastName = student.LastName ?? name.ElementAtOrDefault(0) ?? "",
            FirstName = student.FirstName ?? name.ElementAtOrDefault(1) ?? "",
            MiddleName = student.MiddleName ?? name.ElementAtOrDefault(2)
        };
    }

    private sealed record ExternalStudent(long Id, long UserId, string? FullName,
        string? LastName, string? FirstName, string? MiddleName, bool? IsStudent,
        string? Status, long? GroupId, string? GroupName);

    public sealed record StudentGroup(long StudentId, long GroupId, string GroupName,
        string SubjectCode, string SubjectName, int AdmissionYear, int Course);
}
