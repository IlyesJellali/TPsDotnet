using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Controllers
{
    public class GenreController : Controller
    {
        private readonly ApplicationDbContext _db;

        // le contexte est injecté par le constructeur
        public GenreController(ApplicationDbContext db) => _db = db;

        // GET: /Genre
        public async Task<IActionResult> Index()
            => View(await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync());

        // GET: /Genre/Create
        public IActionResult Create() => View();

        // POST: /Genre/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid) return View(genre);

            _db.Genres.Add(genre);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
