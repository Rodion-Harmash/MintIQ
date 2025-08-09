using Microsoft.AspNetCore.Mvc;
using MintIQ.Services;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using MintIQ.DTOs;

namespace MintIQ.Controllers
{
    public class HomeController : Controller
    {
        private readonly RecommendationService _recommendationService;

        public HomeController(RecommendationService recommendationService)
        {
            _recommendationService = recommendationService;
        }

        public async Task<IActionResult> Index()
        {
            // Для гостей — userId = 0
            int userId = 0;

            if (User.Identity.IsAuthenticated)
                userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            await _recommendationService.GenerateRecommendationsForUserAsync(userId);

            var popular = await _recommendationService.GetRecommendationsForUserAsync(userId, 5);
            var discounted = _recommendationService.GetTopDiscounted(5);

            var model = (Popular: popular, Discounted: discounted);
            return View(model);
        }
    }
}
