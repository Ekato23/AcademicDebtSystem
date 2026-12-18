namespace Common.DTOs
{
    public record ExternalUserDto(long UserId, string Email, string FirstName, string LastName, string? MiddleName, string? Phone);
    public record ExternalEmployeeDto(long EmployeeId, long UserId, string PositionName, string EmploymentsStatus, ExternalUserDto? User);
    public record TeacherDto(long EmployeeId, long UserId, string FullName, string PositionName, string? Email);
}
