using Microsoft.AspNetCore.Mvc;

namespace TonProjet.Controllers
{
    public class TestChatController : Controller
    {
        // GET: /TestChat/Index
        public IActionResult Index()
        {
            return View(); // Retourne Views/TestChat/Index.cshtml
        }

        // Si tu veux appeler la vue chat directement
        public IActionResult Chat()
        {
            return View(); // Retourne Views/TestChat/chat.cshtml
        }
    }
}
