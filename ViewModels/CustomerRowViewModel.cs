namespace AspCoreCinemaTP123.ViewModels
{
    // une ligne de la liste des clients (seulement les colonnes affichées)
    public class CustomerRowViewModel
    {
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string MembershipName { get; set; } = "";
        public int DiscountPercent { get; set; }
    }
}
