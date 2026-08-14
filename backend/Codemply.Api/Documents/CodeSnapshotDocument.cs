using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Codemply.Api.Documents;

public class CodeSnapshotDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("userId")]
    public Guid UserId { get; set; }

    [BsonElement("taskId")]
    public Guid TaskId { get; set; }

    [BsonElement("filePath")]
    public string FilePath { get; set; } = string.Empty;

    [BsonElement("diff")]
    public string Diff { get; set; } = string.Empty;

    [BsonElement("aiReview")]
    public string? AiReview { get; set; }

    [BsonElement("timestamp")]
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
