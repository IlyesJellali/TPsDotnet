using System.Text.Json;
using AspCoreCinemaTP123.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Data
{
    // contexte du catalogue : films et genres (Customer est dans RentalDbContext)
    public class ApplicationDbContext : DbContext
    {
        // version générique car on a deux contextes
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Genre> Genres => Set<Genre>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            // relation 1-N avec l'API Fluent : un genre a plusieurs films
            // Restrict : on ne peut pas supprimer un genre qui a encore des films (par défaut ce serait Cascade)
            mb.Entity<Movie>()
                .HasOne(m => m.Genre)
                .WithMany(g => g.Movies)
                .HasForeignKey(m => m.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----- SEED -----
            // Id fixes (pas de Guid.NewGuid()) et seulement les clés étrangères, pas les navigations

            // les genres sont lus dans genres.json (copié dans bin/ grâce au .csproj)
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
            var genres = JsonSerializer.Deserialize<List<Genre>>(
                             File.ReadAllText(path),
                             new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                         ?? new List<Genre>();

            mb.Entity<Genre>().HasData(genres);

            // mêmes Guid que dans genres.json (Science-fiction avec un tiret n'est pas un nom de variable valide)
            var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
            var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

            mb.Entity<Movie>().HasData(
                new Movie { Id = 1, Name = "Inception",    GenreId = scienceFiction, IsAvailable = true },
                new Movie { Id = 2, Name = "Gladiator",    GenreId = action,         IsAvailable = true },
                new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
        }
    }
}
