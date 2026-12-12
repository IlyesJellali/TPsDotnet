using AspCoreCinemaTP4.Data;
using AspCoreCinemaTP4.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Repositories
{
    public class MovieRepository : GenericRepository<CatalogDbContext, Movie>, IMovieRepository
    {
        public MovieRepository(CatalogDbContext context) : base(context) { }

        public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
            _set.AsNoTracking()
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId)
                .OrderBy(m => m.Name)
                .ToListAsync();

        // eager loading du genre avec Include
        public Task<List<Movie>> GetAvailableAsync() =>
            _set.AsNoTracking()
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable)
                .OrderBy(m => m.Name)
                .ToListAsync();

        public Task<Movie?> GetWithGenreAsync(int id) =>
            _set.AsNoTracking()
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);

        // ExecuteUpdate ne vérifie pas RowVersion : la compensation doit toujours passer
        public async Task<bool> SetAvailabilityAsync(int movieId, bool isAvailable)
        {
            var count = await _set.Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, isAvailable));
            return count > 0;
        }
    }
}
