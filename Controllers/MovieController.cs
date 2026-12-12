using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using AspCoreCinemaTP123.Services;
using AspCoreCinemaTP123.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreCinemaTP123.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ReviewService _reviews;
        private readonly RentalService _rentalService;

        public MovieController(ApplicationDbContext db, ReviewService reviews, RentalService rentalService)
        {
            _db = db;
            _reviews = reviews;
            _rentalService = rentalService;
        }

        // Index, Edit et ByRelease : routage par attributs (question 4 du TP1)
        // les autres actions passent par la route default de Program.cs

        // GET: /Movie ou /Movie/Index
        [HttpGet("Movie")]
        [HttpGet("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            pageSize = Math.Clamp(pageSize, 1, 50);

            // Include pour afficher le nom du genre et pas son Guid
            IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(m => m.Genre);

            // tri selon la colonne choisie, ThenBy(Id) pour avoir toujours le même ordre
            (query, sortOrder) = sortOrder switch
            {
                "id"             => (query.OrderBy(m => m.Id), "id"),
                "id_desc"        => (query.OrderByDescending(m => m.Id), "id_desc"),
                "name_desc"      => (query.OrderByDescending(m => m.Name).ThenBy(m => m.Id), "name_desc"),
                "genre"          => (query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id), "genre"),
                "genre_desc"     => (query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id), "genre_desc"),
                "available"      => (query.OrderBy(m => m.IsAvailable).ThenBy(m => m.Name).ThenBy(m => m.Id), "available"),
                "available_desc" => (query.OrderByDescending(m => m.IsAvailable).ThenBy(m => m.Name).ThenBy(m => m.Id), "available_desc"),
                _                => (query.OrderBy(m => m.Name).ThenBy(m => m.Id), "name"),
            };

            var total = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return View(new MovieIndexViewModel
            {
                Movies = movies,
                SortOrder = sortOrder,
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            });
        }

        // GET: /Movie/Details/1
        // le film vient de SQL Server, les avis et la moyenne de MongoDB
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _db.Movies.AsNoTracking()
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null) return NotFound();

            var vm = new MovieDetailsViewModel { Movie = movie };

            // on charge les clients seulement si le film est disponible (bouton Louer)
            if (movie.IsAvailable)
                vm.Customers = await _rentalService.GetCustomersAsync();

            try
            {
                vm.Reviews = await _reviews.GetByMovieAsync(id);
                var summary = await _reviews.GetSummaryAsync(id);
                vm.AverageRating = summary.Average;
                vm.ReviewCount = summary.Count;
            }
            catch (Exception ex) when (ex is MongoException or TimeoutException)
            {
                vm.ReviewsError = "Les avis sont indisponibles (MongoDB injoignable).";
            }
            catch (FormatException)
            {
                // si un avis a un champ avec un mauvais type, toute la liste plante
                vm.ReviewsError = "Les avis sont illisibles : un document de la collection a un format inattendu.";
            }
            return View(vm);
        }

        // POST: /Movie/Rent/1 (bouton Louer de la page Details)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent([FromRoute] int id, int customerId)
        {
            var result = await _rentalService.RentAsync(id, customerId);

            if (result.Success)
                TempData["Success"] = "Location enregistrée.";
            else
                TempData["Error"] = result.Error; // message renvoyé par le service

            return RedirectToAction(nameof(Details), new { id });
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

            movie.IsAvailable = true; // pas saisi par l'utilisateur
            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Le film « {movie.Name} » a été créé.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Movie/Edit/1
        // au TP1 cette action retournait juste Content("Test Id" + id)
        [HttpGet("Movie/Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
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

            // on recharge le film et on change seulement le nom et le genre
            var existing = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id);
            if (existing is null) return NotFound();

            await ValidateGenreAsync(movie.GenreId);

            if (!ModelState.IsValid)
            {
                await PopulateGenresAsync(movie.GenreId);
                return View(movie);
            }

            existing.Name = movie.Name;
            existing.GenreId = movie.GenreId;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Le film « {existing.Name} » a été modifié.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Movie/Delete/1 (confirmation)
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _db.Movies.AsNoTracking()
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null) return NotFound();

            return View(movie);
        }

        // POST: /Movie/Delete/1
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.Movies.FindAsync(id);
            if (movie is null) return RedirectToAction(nameof(Index));

            // pas de clé étrangère avec la base des locations, donc on vérifie ici qu'il n'est pas loué
            if (!movie.IsAvailable)
            {
                TempData["Error"] = $"Impossible de supprimer « {movie.Name} » : le film est actuellement loué.";
                return RedirectToAction(nameof(Index));
            }

            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Le film « {movie.Name} » a été supprimé.";
            return RedirectToAction(nameof(Index));
        }

        // ----- Partie TP1 -----

        // GET: /Movie/released/2020/03 (le mois est optionnel)
        // year sur 4 chiffres et month entre 1 et 12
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
            var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null) return NotFound();

            var customers = await _rentalService.GetCustomersOfMovieAsync(id);
            return View(new MovieCustomerViewModel { Movie = movie, Customers = customers });
        }

        // GET: /Movie/CustomerDetails/2
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var customer = await _rentalService.GetCustomerAsync(id);
            if (customer is null) return Content("Client introuvable");

            return Content(customer.Name);
        }

        // liste des genres pour Create et Edit
        private async Task PopulateGenresAsync(Guid? selectedGenreId = null)
        {
            var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);
        }

        // Guid.Empty veut dire qu'aucun genre n'est choisi, sinon on vérifie qu'il existe
        private async Task ValidateGenreAsync(Guid genreId)
        {
            if (genreId == Guid.Empty)
                ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            else if (!await _db.Genres.AnyAsync(g => g.Id == genreId))
                ModelState.AddModelError(nameof(Movie.GenreId), "Ce genre n'existe pas.");
        }
    }
}
