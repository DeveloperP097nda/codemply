namespace Codemply.Api.Entities;

public class CompanionDevice
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;

    public string? WatchedPath { get; set; }

    public DateTimeOffset PairedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastSeenAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

public class CompanionPairingCode
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Code { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RedeemedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

public class CodeSnapshot
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid RoadmapTopicId { get; set; }

    public Guid? TaskId { get; set; }

    public string Diff { get; set; } = string.Empty;

    public string FilePaths { get; set; } = string.Empty;

    public DateTimeOffset CapturedAt { get; set; } = DateTimeOffset.UtcNow;

    public string? AiReview { get; set; }

    public string? Verdict { get; set; }
}
