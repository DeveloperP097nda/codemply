using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Contracts;

public record TutorMessageRequest
{
    [Required, MinLength(1), MaxLength(8000)]
    public string Message { get; init; } = string.Empty;
}

public record TutorMessageResponse
{
    public required string Reply { get; init; }

    public required string TopicStatus { get; init; }
}

public record TutorTranscriptResponse
{
    public required string TopicStatus { get; init; }

    public required IReadOnlyList<TutorTurnResponse> Messages { get; init; }
}

public record TutorTurnResponse
{
    public required string Role { get; init; }

    public required string Text { get; init; }
}

public record LearningTaskResponse
{
    public required Guid Id { get; init; }

    public required string Description { get; init; }

    public required int OrderIndex { get; init; }

    public required string VerificationType { get; init; }

    public required string Status { get; init; }

    public string? TutorFeedback { get; init; }

    public required bool IsChallenge { get; init; }

    public string? Level { get; init; }
}

public record TopicDetailResponse
{
    public required Guid Id { get; init; }

    public required Guid RoadmapId { get; init; }

    public required string RoadmapTopic { get; init; }

    public required string Title { get; init; }

    public required string Summary { get; init; }

    public required int Position { get; init; }

    public required int TopicCount { get; init; }

    public required string Status { get; init; }

    public string? Cheatsheet { get; init; }

    public string? ProjectPath { get; init; }

    public Guid? NextTopicId { get; init; }
}

public record SetTaskStatusRequest
{
    [Required]
    public Entities.LearningTaskStatus Status { get; init; }
}
