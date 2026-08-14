using System.ComponentModel.DataAnnotations;
using Codemply.Api.Entities;

namespace Codemply.Api.Contracts;

public record GenerateRoadmapRequest
{
    [Required, MinLength(2), MaxLength(200)]
    public string Topic { get; init; } = string.Empty;

    [MaxLength(4000)]
    public string? Context { get; init; }

    public RoadmapSourceType SourceType { get; init; } = RoadmapSourceType.Manual;

    public LearnerStage Stage { get; init; } = LearnerStage.Beginner;

    public TeachingStyle Style { get; init; } = TeachingStyle.Balanced;

    [MaxLength(1000)]
    public string? BuildGoal { get; init; }

    public ProjectMode ProjectMode { get; init; } = ProjectMode.None;

    [MaxLength(1000)]
    public string? ProjectPath { get; init; }
}

public record BuildIdeasRequest
{
    [Required, MinLength(2), MaxLength(200)]
    public string Topic { get; init; } = string.Empty;

    public LearnerStage Stage { get; init; } = LearnerStage.Beginner;
}

public record BuildIdeaResponse
{
    public required string Title { get; init; }

    public required string Description { get; init; }

    public required string Teaches { get; init; }
}

public record RoadmapSummaryResponse
{
    public required Guid Id { get; init; }

    public required string Topic { get; init; }

    public required string SourceType { get; init; }

    public required string Status { get; init; }

    public required DateTimeOffset GeneratedAt { get; init; }

    public required int TopicCount { get; init; }

    public required int CompletedTopicCount { get; init; }
}

public record RoadmapResponse
{
    public required Guid Id { get; init; }

    public required string Topic { get; init; }

    public required string SourceType { get; init; }

    public required string Status { get; init; }

    public required DateTimeOffset GeneratedAt { get; init; }

    public required IReadOnlyList<RoadmapTopicResponse> Topics { get; init; }
}

public record RoadmapTopicResponse
{
    public required Guid Id { get; init; }

    public required string Title { get; init; }

    public required string Summary { get; init; }

    public required int OrderIndex { get; init; }

    public required string Status { get; init; }

    public DateTimeOffset? CompletedAt { get; init; }

    public required bool IsChallengeTopic { get; init; }

    public bool HasCheatsheet { get; init; }
}

public record CreateChallengeRequest
{
    public ChallengeLevel Level { get; init; } = ChallengeLevel.Intermediate;
}

public record ChallengeResponse
{
    public required Guid TopicId { get; init; }

    public required Guid TaskId { get; init; }

    public required string Description { get; init; }

    public required string Level { get; init; }
}
