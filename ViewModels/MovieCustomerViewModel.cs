using AspCoreCinemaTP123.Models;

namespace AspCoreCinemaTP123.ViewModels
{
    // un film + la liste des clients qui l'ont loue (question 5 du TP1)
    public class MovieCustomerViewModel
    {
        public Movie Movie { get; set; } = new();
        public List<Customer> Customers { get; set; } = new();
    }
}
