using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Codemply.Api.Entities;

namespace Codemply.Api.Services.Llm;

public class OpenAiCompatibleChatBackend(
    IHttpClientFactory httpClientFactory,
    ILogger<OpenAiCompatibleChatBackend> logger) : IChatBackend
{
    public const string HttpClientName = "llm-openai-compatible";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public bool Handles(LlmProvider provider) => LlmProviders.UsesOpenAiWireFormat(provider);

    public async Task<string> CompleteAsync(
        LlmCredential credential, ChatRequest request, CancellationToken cancellationToken)
    {
        var profile = LlmProviders.For(credential.Provider);

        using var httpRequest = BuildRequest(profile, credential, request, streaming: false);

        var client = httpClientFactory.CreateClient(HttpClientName);

        HttpResponseMessage response;

        try
        {
            response = await client.SendAsync(httpRequest, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LlmException(LlmFailure.Unavailable,
                $"Could not reach {profile.DisplayName}.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmException(LlmFailure.Unavailable,
                $"{profile.DisplayName} did not respond in time.", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw MapFailure(response.StatusCode, body, profile, response);
            }

            return ExtractContent(body, profile);
        }
    }

    public async IAsyncEnumerable<string> StreamAsync(
        LlmCredential credential,
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var profile = LlmProviders.For(credential.Provider);

        using var httpRequest = BuildRequest(profile, credential, request, streaming: true);

        var client = httpClientFactory.CreateClient(HttpClientName);

        HttpResponseMessage response;

        try
        {
            response = await client.SendAsync(
                httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LlmException(LlmFailure.Unavailable,
                $"Could not reach {profile.DisplayName}.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmException(LlmFailure.Unavailable,
                $"{profile.DisplayName} did not respond in time.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw MapFailure(
                    response.StatusCode,
                    await response.Content.ReadAsStringAsync(cancellationToken),
                    profile,
                    response);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                if (!line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var data = line["data:".Length..].Trim();

                if (data.Length == 0 || data == "[DONE]")
                {
                    if (data == "[DONE]")
                    {
                        yield break;
                    }

                    continue;
                }

                var chunk = ExtractDelta(data);

                if (!string.IsNullOrEmpty(chunk))
                {
                    yield return chunk;
                }
            }
        }
    }

    public async Task<IReadOnlyList<string>> ListModelsAsync(
        LlmCredential credential, CancellationToken cancellationToken)
    {
        var profile = LlmProviders.For(credential.Provider);

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Get, $"{BaseUrlFor(profile, credential)}/models");

        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential.ApiKey);

        var client = httpClientFactory.CreateClient(HttpClientName);

        HttpResponseMessage response;

        try
        {
            response = await client.SendAsync(httpRequest, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new LlmException(LlmFailure.Unavailable,
                $"Could not reach {profile.DisplayName}.", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw MapFailure(response.StatusCode, body, profile, response);
            }

            try
            {
                using var document = JsonDocument.Parse(body);

                return [.. document.RootElement
                    .GetProperty("data")
                    .EnumerateArray()
                    .Select(item => item.TryGetProperty("id", out var id) ? id.GetString() : null)
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Select(id => id!.StartsWith("models/", StringComparison.Ordinal)
                        ? id["models/".Length..]
                        : id)
                    .Distinct()
                    .Order()];
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException
                                           or InvalidOperationException)
            {
                throw new LlmException(LlmFailure.InvalidResponse,
                    $"{profile.DisplayName} returned an unexpected model list.", ex);
            }
        }
    }

    private static HttpRequestMessage BuildRequest(
        LlmProviderProfile profile,
        LlmCredential credential,
        ChatRequest request,
        bool streaming)
    {
        var messages = new List<object>
        {
            new { role = "system", content = request.SystemPrompt },
        };

        messages.AddRange(request.Messages.Select(message => new
        {
            role = message.Role == ChatRole.User ? "user" : "assistant",
            content = message.Text,
        }));

        var payload = new Dictionary<string, object?>
        {
            ["model"] = request.Model,
            ["messages"] = messages,
            ["max_tokens"] = request.MaxTokens,
        };

        if (streaming)
        {
            payload["stream"] = true;
        }

        if (request.JsonSchema is not null && profile.EnforcesJsonSchema)
        {
            payload["response_format"] = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "codemply_response",
                    strict = true,
                    schema = JsonSerializer.Deserialize<JsonElement>(request.JsonSchema),
                },
            };
        }

        var httpRequest = new HttpRequestMessage(
            HttpMethod.Post, $"{BaseUrlFor(profile, credential)}/chat/completions")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload, SerializerOptions),
                Encoding.UTF8,
                "application/json"),
        };

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", credential.ApiKey);

        return httpRequest;
    }

    private static string BaseUrlFor(LlmProviderProfile profile, LlmCredential credential) =>
        (credential.BaseUrl ?? profile.BaseUrl
            ?? throw new LlmException(LlmFailure.Unavailable,
                $"No endpoint is configured for {profile.DisplayName}."))
        .TrimEnd('/');

    private static string? ExtractDelta(string data)
    {
        try
        {
            using var document = JsonDocument.Parse(data);

            if (!document.RootElement.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0)
            {
                return null;
            }

            return choices[0].TryGetProperty("delta", out var delta) &&
                   delta.TryGetProperty("content", out var content) &&
                   content.ValueKind == JsonValueKind.String
                ? content.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private LlmException MapFailure(
        HttpStatusCode status,
        string body,
        LlmProviderProfile profile,
        HttpResponseMessage response)
    {
        var providerMessage = ReadErrorMessage(body);

        logger.LogWarning("{Provider} returned {Status}: {Message}",
            profile.DisplayName, (int)status, providerMessage ?? "(no message)");

        if (status == HttpStatusCode.RequestEntityTooLarge)
        {
            return new LlmException(LlmFailure.RateLimited, DescribeQuota(profile, response));
        }

        return status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new LlmException(
                LlmFailure.InvalidApiKey,
                providerMessage ?? $"{profile.DisplayName} rejected this API key."),

            HttpStatusCode.TooManyRequests => new LlmException(
                LlmFailure.RateLimited, DescribeQuota(profile, response)),

            >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => new LlmException(
                LlmFailure.ProviderRejected,
                providerMessage ?? $"{profile.DisplayName} rejected the request."),

            _ => new LlmException(LlmFailure.Unavailable,
                $"{profile.DisplayName} is unavailable right now."),
        };
    }

    private static string DescribeQuota(
        LlmProviderProfile profile, HttpResponseMessage response)
    {
        var tokenLimit = Header(response, "x-ratelimit-limit-tokens");
        var remaining = Header(response, "x-ratelimit-remaining-tokens");
        var resets = Header(response, "x-ratelimit-reset-tokens");

        if (tokenLimit is null)
        {
            return $"{profile.DisplayName} rate-limited this key. Wait a moment and try again.";
        }

        var window = resets is null ? "shortly" : $"in {resets}";

        return $"You have used this minute's tokens on {profile.DisplayName}. Your plan allows "
            + $"{tokenLimit} tokens per minute and {remaining ?? "0"} are left; it resets {window}. "
            + "A smaller model, or a paid tier, will lift this.";
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static string? ReadErrorMessage(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);

            return ReadMessage(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string? ReadMessage(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),

        JsonValueKind.Array => element.EnumerateArray()
            .Select(ReadMessage)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)),

        JsonValueKind.Object =>
            (element.TryGetProperty("error", out var error) ? ReadMessage(error) : null)
            ?? (element.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String
                ? message.GetString()
                : null),

        _ => null,
    };

    private static string ExtractContent(string body, LlmProviderProfile profile)
    {
        try
        {
            using var document = JsonDocument.Parse(body);

            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new LlmException(LlmFailure.InvalidResponse,
                    $"{profile.DisplayName} returned an empty reply.");
            }

            return content;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException
                                       or InvalidOperationException)
        {
            throw new LlmException(LlmFailure.InvalidResponse,
                $"{profile.DisplayName} returned a response in an unexpected shape.", ex);
        }
    }
}
