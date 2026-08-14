using System.Runtime.CompilerServices;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Codemply.Api.Entities;

namespace Codemply.Api.Services.Llm;

public class AnthropicChatBackend(ILogger<AnthropicChatBackend> logger) : IChatBackend
{
    public bool Handles(LlmProvider provider) => provider == LlmProvider.Anthropic;

    public async Task<string> CompleteAsync(
        LlmCredential credential, ChatRequest request, CancellationToken cancellationToken)
    {
        var client = new AnthropicClient { ApiKey = credential.ApiKey };

        var parameters = BuildParameters(request);

        Message response;

        try
        {
            response = await client.Messages.Create(parameters, cancellationToken);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new LlmException(LlmFailure.InvalidApiKey,
                "Anthropic rejected this API key.", ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new LlmException(LlmFailure.RateLimited,
                "Anthropic rate-limited this key.", ex);
        }
        catch (AnthropicBadRequestException ex)
        {
            throw new LlmException(LlmFailure.ProviderRejected, ExtractProviderMessage(ex), ex);
        }
        catch (AnthropicApiException ex)
        {
            throw new LlmException(LlmFailure.Unavailable,
                "Anthropic could not complete the request.", ex);
        }

        if (response.StopReason == "refusal")
        {
            logger.LogWarning("Anthropic declined the request: {Category}",
                response.StopDetails?.Category);

            throw new LlmException(LlmFailure.Refused, "The model declined this request.");
        }

        var text = string.Join("\n", response.Content
            .Select(block => block.Value)
            .OfType<TextBlock>()
            .Select(block => block.Text));

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new LlmException(LlmFailure.InvalidResponse, "Anthropic returned no content.");
        }

        return text;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        LlmCredential credential,
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var client = new AnthropicClient { ApiKey = credential.ApiKey };

        var parameters = BuildParameters(request);

        var events = client.Messages.CreateStreaming(parameters, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        try
        {
            while (true)
            {
                bool moved;

                try
                {
                    moved = await events.MoveNextAsync();
                }
                catch (AnthropicUnauthorizedException ex)
                {
                    throw new LlmException(LlmFailure.InvalidApiKey,
                        "Anthropic rejected this API key.", ex);
                }
                catch (AnthropicRateLimitException ex)
                {
                    throw new LlmException(LlmFailure.RateLimited,
                        "Anthropic rate-limited this key.", ex);
                }
                catch (AnthropicBadRequestException ex)
                {
                    throw new LlmException(
                        LlmFailure.ProviderRejected, ExtractProviderMessage(ex), ex);
                }
                catch (AnthropicApiException ex)
                {
                    throw new LlmException(LlmFailure.Unavailable,
                        "Anthropic could not complete the request.", ex);
                }

                if (!moved)
                {
                    yield break;
                }

                if (events.Current.TryPickContentBlockDelta(out var block) &&
                    block.Delta.TryPickText(out var text) &&
                    !string.IsNullOrEmpty(text.Text))
                {
                    yield return text.Text;
                }
            }
        }
        finally
        {
            await events.DisposeAsync();
        }
    }

    public async Task<IReadOnlyList<string>> ListModelsAsync(
        LlmCredential credential, CancellationToken cancellationToken)
    {
        var client = new AnthropicClient { ApiKey = credential.ApiKey };

        try
        {
            var page = await client.Models.List(cancellationToken: cancellationToken);

            return [.. page.Items.Select(model => model.ID).Order()];
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new LlmException(LlmFailure.InvalidApiKey, "Anthropic rejected this API key.", ex);
        }
        catch (AnthropicApiException ex)
        {
            throw new LlmException(LlmFailure.Unavailable, "Could not list Anthropic models.", ex);
        }
    }

    private static MessageCreateParams BuildParameters(ChatRequest request)
    {
        var outputConfig = request.JsonSchema is null

            ? new OutputConfig { Effort = Effort.Medium }
            : new OutputConfig
            {
                Effort = Effort.High,
                Format = new JsonOutputFormat
                {
                    Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                        request.JsonSchema)!,
                },
            };

        return new MessageCreateParams
        {
            Model = request.Model,
            MaxTokens = request.MaxTokens,
            System = request.SystemPrompt,
            Thinking = new ThinkingConfigAdaptive(),
            OutputConfig = outputConfig,
            Messages = [.. request.Messages.Select(message => new MessageParam
            {
                Role = message.Role == ChatRole.User ? Role.User : Role.Assistant,
                Content = message.Text,
            })],
        };
    }

    private static string ExtractProviderMessage(Exception exception)
    {
        const string fallback = "Anthropic rejected the request.";

        var raw = exception.Message;
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');

        if (start < 0 || end <= start)
        {
            return fallback;
        }

        try
        {
            using var document = JsonDocument.Parse(raw[start..(end + 1)]);

            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? fallback;
            }
        }
        catch (JsonException)
        {
        }

        return fallback;
    }
}
