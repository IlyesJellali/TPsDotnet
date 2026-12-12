using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.ViewModels
{
    // un film + ses avis et leur moyenne
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = new();
        public List<MovieReview> Reviews { get; set; } = new();

        public double? AverageRating { get; set; }
        public int ReviewCount { get; set; }

        // message si MongoDB ne répond pas ou si un avis est illisible
        public string? ReviewsError { get; set; }
    }
}
