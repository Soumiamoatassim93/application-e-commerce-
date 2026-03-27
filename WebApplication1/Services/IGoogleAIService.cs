namespace WebApplication1.Services
// Services/IGoogleAIService.cs
{
    public interface IGoogleAIService
    {
        Task<string> GenerateResponseAsync(string userMessage, string productContext);
    }
}