using AspCoreCinemaTP4.Models;
using AspCoreCinemaTP4.Repositories;
using AspCoreCinemaTP4.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AspCoreCinemaTP4.Services
{
    public class CustomerService : ICustomerService
    {
        // abonnement Standard (seed du TP3) donné aux clients créés à l'inscription
        private const int StandardMembershipId = 1;

        private readonly IGenericRepository<Customer> _customers;
        private readonly IGenericRepository<MembershipType> _memberships;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomerService(IGenericRepository<Customer> customers,
            IGenericRepository<MembershipType> memberships,
            UserManager<ApplicationUser> userManager)
        {
            _customers = customers;
            _memberships = memberships;
            _userManager = userManager;
        }

        // méthode 1 : Include (on charge les clients avec leur abonnement)
        public async Task<CustomerListResult> GetWithIncludeAsync()
        {
            var query = _customers.Query()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            var customers = await query.ToListAsync();
            var rows = customers.Select(c => new CustomerRowViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();

            return new CustomerListResult(rows, query.ToQueryString());
        }

        // méthode 2 : Select vers un ViewModel (seulement les colonnes affichées)
        public async Task<CustomerListResult> GetWithSelectAsync()
        {
            var query = _customers.Query()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerRowViewModel
                {
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            return new CustomerListResult(await query.ToListAsync(), query.ToQueryString());
        }

        public Task<List<MembershipType>> GetMembershipTypesAsync() =>
            _memberships.Query().OrderBy(m => m.Id).ToListAsync();

        public Task<bool> MembershipExistsAsync(int membershipTypeId) =>
            _memberships.Query().AnyAsync(m => m.Id == membershipTypeId);

        public async Task CreateAsync(Customer customer)
        {
            await _customers.AddAsync(customer);
            await _customers.SaveChangesAsync();
        }

        public Task<Customer?> GetByIdAsync(int id) => _customers.Query().FirstOrDefaultAsync(c => c.Id == id);

        public async Task<int> CreateForUserAsync(string name, string? email)
        {
            var customer = new Customer
            {
                Name = name.Length > 100 ? name[..100] : name,
                Email = email,
                MembershipTypeId = StandardMembershipId
            };

            await _customers.AddAsync(customer);
            await _customers.SaveChangesAsync();
            return customer.Id;
        }

        public async Task<int?> FindCustomerIdAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            return user?.CustomerId;
        }

        // création paresseuse du client (voir Q8) : si l'inscription n'a pas pu le créer, on le crée ici
        public async Task<int> GetOrCreateCustomerIdAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId)
                       ?? throw new InvalidOperationException("Utilisateur introuvable.");

            if (user.CustomerId is int id && await _customers.Query().AnyAsync(c => c.Id == id))
                return id;

            // si un client avec le même e-mail existe déjà (inscription à moitié réussie), on le reprend
            var existing = await _customers.Query().FirstOrDefaultAsync(c => c.Email == user.Email);
            var customerId = existing?.Id ?? await CreateForUserAsync(user.Email ?? user.UserName ?? "Client", user.Email);

            user.CustomerId = customerId;
            await _userManager.UpdateAsync(user);
            return customerId;
        }
    }
}
