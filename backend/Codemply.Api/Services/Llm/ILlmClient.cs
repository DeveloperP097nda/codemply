namespace Codemply.Api.Services.Llm;

public interface ILlmClient
{
    Task<GeneratedRoadmap> GenerateRoadmapAsync(
        LlmCredential credential,
        RoadmapBrief brief,
        CancellationToken cancellationToken = default);

    Task<BuildIdeaList> SuggestBuildIdeasAsync(
        LlmCredential credential,
        string targetSkill,
        string stage,
        CancellationToken cancellationToken = default);

    Task<SkillGapReport> AnalyzeSkillGapsAsync(
        LlmCredential credential,
        string resumeText,
        CancellationToken cancellationToken = default);

    Task<string> SummariseProjectAsync(
        LlmCredential credential,
        ProjectSummaryRequest request,
        CancellationToken cancellationToken = default);

    Task<GeneratedScaffold> ScaffoldProjectAsync(
        LlmCredential credential,
        ScaffoldRequest request,
        CancellationToken cancellationToken = default);

    Task<string> WriteCheatsheetAsync(
        LlmCredential credential,
        CheatsheetRequest request,
        CancellationToken cancellationToken = default);

    Task<GeneratedChallenge> GenerateChallengeAsync(
        LlmCredential credential,
        ChallengeBrief brief,
        CancellationToken cancellationToken = default);

    Task<GeneratedTaskList> GenerateTopicTasksAsync(
        LlmCredential credential,
        TopicTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<string> ContinueTutorSessionAsync(
        LlmCredential credential,
        TutorTurnRequest request,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamTutorSessionAsync(
        LlmCredential credential,
        TutorTurnRequest request,
        CancellationToken cancellationToken = default);

    Task<GeneratedQuiz> GenerateQuizAsync(
        LlmCredential credential,
        QuizRequest request,
        CancellationToken cancellationToken = default);

    Task<QuizGrade> GradeAnswerAsync(
        LlmCredential credential,
        QuizGradeRequest request,
        CancellationToken cancellationToken = default);

    Task<CodeReviewResult> ReviewCodeAsync(
        LlmCredential credential,
        CodeReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<string> NarrateAsync(
        LlmCredential credential,
        string writtenReply,
        CancellationToken cancellationToken = default);

    Task<string> SummarizeLearnerAsync(
        LlmCredential credential,
        string? previousSummary,
        IReadOnlyList<TranscriptTurn> turns,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListModelsAsync(
        LlmCredential credential, CancellationToken cancellationToken = default);
}

public enum LlmFailure
{
    InvalidApiKey,

    RateLimited,

    ProviderRejected,

    Refused,

    InvalidResponse,

    Unavailable
}

public class LlmException(LlmFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public LlmFailure Failure { get; } = failure;
}

public record TranscriptTurn(string Role, string Text)
{
    public const string Tutor = "tutor";
    public const string Learner = "learner";
}

public record TopicTaskRequest
{
    public required string Skill { get; init; }

    public required string TopicTitle { get; init; }

    public required string TopicSummary { get; init; }

    public required int TopicPosition { get; init; }

    public string? RollingSummary { get; init; }

    public string? BuildGoal { get; init; }

    public string? Stage { get; init; }

    public string? Style { get; init; }

    public string? ProjectSummary { get; init; }

    public IReadOnlyList<string> EarlierTopics { get; init; } = [];
}

public record ChallengeBrief
{
    public required string Skill { get; init; }

    public required string Level { get; init; }

    public string? BuildGoal { get; init; }

    public string? ProjectSummary { get; init; }

    public string? RollingSummary { get; init; }

    public IReadOnlyList<string> CoveredTopics { get; init; } = [];

    public IReadOnlyList<string> AlreadyAsked { get; init; } = [];
}

public record ProjectSummaryRequest
{
    public required string Skill { get; init; }

    public required IReadOnlyList<string> Files { get; init; }

    public required string Manifests { get; init; }
}

public record ScaffoldRequest
{
    public required string Skill { get; init; }

    public required string BuildGoal { get; init; }

    public required string Stage { get; init; }
}

public record CheatsheetRequest
{
    public required string Skill { get; init; }

    public required string TopicTitle { get; init; }

    public required string TopicSummary { get; init; }

    public required IReadOnlyList<string> Tasks { get; init; }

    public string? RollingSummary { get; init; }
}

public record TutorTaskContext(string Description, bool Completed);

public record RoadmapBrief
{
    public required string TargetSkill { get; init; }

    public required string Stage { get; init; }

    public required string Style { get; init; }

    public string? BuildGoal { get; init; }

    public string? StartingPoint { get; init; }

    public bool HasExistingProject { get; init; }

    public bool WantsScaffold { get; init; }
}

public record QuizRequest
{
    public required string Skill { get; init; }

    public required string TopicTitle { get; init; }

    public required string TaskDescription { get; init; }

    public string? RollingSummary { get; init; }

    public IReadOnlyList<string> PreviousQuestions { get; init; } = [];
}

public record QuizGradeRequest
{
    public required string TopicTitle { get; init; }

    public required string TaskDescription { get; init; }

    public required string Question { get; init; }

    public required string Answer { get; init; }
}

public record CodeReviewRequest
{
    public required string Skill { get; init; }

    public required string TopicTitle { get; init; }

    public required string TaskDescription { get; init; }

    public required IReadOnlyList<string> FilePaths { get; init; }

    public required string Diff { get; init; }

    public string? RollingSummary { get; init; }
}

public record TutorTurnRequest
{
    public required string Skill { get; init; }

    public required string TopicTitle { get; init; }

    public required string TopicSummary { get; init; }

    public required int TopicPosition { get; init; }

    public required int TopicCount { get; init; }

    public string? RollingSummary { get; init; }

    public required IReadOnlyList<TranscriptTurn> RecentTurns { get; init; }

    public IReadOnlyList<TutorTaskContext> Tasks { get; init; } = [];

    public required string LearnerMessage { get; init; }
}
