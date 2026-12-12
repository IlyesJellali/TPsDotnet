namespace AspCoreCinemaTP4.ViewModels
{
    public class RentalDetailsVm
    {
        public int RentalId { get; set; }
        public string MovieName { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string? CustomerEmail { get; set; }
        public DateTime RentedAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
    }
}
