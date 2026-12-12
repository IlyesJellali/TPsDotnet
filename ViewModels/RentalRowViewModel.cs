namespace AspCoreCinemaTP4.ViewModels
{
    // une ligne de la liste des locations (client et location d'une base, film de l'autre)
    public class RentalRowViewModel
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public string MovieName { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public DateTime RentedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
    }
}
