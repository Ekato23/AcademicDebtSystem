using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AcademicDebtAPI.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace AcademicDebtAPI.Tests;

public sealed class SwaggerAndDirectoryTests
{
    [Fact]
    public void AllControllerDependenciesResolveWithoutConnectingToTheDatabase()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();
        using var scope = app.Services.CreateScope();
        var controllers = typeof(Program).Assembly.GetTypes().Where(type =>
            !type.IsAbstract && typeof(Microsoft.AspNetCore.Mvc.ControllerBase).IsAssignableFrom(type));
        foreach (var controller in controllers)
            Assert.NotNull(ActivatorUtilities.CreateInstance(scope.ServiceProvider, controller));
    }

    [Fact]
    public async Task SwaggerLoadsWithoutDatabaseAndDocumentsBearerOnlyForProtectedOperations()
    {
        await using var app = new ApiFactory();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
        using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        var root = document.RootElement;
        Assert.Equal("http", root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("type").GetString());
        var paths = root.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/students").GetProperty("get").GetProperty("security").GetArrayLength() > 0);
        Assert.False(paths.GetProperty("/api/auth/login").GetProperty("post").TryGetProperty("security", out _));
        Assert.True(paths.TryGetProperty("/api/students/{id}/group", out _));
    }

    [Fact]
    public async Task ProtectedMethodsChallengeAnonymousAndRejectInvalidOrWrongRoleTokens()
    {
        await using var app = new ApiFactory();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/students")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", "invalid");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/students")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", ApiFactory.UserToken("student"));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/students")).StatusCode);
    }

    [Fact]
    public async Task StudentsUseCachedServiceTokenAndMapTheSourceContract()
    {
        await using var app = new ApiFactory();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", ApiFactory.UserToken("teacher"));
        using var students = JsonDocument.Parse(await client.GetStringAsync("/api/students"));
        Assert.Equal(1, students.RootElement.GetArrayLength());
        var student = students.RootElement[0];
        Assert.Equal("Иванов", student.GetProperty("lastName").GetString());
        Assert.Equal("student", student.GetProperty("status").GetString());
        Assert.Equal(7, student.GetProperty("groupId").GetInt64());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/students/11")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/students/999")).StatusCode);
        using var groups = JsonDocument.Parse(await client.GetStringAsync("/api/groups"));
        Assert.Equal("ИС-21", groups.RootElement[0].GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/students/11/group")).StatusCode);
        Assert.Equal(1, app.TokenRequests);
    }

    [Fact]
    public async Task TeachersComeFromActiveEmployeesAndUseEmployeeIds()
    {
        await using var app = new ApiFactory();
        using var client = app.CreateClient();
        using var teachers = JsonDocument.Parse(await client.GetStringAsync("/api/teachers"));
        Assert.Equal(1, teachers.RootElement.GetArrayLength());
        Assert.Equal(42, teachers.RootElement[0].GetProperty("id").GetInt64());
        Assert.Equal("Петров", teachers.RootElement[0].GetProperty("lastName").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/teachers/999")).StatusCode);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.ServiceUnavailable)]
    [InlineData(true, HttpStatusCode.BadGateway)]
    public async Task UpstreamErrorsHaveExplicitGatewayResponses(bool invalidJson, HttpStatusCode expected)
    {
        await using var app = new ApiFactory { FailTeachers = !invalidJson, InvalidTeachersJson = invalidJson };
        using var client = app.CreateClient();
        Assert.Equal(expected, (await client.GetAsync("/api/teachers")).StatusCode);
    }
}

internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string Key = "test-only-signing-key-at-least-sixty-four-characters-for-hs256-123456789";
    public int TokenRequests;
    public bool FailTeachers { get; init; }
    public bool InvalidTeachersJson { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AdmissionAPI:Url"] = "https://admissions.test/",
            ["AdmissionAPI:Email"] = "test@example.test", ["AdmissionAPI:Password"] = "test-only",
            ["ExternalApis:TeachersUrl"] = "https://teachers.test/",
            ["Jwt:Issuer"] = "test", ["Jwt:Audience"] = "test", ["Jwt:SigningKey"] = Key
        }));
        builder.ConfigureServices(services =>
        {
            foreach (var name in new[] { "AdmissionsAuth", nameof(AdmissionsService), nameof(TeachersService) })
                services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => new FakeApi(this));
        });
    }

    public static string UserToken(string role) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        issuer: "test", audience: "test", claims: [new Claim("role", role)], expires: DateTime.UtcNow.AddMinutes(10),
        signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256)));

    private sealed class FakeApi(ApiFactory app) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            string json;
            var path = request.RequestUri!.PathAndQuery;
            if (request.RequestUri.Host == "admissions.test")
            {
                Assert.True(request.Headers.Contains("X-Tunnel-Skip-AntiPhishing-Page"));
                if (path == "/api/Auth/token")
                {
                    Interlocked.Increment(ref app.TokenRequests);
                    json = JsonSerializer.Serialize(new { token = "service-token", expiresAt = DateTime.UtcNow.AddHours(1) });
                }
                else
                {
                    Assert.Equal("Bearer service-token", request.Headers.Authorization?.ToString());
                    json = path switch
                    {
                        "/api/Students" => """[{"id":11,"userId":111,"fullName":"Иванов Иван Иванович","isStudent":true,"groupId":7,"groupName":"ИС-21"},{"id":12,"isStudent":false}]""",
                        "/api/Students/11/group" => """{"studentId":11,"groupId":7,"groupName":"ИС-21","subjectCode":"09.02.07","subjectName":"ИСиП","admissionYear":2024,"course":2}""",
                        _ => throw new InvalidOperationException("Unexpected Admissions request: " + path)
                    };
                }
            }
            else
            {
                Assert.Equal("teachers.test", request.RequestUri.Host);
                if (app.FailTeachers) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                if (app.InvalidTeachersJson) json = "not-json";
                else if (path == "/api/Employees?employmentStatus=active")
                    json = """[{"employeeId":42,"userId":142,"positionName":"Преподаватель","user":{"lastName":"Петров","firstName":"Пётр","middleName":"Петрович"}},{"employeeId":43,"positionName":"Бухгалтер"}]""";
                else if (path == "/api/Employees/999")
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
                else throw new InvalidOperationException("Unexpected Employees request: " + path);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
