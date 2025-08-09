using Microsoft.AspNetCore.Mvc;
using MintIQ.Parsers;

namespace MintIQ.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult RunParsers()
        {
            try
            {
                var scheduler = new ParserScheduler();
                scheduler.RunAllParsers();
                TempData["Message"] = "Парсери успішно запущено!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Помилка запуску парсерів: {ex.Message}";
            }

            return RedirectToAction("Index");
        }
    }
}
