using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using AspCoreCinemaTP123.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Controllers
{
    public class CustomerController : Controller
    {
        private readonly RentalDbContext _db;
        private readonly IHostEnvironment _env;

        public CustomerController(RentalDbContext db, IHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // GET: /Customer
        // méthode 1 : Include (on charge les clients avec leur abonnement)
        public async Task<IActionResult> Index()
        {
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            ShowSql(query.ToQueryString(), "Include (entités complètes)");

            var customers = await query.ToListAsync();
            var rows = customers.Select(c => new CustomerRowViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();

            return View(rows);
        }

        // GET: /Customer/IndexLight
        // méthode 2 : Select vers un ViewModel (seulement les colonnes affichées)
        public async Task<IActionResult> IndexLight()
        {
            var query = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerRowViewModel
                {
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            ShowSql(query.ToQueryString(), "Select vers un ViewModel (colonnes utiles seulement)");

            return View("Index", await query.ToListAsync());
        }

        // GET: /Customer/Create
        public async Task<IActionResult> Create()
        {
            await LoadMembershipsAsync();
            return View();
        }

        // POST: /Customer/Create
        // [Bind] pour accepter seulement Name, Email et MembershipTypeId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (!await _db.MembershipTypes.AnyAsync(m => m.Id == c.MembershipTypeId))
                ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Ce type d'abonnement n'existe pas.");

            if (!ModelState.IsValid)
            {
                await LoadMembershipsAsync(c.MembershipTypeId);

                // liste de toutes les erreurs du formulaire pour les afficher dans la vue
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return View(c);
            }

            _db.Customers.Add(c);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Le client « {c.Name} » a été ajouté.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadMembershipsAsync(int? selectedId = null)
        {
            ViewBag.Memberships = await _db.MembershipTypes
                .AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => new SelectListItem
                {
                    Text = m.Name,
                    Value = m.Id.ToString(),
                    Selected = selectedId == m.Id
                })
                .ToListAsync();
        }

        // affiche le SQL généré dans la page (seulement en développement)
        private void ShowSql(string sql, string method)
        {
            if (!_env.IsDevelopment()) return;
            ViewBag.Sql = sql;
            ViewBag.Method = method;
        }
    }
}
