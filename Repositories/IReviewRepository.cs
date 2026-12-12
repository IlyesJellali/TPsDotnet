using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.Repositories
{
    public record ReviewSummary(double? Average, int Count);

    // pas d'héritage de IGenericRepository<T> : MongoDB n'a ni DbContext ni DbSet (voir Q3)
    public interface IReviewRepository
    {
        Task<List<MovieReview>> GetByMovieAsync(int movieId);
        Task AddAsync(MovieReview review);
        Task<ReviewSummary> GetSummaryAsync(int movieId);
    }
}
