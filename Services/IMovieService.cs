using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.ViewModels;

namespace AspCoreCinemaTP4.Services
{
    public interface IMovieService
    {
        // CRUD (repris du TP2/TP3)
        Task<MovieIndexViewModel> GetIndexPageAsync(string? sortOrder, int page, int pageSize);
        Task<MovieDetailsViewModel?> GetDetailsAsync(int id);
        Task<Movie?> GetByIdAsync(int id);
        Task<Movie?> GetWithGenreAsync(int id);
        Task<bool> GenreExistsAsync(Guid genreId);
        Task CreateAsync(Movie movie);
        Task<bool> UpdateAsync(int id, string name, Guid genreId);
        Task<ServiceResult> DeleteAsync(int id);

        // partie I.4
        Task<List<Movie>> GetMoviesOfGenreAsync(Guid genreId);
        Task<List<Movie>> GetAllSortedAsync();
        Task<List<Movie>> GetByGenreIdAsync(Guid genreId);
        Task<AvailableMoviesViewModel> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize);
        Task<AvailableMoviesViewModel> GetAvailableByGenreToListTropTotAsync(Guid genreId, string? sortOrder, int page, int pageSize);

        // partie I.5
        Task<List<MovieListItemVm>> GetMovieListAsync();
        Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
        Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    }
}
