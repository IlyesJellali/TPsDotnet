using System.ComponentModel.DataAnnotations;

namespace AspCoreCinemaTP123.Models
{
    // type d'abonnement : Standard, Premium ou Gold
    public class MembershipType
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom de l'abonnement est obligatoire."), StringLength(50)]
        [Display(Name = "Abonnement")]
        public string Name { get; set; } = "";

        [Range(0, 100, ErrorMessage = "La remise doit être comprise entre 0 et 100.")]
        [Display(Name = "Remise (%)")]
        public int DiscountPercent { get; set; }
    }
}
