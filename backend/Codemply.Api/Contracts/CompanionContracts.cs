using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Contracts;

public record PairingCodeResponse
{
    public required string Code { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}

public record RedeemPairingRequest
{
    [Required, MinLength(6), MaxLength(16)]
    public string Code { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? DeviceName { get; init; }
}

public record RedeemPairingResponse
{
    public required Guid DeviceId { get; init; }

    public required string Token { get; init; }

    public required string DeviceName { get; init; }
}

public record CompanionDeviceResponse
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public string? WatchedPath { get; init; }

    public required DateTimeOffset PairedAt { get; init; }

    public DateTimeOffset? LastSeenAt { get; init; }

    public required bool Online { get; init; }
}

public record SubmitDiffRequest
{
    [Required]
    public Guid RoadmapTopicId { get; init; }

    public Guid? TaskId { get; init; }

    [Required, MinLength(1), MaxLength(200000)]
    public string Diff { get; init; } = string.Empty;

    public IReadOnlyList<string> FilePaths { get; init; } = [];

    [MaxLength(1000)]
    public string? WatchedPath { get; init; }
}

public record SubmitScanRequest
{
    [Required]
    public Guid RoadmapId { get; init; }

    public IReadOnlyList<string> Files { get; init; } = [];

    [MaxLength(60000)]
    public string Manifests { get; init; } = string.Empty;

    public bool LooksEmpty { get; init; }
}

public record ScaffoldResultRequest
{
    [Required]
    public Guid RoadmapId { get; init; }

    public IReadOnlyList<string> Written { get; init; } = [];
}

public record ProjectStateResponse
{
    public required Guid RoadmapId { get; init; }

    public string? ProjectPath { get; init; }

    public required string ProjectMode { get; init; }

    public string? ProjectSummary { get; init; }

    public DateTimeOffset? SummarisedAt { get; init; }

    public required bool CompanionOnline { get; init; }
}

public record ScaffoldResponse
{
    public required string Summary { get; init; }

    public required string RunCommand { get; init; }

    public required IReadOnlyList<string> Files { get; init; }
}

public record SetProjectPathRequest
{
    [Required, MaxLength(1000)]
    public string Path { get; init; } = string.Empty;
}

public record CodeSnapshotResponse
{
    public required Guid Id { get; init; }

    public required Guid RoadmapTopicId { get; init; }

    public Guid? TaskId { get; init; }

    public required IReadOnlyList<string> FilePaths { get; init; }

    public required string Diff { get; init; }

    public required DateTimeOffset CapturedAt { get; init; }

    public string? AiReview { get; init; }

    public string? Verdict { get; init; }
}

public record ReviewTaskRequest
{
    public Guid? SnapshotId { get; init; }
}

public record CodeReviewResponse
{
    public required string Verdict { get; init; }

    public required string Feedback { get; init; }

    public string? VerificationQuestion { get; init; }

    public required string TaskStatus { get; init; }
}
