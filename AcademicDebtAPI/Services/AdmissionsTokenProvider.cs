using System.Net.Http.Json;

namespace AcademicDebtAPI.Services;

// Shared across requests, as in Up_Kazakov_Tsoi; credentials come from local configuration.
public sealed class AdmissionsTokenProvider(IHttpClientFactory clients, IConfiguration configuration)
{
    private readonly SemaphoreSlim tokenLock = new(1, 1);
    private string? token;
    private DateTime expiresAt;

    public async Task<string> GetAsync(CancellationToken cancellationToken)
    {
        await tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrEmpty(token) && DateTime.UtcNow < expiresAt.AddMinutes(-5))
                return token;

            var email = configuration["AdmissionAPI:Email"];
            var password = configuration["AdmissionAPI:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new HttpRequestException("Не настроена учётная запись Admissions API.");

            using var client = clients.CreateClient("AdmissionsAuth");
            using var response = await client.PostAsJsonAsync("api/Auth/token", new { email, password }, cancellationToken);
            response.EnsureSuccessStatusCode();
            var data = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
                ?? throw new System.Text.Json.JsonException("Пустой ответ авторизации Admissions API.");
            if (string.IsNullOrWhiteSpace(data.Token) || data.ExpiresAt.ToUniversalTime() <= DateTime.UtcNow)
                throw new System.Text.Json.JsonException("Некорректный токен Admissions API.");
            token = data.Token;
            expiresAt = data.ExpiresAt.ToUniversalTime();
            return token;
        }
        finally { tokenLock.Release(); }
    }

    private sealed record TokenResponse(string Token, DateTime ExpiresAt);
}
