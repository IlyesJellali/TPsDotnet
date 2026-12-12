namespace AspCoreCinemaTP123.Services
{
    // section MongoDb de appsettings.json
    public class MongoSettings
    {
        public string ConnectionString { get; set; } = "mongodb://localhost:27017";
        public string DatabaseName { get; set; } = "CinemaReviews";
        public string ReviewsCollection { get; set; } = "reviews";
    }
}
