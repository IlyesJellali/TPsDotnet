using AspCoreCinemaTP123.Models;

namespace AspCoreCinemaTP123.ViewModels
{
    // liste des films avec tri et pagination
    public class MovieIndexViewModel
    {
        public List<Movie> Movies { get; set; } = new();

        public string SortOrder { get; set; } = "name";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 5;
        public int TotalCount { get; set; }

        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }
}
