using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.ViewModels
{
    public class MovieByGenreViewModel
    {
        public Guid? GenreId { get; set; }
        public List<Genre> Genres { get; set; } = new();
        public List<Movie> Movies { get; set; } = new();
    }
}
