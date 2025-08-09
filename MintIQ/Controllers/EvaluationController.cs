using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using CsvHelper;
using System.Globalization;
using MintIQ.Models;
using MintIQ.Services;
using MintIQ.DTOs;

namespace MintIQ.Controllers
{
    public class EvaluationController : Controller
    {
        private readonly ImageEvaluationService _evaluationService;

        public EvaluationController(ImageEvaluationService evaluationService)
        {
            _evaluationService = evaluationService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var entries = LoadPastSalesEntries();
            var grouped = entries
                .GroupBy(e => e.Country)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => x.CoinName)
                        .ToDictionary(
                            c => c.Key,
                            c => c.Select(y => y.Year).Distinct().OrderByDescending(y => y).ToList()
                        )
                );

            ViewBag.Data = grouped;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UploadAndEvaluate(string country, string coinName, int year, IFormFile obverseImage, IFormFile reverseImage)
        {
            if (string.IsNullOrWhiteSpace(country) || string.IsNullOrWhiteSpace(coinName) || year == 0)
            {
                TempData["Error"] = "Потрібно вибрати країну, монету та рік.";
                return RedirectToAction("Index");
            }

            if (obverseImage == null || reverseImage == null)
            {
                TempData["Error"] = "Завантажте обидва зображення: аверс і реверс.";
                return RedirectToAction("Index");
            }

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploads);

            // Фіксовані назви для подальшого використання
            string obvPath = Path.Combine(uploads, "example_obverse.jpg");
            string revPath = Path.Combine(uploads, "example_reverse.jpg");

            using (var stream = new FileStream(obvPath, FileMode.Create))
                await obverseImage.CopyToAsync(stream);

            using (var stream = new FileStream(revPath, FileMode.Create))
                await reverseImage.CopyToAsync(stream);

            int coinId = GenerateCoinId(country, coinName, year); // Тимчасовий ID
            int userId = 1;

            var result = await _evaluationService.EvaluateAsync(userId, coinId, obvPath, revPath);
            ViewBag.Evaluation = result;

            var entries = LoadPastSalesEntries();
            var grouped = entries
                .GroupBy(e => e.Country)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => x.CoinName)
                        .ToDictionary(
                            c => c.Key,
                            c => c.Select(y => y.Year).Distinct().OrderByDescending(y => y).ToList()
                        )
                );

            ViewBag.Data = grouped;
            return View("Index");
        }

        private List<PastSalesEntry> LoadPastSalesEntries()
        {
            var file = Path.Combine(Directory.GetCurrentDirectory(), "Parsed", "past_sales.csv");
            using var reader = new StreamReader(file);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
            return csv.GetRecords<PastSalesEntry>().ToList();
        }

        private int GenerateCoinId(string country, string name, int year)
        {
            return HashCode.Combine(country.ToLower(), name.ToLower(), year);
        }
    }
}
