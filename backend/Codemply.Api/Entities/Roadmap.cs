namespace Codemply.Api.Entities;

public class Roadmap
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Topic { get; set; } = string.Empty;

    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;

    public RoadmapSourceType SourceType { get; set; }

    public RoadmapStatus Status { get; set; } = RoadmapStatus.Active;

    public LearnerStage Stage { get; set; } = LearnerStage.Beginner;

    public TeachingStyle Style { get; set; } = TeachingStyle.Balanced;

    public string? BuildGoal { get; set; }

    public string? StartingPoint { get; set; }

    public ProjectMode ProjectMode { get; set; } = ProjectMode.None;

    public string? ProjectPath { get; set; }

    public string? ProjectSummary { get; set; }

    public DateTimeOffset? ProjectSummarisedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public ICollection<RoadmapTopic> Topics { get; set; } = [];
}
