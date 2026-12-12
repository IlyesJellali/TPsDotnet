using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using AspCoreCinemaTP123.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreCinemaTP123.Controllers
{
    // avis des clients, enregistrés dans MongoDB
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ReviewService _reviews;

        public ReviewController(ApplicationDbContext db, ReviewService reviews)
        {
            _db = db;
            _reviews = reviews;
        }

        // POST: /Review/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int movieId, string? author, int rating, string? comment, string? tags)
        {
            // pas de clé étrangère avec SQL Server, donc on vérifie que le film existe
            if (!await _db.Movies.AnyAsync(m => m.Id == movieId)) return NotFound();

            author = author?.Trim();
            if (string.IsNullOrEmpty(author) || rating is < 1 or > 5)
            {
                TempData["Error"] = "Un avis nécessite un auteur et une note entre 1 et 5.";
                return RedirectToAction("Details", "Movie", new { id = movieId });
            }

            var review = new MovieReview
            {
                MovieId = movieId,
                Author = author,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                Tags = (tags ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };

            try
            {
                await _reviews.AddAsync(review);
                TempData["Success"] = "Avis ajouté.";
            }
            catch (Exception ex) when (ex is MongoException or TimeoutException)
            {
                TempData["Error"] = "Impossible d'enregistrer l'avis : MongoDB est injoignable.";
            }

            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
    }
}
