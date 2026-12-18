using Common.DTOs;
using System.Collections.Generic;

namespace AcademicDebtAPI.Services
{
    public class TeachersService
    {
        private readonly IHttpClientFactory _httpFactory;

        public TeachersService(IHttpClientFactory httpFactory)
        {
            _httpFactory = httpFactory;
        }

        public async Task<List<TeacherDto>> GetActiveTeachersAsync(bool onlyTeachers = false)
        {
            var client = _httpFactory.CreateClient("TeachersApi");

            var employees = await client.GetFromJsonAsync <List<ExternalEmployeeDto>>(
                "api/Employees?employmentStatus=active") ?? new();

            if (onlyTeachers)
            {
                employees = employees
                    .Where(e => e.PositionName.Contains("преподаватель", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return employees.Select(MapToTeacher).ToList();
        }

        public async Task<TeacherDto?> GetTeacherByIdAsync(long id)
        {
            var client = _httpFactory.CreateClient("TeachersApi");

            var response = await client.GetAsync($"api/Employees/{id}");
            if (!response.IsSuccessStatusCode)
                return null;

            var employee = await response.Content.ReadFromJsonAsync<ExternalEmployeeDto>();
            return employee == null ? null : MapToTeacher(employee);
        }

        private static TeacherDto MapToTeacher(ExternalEmployeeDto e)
        {
            var fullName = e.User != null
                ? $"{e.User.LastName} {e.User.FirstName} {e.User.MiddleName}".Trim()
                : "Неизвестно";

            return new TeacherDto(
                e.EmployeeId,
                e.UserId,
                fullName,
                e.PositionName,
                e.User?.Email
            );
        }
    }
}
