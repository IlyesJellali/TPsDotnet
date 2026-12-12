using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.ViewModels;

namespace AspCoreCinemaTP4.Services
{
    public interface IRentalService
    {
        Task<List<RentalRowViewModel>> GetAllAsync();
        Task<List<Customer>> GetCustomersAsync();
        Task<List<Movie>> GetAvailableMoviesAsync();
        Task<List<Customer>> GetCustomersOfMovieAsync(int movieId);

        Task<ServiceResult> RentAsync(int movieId, int customerId);
        Task<ServiceResult> RentForUserAsync(string userId, int movieId);
        Task<ServiceResult> ReturnAsync(int rentalId);

        // I.6 : service qui traverse les deux contextes
        Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

        // I.5 : requêtes 9 à 12
        Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
        Task<List<MovieRentCountVm>> GetMostRentedMoviesAsync(int top);
        Task<List<Movie>> GetNeverRentedMoviesAsync();
        Task<double> GetAverageRentalsPerCustomerAsync();

        // Q11 : ownerCustomerId = null pour l'admin (il voit tout)
        Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int? ownerCustomerId);
    }
}
