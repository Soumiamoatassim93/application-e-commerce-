// Services/IChatbotService.cs
using WebApplication1.Models.Chat;

namespace WebApplication1.Services
{
    public interface IChatbotService
    {
        Task<ChatResponse> ProcessMessageAsync(ChatRequest request);
        Task<string> GetProductContextAsync();
    }
}