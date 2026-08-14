using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Contracts;

public record ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, MinLength(12), MaxLength(256)]
    public string NewPassword { get; init; } = string.Empty;
}

public record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(12), MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}

public record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}

public record AuthResponse
{
    public required string AccessToken { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required Guid UserId { get; init; }

    public required string Email { get; init; }
}

public record CurrentUserResponse
{
    public required Guid UserId { get; init; }

    public required string Email { get; init; }

    public required string SubscriptionTier { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required bool HasApiKey { get; init; }
}
