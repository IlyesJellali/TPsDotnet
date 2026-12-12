using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Services;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreCinemaTP4.Controllers
{
    // page pour tester les requêtes LINQ 2, 5, 6, 10, 11 et 12
    [Authorize(Roles = Roles.Admin)]
    public class StatsController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IRentalService _rentals;

        public StatsController(IMovieService movies, IRentalService rentals)
        {
            _movies = movies;
            _rentals = rentals;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new StatsViewModel
            {
                SortedMovies = await _movies.GetAllSortedAsync(),
                MovieList = await _movies.GetMovieListAsync(),
                CountByGenre = await _movies.GetMovieCountByGenreAsync(),
                MostRented = await _rentals.GetMostRentedMoviesAsync(5),
                NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
                AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
            };
            return View(vm);
        }
    }
}
