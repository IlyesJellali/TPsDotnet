using AspCoreCinemaTP123.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AspCoreCinemaTP123.Services
{
    // moyenne et nombre d'avis d'un film
    public record ReviewSummary(double? Average, int Count);

    // accès aux avis dans MongoDB (singleton dans Program.cs)
    public class ReviewService
    {
        private readonly IMongoCollection<MovieReview> _reviews;

        public ReviewService(IOptions<MongoSettings> options)
        {
            var settings = options.Value;

            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            // 2 secondes max si MongoDB n'est pas lancé (30 s par défaut)
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);

            var client = new MongoClient(clientSettings);
            _reviews = client
                .GetDatabase(settings.DatabaseName)
                .GetCollection<MovieReview>(settings.ReviewsCollection);
        }

        // tous les avis d'un film, du plus récent au plus ancien
        public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
            _reviews.Find(r => r.MovieId == movieId)
                    .SortByDescending(r => r.CreatedAt)
                    .ToListAsync();

        // ajoute un avis
        public Task AddAsync(MovieReview review) => _reviews.InsertOneAsync(review);

        // moyenne des notes calculée par MongoDB ($match puis $group avec $avg)
        public async Task<ReviewSummary> GetSummaryAsync(int movieId)
        {
            var result = await _reviews.Aggregate()
                .Match(r => r.MovieId == movieId)
                .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating), Count = g.Count() })
                .FirstOrDefaultAsync();

            return result is null ? new ReviewSummary(null, 0) : new ReviewSummary(result.Average, result.Count);
        }
    }
}
