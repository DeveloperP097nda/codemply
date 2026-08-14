using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Contracts;

public record GapAnalysisRequest
{
    [Required, MinLength(100), MaxLength(20000)]
    public string ResumeText { get; init; } = string.Empty;
}

public record GapAnalysisResponse
{
    public required IReadOnlyList<string> Strengths { get; init; }

    public required IReadOnlyList<SkillGapResponse> Gaps { get; init; }

    public required IReadOnlyList<string> SuggestedRoadmapTopics { get; init; }
}

public record SkillGapResponse
{
    public required string Skill { get; init; }

    public required string Rationale { get; init; }

    public required string Priority { get; init; }
}
