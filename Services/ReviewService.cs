using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreCinemaTP4.Services
{
    public class ReviewService : IReviewService
    {
        private readonly IReviewRepository _reviews;
        private readonly IMovieRepository _movies;

        public ReviewService(IReviewRepository reviews, IMovieRepository movies)
        {
            _reviews = reviews;
            _movies = movies;
        }

        public async Task<ServiceResult> AddAsync(int movieId, string? author, int rating, string? comment, string? tags)
        {
            // pas de clé étrangère avec SQL Server, donc on vérifie que le film existe
            if (!await _movies.Query().AnyAsync(m => m.Id == movieId))
                return ServiceResult.Fail("Ce film n'existe pas.");

            author = author?.Trim();
            if (string.IsNullOrEmpty(author) || rating is < 1 or > 5)
                return ServiceResult.Fail("Un avis nécessite un auteur et une note entre 1 et 5.");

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
                return ServiceResult.Ok();
            }
            catch (Exception ex) when (ex is MongoException or TimeoutException)
            {
                return ServiceResult.Fail("Impossible d'enregistrer l'avis : MongoDB est injoignable.");
            }
        }
    }
}
