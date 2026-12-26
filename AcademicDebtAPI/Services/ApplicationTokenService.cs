using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace AcademicDebtAPI.Services;

public sealed class ApplicationTokenService
{
    public string Issuer { get; }
    public string Audience { get; }
    public SymmetricSecurityKey? SigningKey { get; }

    public ApplicationTokenService(IConfiguration configuration, IHostEnvironment environment)
    {
        Issuer = configuration["Jwt:Issuer"] is { Length: > 0 } issuer ? issuer : "AcademicDebtSystem";
        Audience = configuration["Jwt:Audience"] is { Length: > 0 } audience ? audience : "AcademicDebtSystem.Client";
        var key = configuration["Jwt:SigningKey"];
        if (!string.IsNullOrWhiteSpace(key))
            SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        else if (environment.IsDevelopment())
            SigningKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
    }

    public object IssueTeacher(long userId, long employeeId, long teacherId, string login, string fullName, string source = "hiring")
    {
        if (SigningKey == null || SigningKey.KeySize < 256)
            throw new InvalidOperationException("Настройте Jwt:SigningKey длиной не менее 32 байт для входа в приложение.");
        var expiresAt = DateTime.UtcNow.AddHours(1);
        var claims = new[]
        {
            new Claim("sub", $"{source}:{userId}"), new Claim("name", login),
            new Claim("role", "teacher"), new Claim("teacher_id", teacherId.ToString()),
            new Claim("employee_id", employeeId.ToString()), new Claim("auth_source", source)
        };
        var jwt = new JwtSecurityToken(Issuer, Audience, claims, expires: expiresAt,
            signingCredentials: new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));
        return new
        {
            Token = new JwtSecurityTokenHandler().WriteToken(jwt), ExpiresAt = expiresAt,
            Id = $"{source}:{userId}", UserId = userId, EmployeeId = employeeId,
            TeacherId = teacherId, Role = "teacher", Login = login, FullName = fullName,
            IsOffline = source == "offline"
        };
    }

    public object IssueStudent(long userId, long studentId, string email, string? fullName)
    {
        if (SigningKey == null || SigningKey.KeySize < 256)
            throw new InvalidOperationException("Настройте Jwt:SigningKey длиной не менее 32 байт для входа в приложение.");
        var expiresAt = DateTime.UtcNow.AddHours(1);
        var claims = new[]
        {
            new Claim("sub", $"admissions:{userId}"), new Claim("name", email), new Claim("email", email),
            new Claim("role", "student"), new Claim("student_id", studentId.ToString()),
            new Claim("auth_source", "admissions")
        };
        var jwt = new JwtSecurityToken(Issuer, Audience, claims, expires: expiresAt,
            signingCredentials: new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));
        return new
        {
            Token = new JwtSecurityTokenHandler().WriteToken(jwt), ExpiresAt = expiresAt,
            Id = $"admissions:{userId}", UserId = userId, StudentId = studentId,
            Role = "student", Login = email, Email = email, FullName = fullName
        };
    }
}
