using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Services;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreCinemaTP4.Controllers
{
    // le contrôleur ne fait plus de LINQ : il appelle les services (Controller -> Service -> Repository -> DbContext)
    [Authorize(Roles = Roles.Admin)]
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IGenreService _genres;
        private readonly IRentalService _rentals;
        private readonly ICustomerService _customers;
        private readonly IHostEnvironment _env;

        public MovieController(IMovieService movies, IGenreService genres, IRentalService rentals,
            ICustomerService customers, IHostEnvironment env)
        {
            _movies = movies;
            _genres = genres;
            _rentals = rentals;
            _customers = customers;
            _env = env;
        }

        // Index, Edit et ByRelease : routage par attributs (question 4 du TP1)
        // les autres actions passent par la route default de Program.cs

        // GET: /Movie ou /Movie/Index
        [AllowAnonymous]
        [HttpGet("Movie")]
        [HttpGet("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
            => View(await _movies.GetIndexPageAsync(sortOrder, page, pageSize));

        // GET: /Movie/Details/1
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var vm = await _movies.GetDetailsAsync(id);
            return vm is null ? NotFound() : View(vm);
        }

        // GET: /Movie/Search?keyword=man&genreId=...&onlyAvailable=true  (requête 7)
        [AllowAnonymous]
        public async Task<IActionResult> Search(string? keyword, Guid? genreId, bool onlyAvailable = false)
        {
            return View(new MovieSearchViewModel
            {
                Keyword = keyword,
                GenreId = genreId,
                OnlyAvailable = onlyAvailable,
                Genres = await _genres.GetAllAsync(),
                Results = await _movies.SearchAsync(keyword, genreId, onlyAvailable)
            });
        }

        // GET: /Movie/ByGenre?genreId=...  (requête 1 : genre choisi dans la liste)
        [AllowAnonymous]
        public async Task<IActionResult> ByGenre(Guid? genreId)
        {
            var vm = new MovieByGenreViewModel { GenreId = genreId, Genres = await _genres.GetAllAsync() };
            if (genreId.HasValue)
                vm.Movies = await _movies.GetMoviesOfGenreAsync(genreId.Value);
            return View(vm);
        }

        // GET: /Movie/Available?genreId=...&sortOrder=name&page=1  (requête 4)
        // ?version=tropTot pour voir la version avec ToList() trop tôt
        [AllowAnonymous]
        public async Task<IActionResult> Available(Guid? genreId, string? sortOrder, string? version, int page = 1, int pageSize = 5)
        {
            var genres = await _genres.GetAllAsync();
            var selected = genreId ?? genres.FirstOrDefault()?.Id;

            var vm = selected is not Guid id
                ? new AvailableMoviesViewModel()
                : version == "tropTot"
                    ? await _movies.GetAvailableByGenreToListTropTotAsync(id, sortOrder, page, pageSize)
                    : await _movies.GetAvailableByGenreAsync(id, sortOrder, page, pageSize);

            vm.Genres = genres;
            if (!_env.IsDevelopment())
            {
                vm.Sql = null;
                vm.SqlToListTropTot = null;
            }
            return View(vm);
        }

        // GET: /Movie/Create
        public async Task<IActionResult> Create()
        {
            await PopulateGenresAsync();
            return View(new Movie());
        }

        // POST: /Movie/Create
        // [Bind] pour accepter seulement Name et GenreId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            await ValidateGenreAsync(movie.GenreId);

            if (!ModelState.IsValid)
            {
                await PopulateGenresAsync(movie.GenreId);
                return View(movie);
            }

            await _movies.CreateAsync(movie);
            TempData["Success"] = $"Le film « {movie.Name} » a été créé.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Movie/Edit/1
        // au TP1 cette action retournait juste Content("Test Id" + id)
        [HttpGet("Movie/Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null) return NotFound();

            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        // POST: /Movie/Edit/1
        [HttpPost("Movie/Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            // [FromRoute] pour prendre l'id de l'URL et pas celui du formulaire
            if (id != movie.Id) return NotFound();

            await ValidateGenreAsync(movie.GenreId);

            if (!ModelState.IsValid)
            {
                await PopulateGenresAsync(movie.GenreId);
                return View(movie);
            }

            if (!await _movies.UpdateAsync(id, movie.Name, movie.GenreId)) return NotFound();

            TempData["Success"] = $"Le film « {movie.Name} » a été modifié.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Movie/Delete/1 (confirmation)
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _movies.GetWithGenreAsync(id);
            return movie is null ? NotFound() : View(movie);
        }

        // POST: /Movie/Delete/1
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _movies.DeleteAsync(id);
            if (result.Success) TempData["Success"] = "Le film a été supprimé.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        // ----- Partie TP1 -----

        // GET: /Movie/released/2020/03 (le mois est optionnel)
        // year sur 4 chiffres et month entre 1 et 12
        [AllowAnonymous]
        [HttpGet("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return month.HasValue
                ? Content($"Films sortis en {month.Value:D2}/{year}")
                : Content($"Films sortis en {year} (tous les mois)");
        }

        // GET: /Movie/Reservations/1
        public async Task<IActionResult> Reservations(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null) return NotFound();

            var customers = await _rentals.GetCustomersOfMovieAsync(id);
            return View(new MovieCustomerViewModel { Movie = movie, Customers = customers });
        }

        // GET: /Movie/CustomerDetails/2
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var customer = await _customers.GetByIdAsync(id);
            if (customer is null) return Content("Client introuvable");

            return Content(customer.Name);
        }

        // liste des genres pour Create et Edit
        private async Task PopulateGenresAsync(Guid? selectedGenreId = null)
        {
            var genres = await _genres.GetAllAsync();
            ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);
        }

        // Guid.Empty veut dire qu'aucun genre n'est choisi, sinon on vérifie qu'il existe
        private async Task ValidateGenreAsync(Guid genreId)
        {
            if (genreId == Guid.Empty)
                ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            else if (!await _movies.GenreExistsAsync(genreId))
                ModelState.AddModelError(nameof(Movie.GenreId), "Ce genre n'existe pas.");
        }
    }
}
