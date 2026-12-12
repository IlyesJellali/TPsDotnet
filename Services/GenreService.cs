using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Services
{
    public class GenreService : IGenreService
    {
        private readonly IGenericRepository<Genre> _genres;

        public GenreService(IGenericRepository<Genre> genres) => _genres = genres;

        public Task<List<Genre>> GetAllAsync() => _genres.Query().OrderBy(g => g.Name).ToListAsync();

        public Task<Genre?> GetByIdAsync(Guid id) => _genres.Query().FirstOrDefaultAsync(g => g.Id == id);

        public async Task CreateAsync(Genre genre)
        {
            await _genres.AddAsync(genre);
            await _genres.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(Guid id, string name)
        {
            var genre = await _genres.GetByIdAsync(id);
            if (genre is null) return false;

            genre.Name = name;
            await _genres.SaveChangesAsync();
            return true;
        }

        // 8. vrai seulement si le genre existe et ne contient aucun film
        public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        {
            var genre = _genres.Query().Where(g => g.Id == genreId);

            // All sur une liste vide renvoie true, d'où le Any avant
            return await genre.AnyAsync()
                && await genre.AllAsync(g => !g.Movies.Any());
        }

        public async Task<ServiceResult> DeleteAsync(Guid id)
        {
            if (!await CanDeleteGenreAsync(id))
                return ServiceResult.Fail("Impossible de supprimer ce genre : il contient encore des films.");

            var genre = await _genres.GetByIdAsync(id);
            if (genre is null) return ServiceResult.Fail("Ce genre n'existe pas.");

            _genres.Remove(genre);
            await _genres.SaveChangesAsync();
            return ServiceResult.Ok();
        }
    }
}
