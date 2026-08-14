using Codemply.Api.Entities;

namespace Codemply.Api.Services.Llm;

public enum ChatRole
{
    User,
    Assistant
}

public record ChatMessage(ChatRole Role, string Text);

public record ChatRequest
{
    public required string Model { get; init; }

    public required string SystemPrompt { get; init; }

    public required IReadOnlyList<ChatMessage> Messages { get; init; }

    public required int MaxTokens { get; init; }

    public string? JsonSchema { get; init; }
}

public interface IChatBackend
{
    bool Handles(LlmProvider provider);

    Task<string> CompleteAsync(
        LlmCredential credential, ChatRequest request, CancellationToken cancellationToken);

    IAsyncEnumerable<string> StreamAsync(
        LlmCredential credential, ChatRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ListModelsAsync(
        LlmCredential credential, CancellationToken cancellationToken);
}
