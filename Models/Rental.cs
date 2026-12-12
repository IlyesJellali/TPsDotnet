namespace AspCoreCinemaTP123.Models
{
    // une location (contexte des locations)
    public class Rental
    {
        public int Id { get; set; }

        // le film est dans l'autre base, donc pas de clé étrangère ni de navigation
        public int MovieId { get; set; }

        public int CustomerId { get; set; }

        // même base, donc navigation possible
        public Customer? Customer { get; set; }

        public DateTime RentedAt { get; set; }
    }
}
