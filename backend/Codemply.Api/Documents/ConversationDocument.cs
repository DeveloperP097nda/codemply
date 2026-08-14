using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Codemply.Api.Documents;

public class ConversationDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("userId")]
    public Guid UserId { get; set; }

    [BsonElement("roadmapTopicId")]
    public Guid RoadmapTopicId { get; set; }

    [BsonElement("messages")]
    public List<ConversationMessage> Messages { get; set; } = [];

    [BsonElement("sessionSummary")]
    public string? SessionSummary { get; set; }
}

public class ConversationMessage
{
    [BsonElement("role")]
    public string Role { get; set; } = string.Empty;

    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    [BsonElement("timestamp")]
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
