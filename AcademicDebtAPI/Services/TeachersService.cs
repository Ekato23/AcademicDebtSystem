using System.Net;
using System.Text.Json;
using Common.Models;

namespace AcademicDebtAPI.Services;

public sealed class TeachersService(HttpClient http)
{
    public async Task<List<Teacher>> GetActiveTeachersAsync(CancellationToken ct = default)
    {
        var employees = await http.GetFromJsonAsync<List<Employee>>("api/Employees?employmentStatus=active", ct)
            ?? throw new JsonException("Пустой список сотрудников.");
        return employees.Where(e => e.PositionName?.Contains("преподаватель", StringComparison.OrdinalIgnoreCase) == true)
            .Select(Map).ToList();
    }

    public async Task<Teacher?> GetTeacherAsync(long id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/Employees/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var employee = await response.Content.ReadFromJsonAsync<Employee>(ct)
            ?? throw new JsonException("Пустой ответ сервиса сотрудников.");
        return employee.PositionName?.Contains("преподаватель", StringComparison.OrdinalIgnoreCase) == true
            ? Map(employee) : null;
    }

    private static Teacher Map(Employee employee) => new()
    {
        Id = employee.EmployeeId, LastName = employee.User?.LastName ?? "Неизвестно",
        FirstName = employee.User?.FirstName ?? "", MiddleName = employee.User?.MiddleName
    };

    private sealed record Employee(long EmployeeId, long UserId, string? PositionName, EmployeeUser? User);
    private sealed record EmployeeUser(string FirstName, string LastName, string? MiddleName);
}
