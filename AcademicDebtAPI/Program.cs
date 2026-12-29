using AcademicDebtAPI.Controllers;
using AcademicDebtAPI.Classes;
using AcademicDebtAPI.GigaChat;
using AcademicDebtAPI.Data;
using AcademicDebtAPI.Services;
using AcademicDebtAPI.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AcademicDebtSystem API", Version = "v1",
        Description = "Учёт академических задолженностей и пересдач. Для защищённых методов используйте Authorize."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "AcademicDebtAPI.xml"));
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Вставьте JWT пользователя без префикса Bearer."
    });
    options.OperationFilter<AuthorizeOperationFilter>();
});
builder.Services.AddSingleton<ApplicationTokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<ApplicationTokenService>((options, tokens) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = tokens.Issuer,
            ValidateAudience = true, ValidAudience = tokens.Audience,
            ValidateLifetime = true, ValidateIssuerSigningKey = true,
            IssuerSigningKey = tokens.SigningKey,
            NameClaimType = "name", RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddScoped<ExternalApiExceptionFilter>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<OfflineFallback>();
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(
    builder.Configuration.GetConnectionString("DefaultConnection"),
    new MySqlServerVersion(new Version(8, 0, 0))));
builder.Services.Configure<AdmissionAPI>(builder.Configuration.GetSection("AdmissionAPI"));
builder.Services.Configure<ScheduleAPI>(builder.Configuration.GetSection("ScheduleAPI"));
builder.Services.AddHttpClient("AdmissionsApi", client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddSingleton(provider => new AdmissionsService(
    provider.GetRequiredService<IHttpClientFactory>().CreateClient("AdmissionsApi"), builder.Configuration));
var useOfflineFallback = builder.Environment.IsDevelopment() && builder.Configuration.GetValue("OfflineFallback:Enabled", false);
builder.Services.AddHttpClient("TeachersApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExternalApis:TeachersUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(useOfflineFallback ? 3 : 5);
    client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
});
builder.Services.AddScoped<TeachersService>();
builder.Services.AddHttpClient("ScheduleApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ScheduleAPI:Url"]!);
    client.Timeout = TimeSpan.FromSeconds(useOfflineFallback ? 3 : 15);
    client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
});
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<LocalCatalogService>();
builder.Services.AddHttpClient("AdmissionsLogin", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
});
builder.Services.AddHttpClient("HiringLogin", client =>
{
    client.Timeout = TimeSpan.FromSeconds(useOfflineFallback ? 3 : 15);
    client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
});
builder.Services.AddScoped<HiringAuthenticationService>();
builder.Services.Configure<GigaChatOptions>(builder.Configuration.GetSection("GigaChat"));
builder.Services.AddHttpClient("GigaChatOAuth", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("GigaChat", client => client.Timeout = TimeSpan.FromSeconds(90));
builder.Services.AddSingleton<GigaChatService>();
var app = builder.Build();
if (app.Configuration.GetValue("Database:InitializeOnStartup", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var created = await DatabaseInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        app.Logger.LogInformation(created ? "База данных и таблицы созданы." : "Используется существующая база данных.");
    }
    catch (Exception ex) when (DatabaseInitializer.IsDatabaseError(ex))
    {
        app.Logger.LogError(ex, "Не удалось создать или открыть базу. Запустите MySQL и проверьте ConnectionStrings:DefaultConnection.");
    }
}
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("v1/swagger.json", "AcademicDebtSystem API v1"));
}
else
{
    app.UseExceptionHandler();
    app.UseHsts();
}
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.Run();

public partial class Program { }
