using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AspCoreCinemaTP123.Models
{
    // un avis dans MongoDB (collection reviews)
    // les champs en plus sont gardés dans Extra
    public class MovieReview
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        // id du film dans SQL Server (pas de clé étrangère)
        [BsonElement("movieId")]
        public int MovieId { get; set; }

        [BsonElement("author")]
        public string Author { get; set; } = string.Empty;

        [BsonElement("rating")]
        public int Rating { get; set; }

        [BsonElement("comment")]
        public string? Comment { get; set; }

        [BsonElement("tags")]
        public List<string> Tags { get; set; } = new();

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonExtraElements]
        public BsonDocument? Extra { get; set; }
    }
}
