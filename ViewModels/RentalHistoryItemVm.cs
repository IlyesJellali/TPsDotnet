namespace AspCoreCinemaTP4.ViewModels
{
    // une location d'un client : titre du film + date
    public class RentalHistoryItemVm
    {
        public int RentalId { get; set; }
        public int MovieId { get; set; }
        public string MovieName { get; set; } = "";
        public DateTime RentedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
    }
}
