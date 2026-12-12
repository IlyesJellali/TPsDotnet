using AspCoreCinemaTP4.Models;

namespace AspCoreCinemaTP4.ViewModels
{
    public class StatsViewModel
    {
        public List<Movie> SortedMovies { get; set; } = new();
        public List<MovieListItemVm> MovieList { get; set; } = new();
        public List<GenreCountVm> CountByGenre { get; set; } = new();
        public List<MovieRentCountVm> MostRented { get; set; } = new();
        public List<Movie> NeverRented { get; set; } = new();
        public double AverageRentalsPerCustomer { get; set; }
    }
}
