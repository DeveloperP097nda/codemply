namespace Codemply.Api.Entities;

public class RoadmapTopic
{
    public Guid Id { get; set; }

    public Guid RoadmapId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public int OrderIndex { get; set; }

    public TopicStatus Status { get; set; } = TopicStatus.NotStarted;

    public DateTimeOffset? CompletedAt { get; set; }

    public string? Cheatsheet { get; set; }

    public bool TasksGenerated { get; set; }

    public bool IsChallengeTopic { get; set; }

    public Roadmap Roadmap { get; set; } = null!;

    public ICollection<LearningTask> Tasks { get; set; } = [];
}
