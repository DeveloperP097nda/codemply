namespace Codemply.Api.Entities;

public class LearningTask
{
    public Guid Id { get; set; }

    public Guid RoadmapTopicId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int OrderIndex { get; set; }

    public VerificationType VerificationType { get; set; }

    public LearningTaskStatus Status { get; set; } = LearningTaskStatus.NotStarted;

    public bool IsChallenge { get; set; }

    public ChallengeLevel? Level { get; set; }

    public string? TutorFeedback { get; set; }

    public RoadmapTopic RoadmapTopic { get; set; } = null!;

    public ICollection<QuizResult> QuizResults { get; set; } = [];
}
