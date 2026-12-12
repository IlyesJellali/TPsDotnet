using System.ComponentModel.DataAnnotations;

namespace AspCoreCinemaTP123.Models
{
    public class Genre
    {
        // Guid car les Id de genres.json sont des Guid
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        // un genre a plusieurs films
        public ICollection<Movie> Movies { get; set; } = new List<Movie>();
    }
}
