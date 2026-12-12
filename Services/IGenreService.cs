using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.Services
{
    public interface IGenreService
    {
        Task<List<Genre>> GetAllAsync();
        Task<Genre?> GetByIdAsync(Guid id);
        Task CreateAsync(Genre genre);
        Task<bool> UpdateAsync(Guid id, string name);
        Task<bool> CanDeleteGenreAsync(Guid genreId);
        Task<ServiceResult> DeleteAsync(Guid id);
    }
}
