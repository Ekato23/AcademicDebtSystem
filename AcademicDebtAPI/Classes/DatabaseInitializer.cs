using AcademicDebtAPI.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Classes;

public static class DatabaseInitializer
{
    public static Task<bool> InitializeAsync(AppDbContext context, CancellationToken ct = default) =>
        context.Database.EnsureCreatedAsync(ct);

    public static bool IsDatabaseError(Exception exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
            if (current is DbException) return true;
        return false;
    }
}
