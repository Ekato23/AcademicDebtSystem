using System.Text.Json.Serialization;

namespace AcademicDebtAPI.GigaChat.Models;

public class ResponseToken
{
    public string access_token { get; set; } = "";
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long expires_at { get; set; }
}
