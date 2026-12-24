namespace AcademicDebtAPI.GigaChat.Models;

// The request/message structure follows APIGigaChatImage_pr11/Models/Response/Request.cs.
public class Request
{
    public string model { get; set; } = "GigaChat-2-Max";
    public List<Message> messages { get; set; } = [];
    public bool stream { get; set; }
    public int repetition_penalty { get; set; } = 1;
    public string function_call { get; set; } = "none";
    public int max_tokens { get; set; } = 1200;

    public class Message
    {
        public string role { get; set; } = "";
        public string content { get; set; } = "";
    }
}
