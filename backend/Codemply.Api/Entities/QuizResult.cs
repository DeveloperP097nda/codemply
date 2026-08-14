namespace Codemply.Api.Entities;

public class QuizResult
{
    public Guid Id { get; set; }

    public Guid TaskId { get; set; }

    public string Question { get; set; } = string.Empty;

    public string LearnerAnswer { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public string? Feedback { get; set; }

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public LearningTask Task { get; set; } = null!;
}
