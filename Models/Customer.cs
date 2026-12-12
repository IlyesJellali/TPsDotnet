using System.ComponentModel.DataAnnotations;

namespace AspCoreCinemaTP123.Models
{
    // un client (contexte des locations)
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
        [Display(Name = "Nom")]
        public string Name { get; set; } = "";

        [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
        [Display(Name = "E-mail")]
        public string? Email { get; set; }

        [Display(Name = "Type d'abonnement")]
        public int MembershipTypeId { get; set; }
        public MembershipType? MembershipType { get; set; }

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    }
}
