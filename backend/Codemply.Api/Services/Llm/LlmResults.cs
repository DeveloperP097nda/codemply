using System.Text.Json.Serialization;

namespace Codemply.Api.Services.Llm;

public record GeneratedRoadmap
{
    [JsonPropertyName("topics")]
    public List<GeneratedTopic> Topics { get; init; } = [];
}

public record GeneratedTopic
{
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("summary")]
    public string Summary { get; init; } = string.Empty;
}

public record GeneratedTaskList
{
    [JsonPropertyName("tasks")]
    public List<GeneratedTask> Tasks { get; init; } = [];
}

public record GeneratedTask
{
    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("verification")]
    public string Verification { get; init; } = string.Empty;
}

public record GeneratedChallenge
{
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("scenario")]
    public string Scenario { get; init; } = string.Empty;

    [JsonPropertyName("task")]
    public string Task { get; init; } = string.Empty;

    [JsonPropertyName("acceptance")]
    public List<string> Acceptance { get; init; } = [];
}

public record GeneratedScaffold
{
    [JsonPropertyName("summary")]
    public string Summary { get; init; } = string.Empty;

    [JsonPropertyName("runCommand")]
    public string RunCommand { get; init; } = string.Empty;

    [JsonPropertyName("files")]
    public List<ScaffoldFile> Files { get; init; } = [];
}

public record ScaffoldFile
{
    [JsonPropertyName("path")]
    public string Path { get; init; } = string.Empty;

    [JsonPropertyName("contents")]
    public string Contents { get; init; } = string.Empty;
}

public record BuildIdeaList
{
    [JsonPropertyName("ideas")]
    public List<BuildIdea> Ideas { get; init; } = [];
}

public record BuildIdea
{
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("teaches")]
    public string Teaches { get; init; } = string.Empty;
}

public record GeneratedQuiz
{
    [JsonPropertyName("questions")]
    public List<string> Questions { get; init; } = [];
}

public record QuizGrade
{
    [JsonPropertyName("correct")]
    public bool Correct { get; init; }

    [JsonPropertyName("feedback")]
    public string Feedback { get; init; } = string.Empty;
}

public record CodeReviewResult
{
    [JsonPropertyName("verdict")]
    public string Verdict { get; init; } = string.Empty;

    [JsonPropertyName("feedback")]
    public string Feedback { get; init; } = string.Empty;

    [JsonPropertyName("verificationQuestion")]
    public string? VerificationQuestion { get; init; }
}

public record SkillGapReport
{
    [JsonPropertyName("strengths")]
    public List<string> Strengths { get; init; } = [];

    [JsonPropertyName("gaps")]
    public List<SkillGap> Gaps { get; init; } = [];

    [JsonPropertyName("suggestedRoadmapTopics")]
    public List<string> SuggestedRoadmapTopics { get; init; } = [];
}

public record SkillGap
{
    [JsonPropertyName("skill")]
    public string Skill { get; init; } = string.Empty;

    [JsonPropertyName("rationale")]
    public string Rationale { get; init; } = string.Empty;

    [JsonPropertyName("priority")]
    public string Priority { get; init; } = string.Empty;
}
