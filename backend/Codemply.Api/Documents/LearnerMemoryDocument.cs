using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Codemply.Api.Documents;

public class LearnerMemoryDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("userId")]
    public Guid UserId { get; set; }

    [BsonElement("roadmapId")]
    public Guid RoadmapId { get; set; }

    [BsonElement("rollingSummary")]
    public string RollingSummary { get; set; } = string.Empty;

    [BsonElement("lastUpdated")]
    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
}
