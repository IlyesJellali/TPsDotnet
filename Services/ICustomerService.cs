using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.ViewModels;

namespace AspCoreCinemaTP4.Services
{
    public record CustomerListResult(List<CustomerRowViewModel> Rows, string Sql);

    public interface ICustomerService
    {
        // pages Clients du TP3 (Include contre Select)
        Task<CustomerListResult> GetWithIncludeAsync();
        Task<CustomerListResult> GetWithSelectAsync();
        Task<List<MembershipType>> GetMembershipTypesAsync();
        Task<bool> MembershipExistsAsync(int membershipTypeId);
        Task CreateAsync(Customer customer);
        Task<Customer?> GetByIdAsync(int id);

        // lien entre l'utilisateur Identity et le client
        Task<int> CreateForUserAsync(string name, string? email);
        Task<int?> FindCustomerIdAsync(string userId);
        Task<int> GetOrCreateCustomerIdAsync(string userId);
    }
}
