using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.Repositories
{
    public interface IMovieRepository : IGenericRepository<Movie>
    {
        Task<List<Movie>> GetByGenreAsync(Guid genreId);
        Task<List<Movie>> GetAvailableAsync();
        Task<Movie?> GetWithGenreAsync(int id);

        // utilisé pour remettre un film disponible (compensation de la location)
        Task<bool> SetAvailabilityAsync(int movieId, bool isAvailable);
    }
}
