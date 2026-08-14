using System.ComponentModel.DataAnnotations;
using Codemply.Api.Entities;

namespace Codemply.Api.Contracts;

public record SetApiKeyRequest
{
    [Required, MinLength(20), MaxLength(512)]
    public string ApiKey { get; init; } = string.Empty;

    [Required]
    public LlmProvider Provider { get; init; }

    [MaxLength(128)]
    public string? Model { get; init; }
}

public record ListModelsRequest
{
    [Required]
    public LlmProvider Provider { get; init; }

    [MaxLength(512)]
    public string? ApiKey { get; init; }
}

public record LlmProviderOption
{
    public required string Provider { get; init; }

    public required string DisplayName { get; init; }

    public required string DefaultModel { get; init; }

    public required string ConsoleUrl { get; init; }

    public required bool HasFreeTier { get; init; }

    public required string Note { get; init; }
}

public record ApiKeyStatusResponse
{
    public required bool HasApiKey { get; init; }

    public string? Provider { get; init; }

    public string? Hint { get; init; }

    public string? Model { get; init; }
}
