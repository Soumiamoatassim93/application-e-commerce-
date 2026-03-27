// Models/Chat/ChatMessage.cs
public class ChatMessage
{
    public string Role { get; set; } = "user"; // "user", "assistant", "system"
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

// Models/Chat/ChatRequest.cs
public class ChatRequest
{
    public List<ChatMessage> Messages { get; set; } = new();
    public string SessionId { get; set; } = Guid.NewGuid().ToString();
}

// Models/Chat/ChatResponse.cs
public class ChatResponse
{
    public string Reply { get; set; } = "";
    public List<ChatMessage> Conversation { get; set; } = new();
    public bool Success { get; set; }
    public string Error { get; set; } = "";
}