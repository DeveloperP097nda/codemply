using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Contracts;

public record SetSpeechKeyRequest
{
    [Required, MinLength(20), MaxLength(512)]
    public string ApiKey { get; init; } = string.Empty;

    [Required, MaxLength(64)]
    public string Region { get; init; } = string.Empty;

    [MaxLength(128)]
    public string? Voice { get; init; }
}

public record SetSpeechVoiceRequest
{
    [Required, MaxLength(128)]
    public string Voice { get; init; } = string.Empty;
}

public record SpeechKeyStatusResponse
{
    public required bool HasSpeechKey { get; init; }

    public string? Hint { get; init; }

    public string? Region { get; init; }

    public string? Voice { get; init; }
}

public record SpeechVoiceResponse
{
    public required string Name { get; init; }

    public required string DisplayName { get; init; }

    public required string Locale { get; init; }

    public required string Gender { get; init; }
}

public record NarrateRequest
{
    [Required, MinLength(1), MaxLength(20000)]
    public string Text { get; init; } = string.Empty;
}

public record NarrateResponse
{
    public required string Script { get; init; }
}

public record SynthesizeRequest
{
    [Required, MinLength(1), MaxLength(20000)]
    public string Text { get; init; } = string.Empty;
}
