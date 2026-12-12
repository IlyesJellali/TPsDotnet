using AspCoreCinemaTP123.Models;

namespace AspCoreCinemaTP123.ViewModels
{
    // un film + ses avis et leur moyenne + les clients pour la location
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = new();
        public List<MovieReview> Reviews { get; set; } = new();

        public double? AverageRating { get; set; }
        public int ReviewCount { get; set; }

        // message si MongoDB ne répond pas ou si un avis est illisible
        public string? ReviewsError { get; set; }

        // clients proposés pour le bouton Louer
        public List<Customer> Customers { get; set; } = new();
    }
}
