using Microsoft.AspNetCore.Identity;

namespace Codemply.Api.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public SubscriptionTier SubscriptionTier { get; set; } = SubscriptionTier.Free;

    public string? EncryptedApiKey { get; set; }

    public LlmProvider? ApiKeyProvider { get; set; }

    public string? ApiKeyModel { get; set; }

    public Guid? ActiveApiKeyId { get; set; }

    public ICollection<UserApiKey> ApiKeys { get; set; } = [];

    public bool UseLocalLlm { get; set; }

    public LocalLlmRuntime? LocalRuntime { get; set; }

    public string? LocalBaseUrl { get; set; }

    public string? LocalModel { get; set; }

    public string? EncryptedSpeechKey { get; set; }

    public string? SpeechRegion { get; set; }

    public string? SpeechVoice { get; set; }

    public ICollection<Roadmap> Roadmaps { get; set; } = [];
}
