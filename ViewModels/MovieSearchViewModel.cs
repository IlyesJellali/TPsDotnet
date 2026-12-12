using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.ViewModels
{
    public class MovieSearchViewModel
    {
        public string? Keyword { get; set; }
        public Guid? GenreId { get; set; }
        public bool OnlyAvailable { get; set; }

        public List<Genre> Genres { get; set; } = new();
        public List<Movie> Results { get; set; } = new();
    }
}
