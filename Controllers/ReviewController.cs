using AspCoreCinemaTP4.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreCinemaTP4.Controllers
{
    // avis des clients, enregistrés dans MongoDB
    public class ReviewController : Controller
    {
        private readonly IReviewService _reviews;

        public ReviewController(IReviewService reviews) => _reviews = reviews;

        // POST: /Review/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int movieId, string? author, int rating, string? comment, string? tags)
        {
            var result = await _reviews.AddAsync(movieId, author, rating, comment, tags);

            if (result.Success) TempData["Success"] = "Avis ajouté.";
            else TempData["Error"] = result.Error;

            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
    }
}
