namespace AspCoreCinemaTP4.ViewModels
{
    public class MyRentalsViewModel
    {
        public List<RentalHistoryItemVm> LastRentals { get; set; } = new();
        public List<RentalHistoryItemVm> History { get; set; } = new();
    }
}
