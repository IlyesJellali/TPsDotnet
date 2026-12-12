using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.ViewModels
{
    // films disponibles d'un genre, avec tri et pagination (requête 4)
    public class AvailableMoviesViewModel : MovieIndexViewModel
    {
        public Guid? GenreId { get; set; }
        public List<Genre> Genres { get; set; } = new();

        // SQL généré par ToQueryString (affiché en développement)
        public string? Sql { get; set; }
        public string? SqlToListTropTot { get; set; }
    }
}
