namespace Codemply.Api.Entities;

public class LearnerMemoryEntry
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid RoadmapId { get; set; }

    public string RollingSummary { get; set; } = string.Empty;

    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
}
