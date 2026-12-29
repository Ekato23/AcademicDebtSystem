using AcademicDebtAPI.Data;
using Common.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AcademicDebtAPI.Services;

public sealed class LocalCatalogService(AppDbContext db)
{
    public Task EnsureTeacherAsync(Teacher teacher, CancellationToken ct = default) => StoreAsync(teacher, teacher.Id, ct);

    public async Task EnsureTeachingAsync(Teacher teacher, Subject subject, CancellationToken ct = default)
    {
        await StoreAsync(teacher, teacher.Id, ct);
        await StoreAsync(subject, subject.Id, ct);
    }

    public async Task EnsureStudentAsync(Applicant student, Group? group, CancellationToken ct = default)
    {
        if (student.UserId <= 0 || string.IsNullOrWhiteSpace(student.Email))
            throw new JsonException("Сервис студентов не вернул ID пользователя или электронную почту.");
        if (group != null) await StoreAsync(group, group.Id, ct);
        await StoreAsync(new User { Id = student.UserId, Email = student.Email, Role = "student" }, student.UserId, ct);
        await StoreAsync(student, student.Id, ct);
    }

    public async Task EnsureDebtAsync(Applicant student, Group group, Teacher teacher, Subject subject, CancellationToken ct = default)
    {
        await EnsureStudentAsync(student, group, ct);
        await EnsureTeachingAsync(teacher, subject, ct);
    }

    private async Task StoreAsync<T>(T value, long id, CancellationToken ct) where T : class
    {
        var existing = await db.Set<T>().FindAsync(new object[] { id }, ct);
        if (existing == null) db.Set<T>().Add(value);
        else db.Entry(existing).CurrentValues.SetValues(value);
        await db.SaveChangesAsync(ct);
    }
}
