using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Services
{
    // une location modifie les deux bases : Movie.IsAvailable et une ligne Rental
    // pas de transaction commune, donc on utilise :
    // - RowVersion sur Movie pour que deux personnes ne louent pas le même film en même temps (Q10)
    // - une compensation : si l'ajout de la location échoue, on remet le film disponible
    public class RentalService : IRentalService
    {
        private readonly IGenericRepository<Rental> _rentals;
        private readonly IGenericRepository<Customer> _customers;
        private readonly IMovieRepository _movies;
        private readonly ICustomerService _customerService;
        private readonly ILogger<RentalService> _logger;

        public RentalService(IGenericRepository<Rental> rentals,
            IGenericRepository<Customer> customers,
            IMovieRepository movies,
            ICustomerService customerService,
            ILogger<RentalService> logger)
        {
            _rentals = rentals;
            _customers = customers;
            _movies = movies;
            _customerService = customerService;
            _logger = logger;
        }

        public async Task<List<RentalRowViewModel>> GetAllAsync()
        {
            var rentals = await _rentals.Query()
                .Include(r => r.Customer) // même base donc Include possible
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            var names = await GetMovieNamesAsync(rentals.Select(r => r.MovieId));

            return rentals.Select(r => new RentalRowViewModel
            {
                Id = r.Id,
                MovieId = r.MovieId,
                MovieName = MovieName(names, r.MovieId),
                CustomerName = r.Customer?.Name ?? "?",
                RentedAt = r.RentedAt,
                ReturnedAt = r.ReturnedAt
            }).ToList();
        }

        public Task<List<Customer>> GetCustomersAsync() =>
            _customers.Query().OrderBy(c => c.Name).ToListAsync();

        public Task<List<Movie>> GetAvailableMoviesAsync() => _movies.GetAvailableAsync();

        // clients qui ont ce film en location en ce moment (TP1, question 5)
        public Task<List<Customer>> GetCustomersOfMovieAsync(int movieId) =>
            _customers.Query()
                .Where(c => c.Rentals.Any(r => r.MovieId == movieId && r.ReturnedAt == null))
                .OrderBy(c => c.Name)
                .ToListAsync();

        public async Task<ServiceResult> RentAsync(int movieId, int customerId)
        {
            if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
                return ServiceResult.Fail("Veuillez choisir un client.");

            if (await _rentals.Query().AnyAsync(r => r.MovieId == movieId && r.CustomerId == customerId && r.ReturnedAt == null))
                return ServiceResult.Fail("Vous louez déjà ce film.");

            var movie = await _movies.GetByIdAsync(movieId);
            if (movie is null) return ServiceResult.Fail("Ce film n'existe pas.");
            if (!movie.IsAvailable) return ServiceResult.Fail("Ce film est déjà loué.");

            // étape 1 (catalogue) : on marque le film comme loué, EF vérifie RowVersion dans le WHERE
            movie.IsAvailable = false;
            try
            {
                await _movies.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceResult.Fail("Ce film vient d'être loué par quelqu'un d'autre. Réessayez.");
            }

            // étape 2 (locations) : on ajoute la location dans l'autre base
            try
            {
                await _rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
                await _rentals.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Échec de l'enregistrement de la location du film {MovieId}", movieId);
                return await CompensateAsync(movieId)
                    ? ServiceResult.Fail("La location n'a pas pu être enregistrée. Le film a été remis à disposition.")
                    : ServiceResult.Fail("La location a échoué et le film n'a pas pu être remis à disposition : contactez un administrateur.");
            }

            return ServiceResult.Ok();
        }

        // II.5 : location par l'utilisateur connecté
        public async Task<ServiceResult> RentForUserAsync(string userId, int movieId)
        {
            var customerId = await _customerService.GetOrCreateCustomerIdAsync(userId);
            return await RentAsync(movieId, customerId);
        }

        public async Task<ServiceResult> ReturnAsync(int rentalId)
        {
            var rental = await _rentals.GetByIdAsync(rentalId);
            if (rental is null) return ServiceResult.Fail("Cette location n'existe pas.");
            if (rental.ReturnedAt is not null) return ServiceResult.Fail("Ce film a déjà été rendu.");

            // on garde la location dans l'historique, on note juste la date de retour
            rental.ReturnedAt = DateTime.UtcNow;
            await _rentals.SaveChangesAsync();

            return await CompensateAsync(rental.MovieId)
                ? ServiceResult.Ok()
                : ServiceResult.Fail("Retour enregistré, mais le film n'a pas pu être remis à disposition.");
        }

        // I.6 / Q4 : 1 requête sur la base des locations + 1 requête sur le catalogue (pas de N+1)
        public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
        {
            var rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            return await ToHistoryAsync(rentals);
        }

        // 9. les n dernières locations d'un client
        public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
        {
            var rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .Take(n)
                .ToListAsync();

            return await ToHistoryAsync(rentals);
        }

        // 10. films les plus loués : regroupement dans la base des locations, titres dans le catalogue
        public async Task<List<MovieRentCountVm>> GetMostRentedMoviesAsync(int top)
        {
            var counts = await _rentals.Query()
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(top)
                .ToListAsync();

            var names = await GetMovieNamesAsync(counts.Select(c => c.MovieId));

            return counts.Select(c => new MovieRentCountVm
            {
                MovieId = c.MovieId,
                MovieName = MovieName(names, c.MovieId),
                RentalCount = c.Count
            }).ToList();
        }

        // 11. films jamais loués : ids loués d'un côté, puis NOT IN côté catalogue
        public async Task<List<Movie>> GetNeverRentedMoviesAsync()
        {
            var rentedIds = await _rentals.Query()
                .Select(r => r.MovieId)
                .Distinct()
                .ToListAsync();

            return await _movies.Query()
                .Include(m => m.Genre)
                .Where(m => !rentedIds.Contains(m.Id))
                .OrderBy(m => m.Name)
                .ToListAsync();
        }

        // 12. moyenne du nombre de locations par client (les clients sans location comptent pour 0)
        public async Task<double> GetAverageRentalsPerCustomerAsync()
        {
            var countsPerCustomer = _customers.Query().Select(c => c.Rentals.Count());

            // Average sur une liste vide lance une exception
            if (!await countsPerCustomer.AnyAsync()) return 0;

            return await countsPerCustomer.AverageAsync();
        }

        // Q11 : le filtre sur le client est fait ici, pas seulement dans la vue
        public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int? ownerCustomerId)
        {
            var query = _rentals.Query()
                .Include(r => r.Customer)
                .Where(r => r.Id == rentalId);

            if (ownerCustomerId.HasValue)
                query = query.Where(r => r.CustomerId == ownerCustomerId.Value);

            var rental = await query.FirstOrDefaultAsync();
            if (rental is null) return null;

            var movie = await _movies.Query().FirstOrDefaultAsync(m => m.Id == rental.MovieId);

            return new RentalDetailsVm
            {
                RentalId = rental.Id,
                MovieName = movie?.Name ?? $"(film n°{rental.MovieId} supprimé)",
                CustomerName = rental.Customer?.Name ?? "?",
                CustomerEmail = rental.Customer?.Email,
                RentedAt = rental.RentedAt,
                ReturnedAt = rental.ReturnedAt
            };
        }

        // ----- méthodes privées -----

        private async Task<List<RentalHistoryItemVm>> ToHistoryAsync(List<Rental> rentals)
        {
            var names = await GetMovieNamesAsync(rentals.Select(r => r.MovieId));

            return rentals.Select(r => new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieName = MovieName(names, r.MovieId),
                RentedAt = r.RentedAt,
                ReturnedAt = r.ReturnedAt
            }).ToList();
        }

        // une seule requête pour tous les films (WHERE Id IN (...)) au lieu d'une requête par location
        private Task<Dictionary<int, string>> GetMovieNamesAsync(IEnumerable<int> movieIds)
        {
            var ids = movieIds.Distinct().ToList();
            return _movies.Query()
                .Where(m => ids.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);
        }

        private static string MovieName(Dictionary<int, string> names, int movieId) =>
            names.GetValueOrDefault(movieId, $"(film n°{movieId} supprimé)");

        private async Task<bool> CompensateAsync(int movieId)
        {
            try
            {
                return await _movies.SetAvailabilityAsync(movieId, true);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Le film {MovieId} reste marqué loué sans location", movieId);
                return false;
            }
        }
    }
}
