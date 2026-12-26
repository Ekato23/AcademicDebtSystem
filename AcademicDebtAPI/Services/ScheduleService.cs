using System.Net;
using System.Text.Json;
using Common.DTOs;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class ScheduleService(IHttpClientFactory clients, OfflineFallback fallback)
{
    public Task<List<Subject>> GetSubjectsAsync(CancellationToken ct = default) =>
        fallback.ReadAsync("subjects", () => GetRequiredAsync<List<Subject>>("api/Disciplines", ct), fallback.Subjects, ct);

    public Task<Subject?> GetSubjectAsync(long id, CancellationToken ct = default)
    {
        if (fallback.Enabled && id == OfflineFallback.DemoId)
            return Task.FromResult(fallback.Subjects().FirstOrDefault(s => s.Id == id));
        return fallback.ReadAsync<Subject?>($"subject/{id}", () => GetAsync<Subject>($"api/Disciplines/{id}", ct),
            () => fallback.Cached("subjects", fallback.Subjects).FirstOrDefault(s => s.Id == id), ct);
    }

    public async Task<List<TeachingAssignmentDto>> GetAssignmentsAsync(CancellationToken ct = default) =>
        await fallback.ReadAsync("assignments", async () =>
            (await GetRequiredAsync<List<StudyAssignment>>("api/TeacherSubjects", ct)).Select(Map).ToList(), fallback.Assignments, ct);

    public async Task<TeachingAssignmentDto?> GetAssignmentAsync(long id, CancellationToken ct = default)
    {
        return await fallback.ReadAsync<TeachingAssignmentDto?>($"assignment/{id}", async () =>
        {
            var assignment = await GetAsync<StudyAssignment>($"api/TeacherSubjects/{id}", ct);
            return assignment == null ? null : Map(assignment);
        }, () => fallback.Cached("assignments", fallback.Assignments).FirstOrDefault(a => a.Id == id), ct);
    }

    private async Task<T> GetRequiredAsync<T>(string path, CancellationToken ct) where T : class =>
        await GetAsync<T>(path, ct) ?? throw new JsonException("Пустой ответ сервиса расписания.");

    private async Task<T?> GetAsync<T>(string path, CancellationToken ct) where T : class
    {
        using var client = clients.CreateClient("ScheduleApi");
        using var response = await client.GetAsync(path, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct)
            ?? throw new JsonException("Пустой ответ сервиса расписания.");
    }

    private static TeachingAssignmentDto Map(StudyAssignment assignment) =>
        new(assignment.Id, assignment.TeacherId, assignment.DisciplinesId, assignment.GroupId);

    private sealed record StudyAssignment(long Id, long TeacherId, long DisciplinesId, long GroupId);
}
