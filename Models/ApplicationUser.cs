using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AspCoreCinemaTP4.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        public string? City { get; set; }

        // id du Customer dans la base des locations (autre base, donc pas de clé étrangère)
        public int? CustomerId { get; set; }
    }
}
