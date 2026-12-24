namespace AcademicDebtAPI.GigaChat;

public class GigaChatOptions
{
    public string AuthorizationKey { get; set; } = "";
    public string Scope { get; set; } = "GIGACHAT_API_PERS";
    public string Model { get; set; } = "GigaChat-2-Max";
}

public sealed class AiProviderException(string message) : Exception(message);
