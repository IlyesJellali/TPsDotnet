namespace AspCoreCinemaTP4.ViewModels
{
    // projection d'un film sans exposer l'entité Movie (requête 5)
    public class MovieListItemVm
    {
        public string Name { get; set; } = "";
        public string GenreName { get; set; } = "";
        public bool IsAvailable { get; set; }
    }
}
