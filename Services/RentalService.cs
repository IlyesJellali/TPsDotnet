using AspCoreCinemaTP123.Data;
using AspCoreCinemaTP123.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP123.Services
{
    public record RentalResult(bool Success, string? Error = null)
    {
        public static RentalResult Ok() => new(true);
        public static RentalResult Fail(string error) => new(false, error);
    }

    // une location modifie les deux bases : Movie.IsAvailable et une ligne Rental
    // pas de transaction commune, donc on utilise :
    // - RowVersion sur Movie pour que deux personnes ne louent pas le même film en même temps
    // - une compensation : si l'ajout de la location échoue, on remet le film disponible
    public class RentalService
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rentals;
        private readonly ILogger<RentalService> _logger;

        public RentalService(ApplicationDbContext catalog, RentalDbContext rentals, ILogger<RentalService> logger)
        {
            _catalog = catalog;
            _rentals = rentals;
            _logger = logger;
        }

        public Task<List<Customer>> GetCustomersAsync() =>
            _rentals.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        public Task<Customer?> GetCustomerAsync(int id) =>
            _rentals.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

        // clients qui ont ce film en location
        public Task<List<Customer>> GetCustomersOfMovieAsync(int movieId) =>
            _rentals.Customers.AsNoTracking()
                .Where(c => c.Rentals.Any(r => r.MovieId == movieId))
                .OrderBy(c => c.Name)
                .ToListAsync();

        public async Task<RentalResult> RentAsync(int movieId, int customerId)
        {
            if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
                return RentalResult.Fail("Veuillez choisir un client.");

            var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
            if (movie is null) return RentalResult.Fail("Ce film n'existe pas.");
            if (!movie.IsAvailable) return RentalResult.Fail("Ce film est déjà loué.");

            // étape 1 : on marque le film comme loué (vérifié avec RowVersion)
            movie.IsAvailable = false;
            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return RentalResult.Fail("Ce film vient d'être loué par quelqu'un d'autre. Réessayez.");
            }

            // étape 2 : on ajoute la location dans l'autre base
            try
            {
                _rentals.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
                await _rentals.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Échec de l'enregistrement de la location du film {MovieId} : compensation.", movieId);
                return await CompensateAsync(movieId)
                    ? RentalResult.Fail("La location n'a pas pu être enregistrée. Le film a été remis à disposition.")
                    : RentalResult.Fail("La location a échoué et le film n'a pas pu être remis à disposition : contactez un administrateur.");
            }

            return RentalResult.Ok();
        }

        public async Task<RentalResult> ReturnAsync(int rentalId)
        {
            var rental = await _rentals.Rentals.FindAsync(rentalId);
            if (rental is null) return RentalResult.Fail("Cette location n'existe pas.");

            var movieId = rental.MovieId;

            // on supprime d'abord la location, comme ça en cas d'erreur le film reste loué
            _rentals.Rentals.Remove(rental);
            await _rentals.SaveChangesAsync();

            return await CompensateAsync(movieId)
                ? RentalResult.Ok()
                : RentalResult.Fail("Location supprimée, mais le film n'a pas pu être remis à disposition.");
        }

        // remet le film disponible (ExecuteUpdate ne vérifie pas RowVersion, c'est voulu ici)
        private async Task<bool> CompensateAsync(int movieId)
        {
            try
            {
                await _catalog.Movies.Where(m => m.Id == movieId)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Compensation impossible : le film {MovieId} reste marqué loué sans location.", movieId);
                return false;
            }
        }
    }
}
