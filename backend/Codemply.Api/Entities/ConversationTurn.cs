namespace Codemply.Api.Entities;

public class ConversationTurn
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid RoadmapTopicId { get; set; }

    public int Sequence { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
