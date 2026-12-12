using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreCinemaTP4.Controllers
{
    // pages Clients du TP3, réservées à l'admin
    [Authorize(Roles = Roles.Admin)]
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customers;
        private readonly IHostEnvironment _env;

        public CustomerController(ICustomerService customers, IHostEnvironment env)
        {
            _customers = customers;
            _env = env;
        }

        // GET: /Customer (méthode 1 : Include)
        public async Task<IActionResult> Index()
        {
            var result = await _customers.GetWithIncludeAsync();
            ShowSql(result.Sql, "Include (entités complètes)");
            return View(result.Rows);
        }

        // GET: /Customer/IndexLight (méthode 2 : Select vers un ViewModel)
        public async Task<IActionResult> IndexLight()
        {
            var result = await _customers.GetWithSelectAsync();
            ShowSql(result.Sql, "Select vers un ViewModel (colonnes utiles seulement)");
            return View("Index", result.Rows);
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
            if (!await _customers.MembershipExistsAsync(c.MembershipTypeId))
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

            await _customers.CreateAsync(c);
            TempData["Success"] = $"Le client « {c.Name} » a été ajouté.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadMembershipsAsync(int? selectedId = null)
        {
            var memberships = await _customers.GetMembershipTypesAsync();
            ViewBag.Memberships = memberships
                .Select(m => new SelectListItem
                {
                    Text = m.Name,
                    Value = m.Id.ToString(),
                    Selected = selectedId == m.Id
                })
                .ToList();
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
