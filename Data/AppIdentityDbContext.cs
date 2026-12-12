using AspCoreCinemaTP4.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Data
{
    // 3e contexte, seulement pour Identity (utilisateurs, rôles), dans sa propre base (voir Q6)
    public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // obligatoire : configure les clés des tables AspNet*
            base.OnModelCreating(builder);
        }
    }
}
