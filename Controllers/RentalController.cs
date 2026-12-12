using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using AspCoreCinemaTP123.Services;
using AspCoreCinemaTP123.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Controllers
{
    // utilise les deux bases, la location elle-même est faite dans RentalService
    public class RentalController : Controller
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rentals;
        private readonly RentalService _service;

        public RentalController(ApplicationDbContext catalog, RentalDbContext rentals, RentalService service)
        {
            _catalog = catalog;
            _rentals = rentals;
            _service = service;
        }

        // GET: /Rental
        public async Task<IActionResult> Index()
        {
            var rentals = await _rentals.Rentals.AsNoTracking()
                .Include(r => r.Customer) // même base donc Include possible
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            // les films sont dans l'autre base, donc on les récupère avec une 2e requête
            var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
            var movieNames = await _catalog.Movies.AsNoTracking()
                .Where(m => movieIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);

            var rows = rentals.Select(r => new RentalRowViewModel
            {
                Id = r.Id,
                MovieId = r.MovieId,
                MovieName = movieNames.GetValueOrDefault(r.MovieId, $"(film n°{r.MovieId} supprimé)"),
                CustomerName = r.Customer?.Name ?? "?",
                RentedAt = r.RentedAt
            }).ToList();

            return View(rows);
        }

        // GET: /Rental/Create
        public async Task<IActionResult> Create()
        {
            await PopulateListsAsync();
            return View();
        }

        // POST: /Rental/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int movieId, int customerId)
        {
            var result = await _service.RentAsync(movieId, customerId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                await PopulateListsAsync(movieId, customerId);
                return View();
            }

            TempData["Success"] = "Location enregistrée.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Rental/Return/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var result = await _service.ReturnAsync(id);
            if (result.Success) TempData["Success"] = "Film retourné.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateListsAsync(int? movieId = null, int? customerId = null)
        {
            var movies = await _catalog.Movies.AsNoTracking()
                .Where(m => m.IsAvailable).OrderBy(m => m.Name).ToListAsync();
            var customers = await _service.GetCustomersAsync();

            ViewBag.Movies = new SelectList(movies, nameof(Movie.Id), nameof(Movie.Name), movieId);
            ViewBag.Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name), customerId);
        }
    }
}
