using System.ComponentModel.DataAnnotations;

namespace AspCoreCinemaTP123.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du film est obligatoire.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        // chaque film a un genre
        [Display(Name = "Genre")]
        public Guid GenreId { get; set; }

        public Genre? Genre { get; set; }

        // false quand le film est loué
        [Display(Name = "Disponible")]
        public bool IsAvailable { get; set; } = true;

        // concurrence optimiste : SQL Server change cette valeur à chaque modification
        // si elle a changé entre la lecture et l'UPDATE, EF Core lance une DbUpdateConcurrencyException
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
