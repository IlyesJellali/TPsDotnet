using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Controllers
{
    // liste des utilisateurs (e-mail, ville) pour l'admin, via UserManager
    [Authorize(Roles = Roles.Admin)]
    public class UserManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserManagementController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .Select(u => new UserRowVm { Email = u.Email ?? "", City = u.City, CustomerId = u.CustomerId })
                .ToListAsync();

            return View(users);
        }
    }
}
