using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Services;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreCinemaTP4.Controllers
{
    // toutes les actions demandent un utilisateur connecté
    [Authorize]
    public class RentalController : Controller
    {
        private readonly IRentalService _rentals;
        private readonly ICustomerService _customers;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalController(IRentalService rentals, ICustomerService customers, UserManager<ApplicationUser> userManager)
        {
            _rentals = rentals;
            _customers = customers;
            _userManager = userManager;
        }

        // POST: /Rental/Louer/5 (bouton Louer de la page Details d'un film)
        [HttpPost("Rental/Louer/{movieId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Louer(int movieId)
        {
            var userId = _userManager.GetUserId(User)!;
            var result = await _rentals.RentForUserAsync(userId, movieId);

            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction("Details", "Movie", new { id = movieId });
            }

            TempData["Success"] = "Location enregistrée.";
            return RedirectToAction(nameof(MesLocations));
        }

        // GET: /Rental/MesLocations : seulement les locations de l'utilisateur connecté
        public async Task<IActionResult> MesLocations()
        {
            var vm = new MyRentalsViewModel();
            var customerId = await _customers.FindCustomerIdAsync(_userManager.GetUserId(User)!);

            if (customerId is int id)
            {
                vm.LastRentals = await _rentals.GetLastRentalsAsync(id, 3);
                vm.History = await _rentals.GetRentalHistoryAsync(id);
            }
            return View(vm);
        }

        // GET: /Rental/Details/5 (Q11 : on vérifie que la location appartient bien à l'utilisateur)
        public async Task<IActionResult> Details(int id)
        {
            int? ownerId = null;
            if (!User.IsInRole(Roles.Admin))
            {
                ownerId = await _customers.FindCustomerIdAsync(_userManager.GetUserId(User)!);
                if (ownerId is null) return NotFound();
            }

            var vm = await _rentals.GetRentalDetailsAsync(id, ownerId);
            return vm is null ? NotFound() : View(vm);
        }

        // ----- admin : toutes les locations -----

        // GET: /Rental
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Index() => View(await _rentals.GetAllAsync());

        // GET: /Rental/Create (l'admin choisit le client)
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create()
        {
            await PopulateListsAsync();
            return View();
        }

        // POST: /Rental/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Create(int movieId, int customerId)
        {
            var result = await _rentals.RentAsync(movieId, customerId);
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
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Return(int id)
        {
            var result = await _rentals.ReturnAsync(id);
            if (result.Success) TempData["Success"] = "Film retourné.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateListsAsync(int? movieId = null, int? customerId = null)
        {
            var movies = await _rentals.GetAvailableMoviesAsync();
            var customers = await _rentals.GetCustomersAsync();

            ViewBag.Movies = new SelectList(movies, nameof(Movie.Id), nameof(Movie.Name), movieId);
            ViewBag.Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name), customerId);
        }
    }
}
