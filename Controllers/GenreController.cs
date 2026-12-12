using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreCinemaTP4.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class GenreController : Controller
    {
        private readonly IGenreService _genres;
        private readonly IMovieService _movies;

        public GenreController(IGenreService genres, IMovieService movies)
        {
            _genres = genres;
            _movies = movies;
        }

        // GET: /Genre
        [AllowAnonymous]
        public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

        // GET: /Genre/Details/{id} : films du genre (requête 3, via le repository)
        [AllowAnonymous]
        public async Task<IActionResult> Details(Guid id)
        {
            var genre = await _genres.GetByIdAsync(id);
            if (genre is null) return NotFound();

            ViewBag.Movies = await _movies.GetByGenreIdAsync(id);
            return View(genre);
        }

        // GET: /Genre/Create
        public IActionResult Create() => View();

        // POST: /Genre/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid) return View(genre);

            await _genres.CreateAsync(genre);
            TempData["Success"] = $"Le genre « {genre.Name} » a été créé.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Genre/Edit/{id}
        public async Task<IActionResult> Edit(Guid id)
        {
            var genre = await _genres.GetByIdAsync(id);
            return genre is null ? NotFound() : View(genre);
        }

        // POST: /Genre/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] Guid id, [Bind("Id,Name")] Genre genre)
        {
            if (id != genre.Id) return NotFound();
            if (!ModelState.IsValid) return View(genre);

            if (!await _genres.UpdateAsync(id, genre.Name)) return NotFound();

            TempData["Success"] = $"Le genre « {genre.Name} » a été modifié.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Genre/Delete/{id}
        public async Task<IActionResult> Delete(Guid id)
        {
            var genre = await _genres.GetByIdAsync(id);
            if (genre is null) return NotFound();

            ViewBag.CanDelete = await _genres.CanDeleteGenreAsync(id);
            return View(genre);
        }

        // POST: /Genre/Delete/{id}
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var result = await _genres.DeleteAsync(id);
            if (result.Success) TempData["Success"] = "Le genre a été supprimé.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }
    }
}
