namespace Codemply.Api.Entities;

public class UserApiKey
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public LlmProvider Provider { get; set; }

    public string Label { get; set; } = string.Empty;

    public string EncryptedKey { get; set; } = string.Empty;

    public string Hint { get; set; } = string.Empty;

    public string? Model { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
