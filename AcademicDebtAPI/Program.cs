using System.Text;
using AcademicDebtAPI.Controllers;
using AcademicDebtAPI.Data;
using AcademicDebtAPI.Services;
using AcademicDebtAPI.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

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
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        var jwt = builder.Configuration.GetSection("Jwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt["Issuer"],
            ValidateAudience = true, ValidAudience = jwt["Audience"],
            ValidateLifetime = true, ValidateIssuerSigningKey = true,
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwt["SigningKey"]) ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!)),
            NameClaimType = "email", RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddScoped<ExternalApiExceptionFilter>();
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(
    builder.Configuration.GetConnectionString("DefaultConnection"),
    new MySqlServerVersion(new Version(8, 0, 0))));
builder.Services.Configure<AdmissionAPI>(builder.Configuration.GetSection("AdmissionAPI"));
builder.Services.Configure<ScheduleAPI>(builder.Configuration.GetSection("ScheduleAPI"));
builder.Services.AddSingleton<AdmissionsTokenProvider>();
builder.Services.AddTransient<AdmissionsAuthorizationHandler>();
builder.Services.AddHttpClient("AdmissionsAuth", client => ConfigureAdmissions(client, builder.Configuration));
builder.Services.AddHttpClient<AdmissionsService>(client => ConfigureAdmissions(client, builder.Configuration))
    .AddHttpMessageHandler<AdmissionsAuthorizationHandler>();
builder.Services.AddHttpClient<TeachersService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExternalApis:TeachersUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});
var app = builder.Build();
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

static void ConfigureAdmissions(HttpClient client, IConfiguration configuration)
{
    client.BaseAddress = new Uri(configuration["AdmissionAPI:Url"]!);
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
}

public partial class Program { }
