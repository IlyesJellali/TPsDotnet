namespace AspCoreCinemaTP4.Services
{
    public interface IReviewService
    {
        Task<ServiceResult> AddAsync(int movieId, string? author, int rating, string? comment, string? tags);
    }
}
