using System.Net;
using System.Security;
using System.Text;
using System.Text.Json;
using Codemply.Api.Entities;
using Microsoft.AspNetCore.Identity;

namespace Codemply.Api.Services.Speech;

public record SpeechCredential(string ApiKey, string Region, string Voice);

public record SpeechVoiceOption(string Name, string DisplayName, string Locale, string Gender);

public class SpeechException(string message, Exception? inner = null) : Exception(message, inner);

public interface ISpeechService
{
    Task<SpeechCredential?> ResolveAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<byte[]> SynthesizeAsync(
        SpeechCredential credential, string text, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SpeechVoiceOption>> ListVoicesAsync(
        SpeechCredential credential, CancellationToken cancellationToken = default);
}

public class SpeechService(
    IHttpClientFactory httpClientFactory,
    UserManager<ApplicationUser> userManager,
    IApiKeyProtector protector) : ISpeechService
{
    public const string HttpClientName = "azure-speech";

    public const string DefaultVoice = "en-US-AndrewMultilingualNeural";

    public async Task<SpeechCredential?> ResolveAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null ||
            string.IsNullOrEmpty(user.EncryptedSpeechKey) ||
            string.IsNullOrWhiteSpace(user.SpeechRegion))
        {
            return null;
        }

        var plaintext = protector.Unprotect(user.EncryptedSpeechKey);

        return plaintext is null
            ? null
            : new SpeechCredential(
                plaintext, user.SpeechRegion, user.SpeechVoice ?? DefaultVoice);
    }

    public async Task<byte[]> SynthesizeAsync(
        SpeechCredential credential,
        string text,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://{credential.Region}.tts.speech.microsoft.com/cognitiveservices/v1")
        {
            Content = new StringContent(
                BuildSsml(text, credential.Voice), Encoding.UTF8, "application/ssml+xml"),
        };

        request.Headers.Add("Ocp-Apim-Subscription-Key", credential.ApiKey);
        request.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        request.Headers.Add("User-Agent", "Codemply");

        using var response = await SendAsync(request, cancellationToken);

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SpeechVoiceOption>> ListVoicesAsync(
        SpeechCredential credential,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://{credential.Region}.tts.speech.microsoft.com/cognitiveservices/voices/list");

        request.Headers.Add("Ocp-Apim-Subscription-Key", credential.ApiKey);

        using var response = await SendAsync(request, cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            using var document = JsonDocument.Parse(body);

            return [.. document.RootElement
                .EnumerateArray()
                .Where(voice => Read(voice, "VoiceType") == "Neural")
                .Select(voice => new SpeechVoiceOption(
                    Read(voice, "ShortName") ?? string.Empty,
                    Read(voice, "DisplayName") ?? string.Empty,
                    Read(voice, "Locale") ?? string.Empty,
                    Read(voice, "Gender") ?? string.Empty))
                .Where(voice => voice.Name.Length > 0)
                .OrderBy(voice => voice.Locale)
                .ThenBy(voice => voice.DisplayName)];
        }
        catch (JsonException ex)
        {
            throw new SpeechException("Azure Speech returned an unexpected voice list.", ex);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);

        HttpResponseMessage response;

        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SpeechException(
                "Could not reach Azure Speech. Check the region on your key.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SpeechException("Azure Speech did not respond in time.", ex);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var status = response.StatusCode;

        response.Dispose();

        throw new SpeechException(status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                "Azure Speech rejected this key. Check the key and its region.",

            HttpStatusCode.NotFound =>
                "That Azure Speech region does not exist. Use a value like \"eastus\".",

            HttpStatusCode.TooManyRequests =>
                "Your Azure Speech quota is exhausted for now.",

            _ => $"Azure Speech returned {(int)status}.",
        });
    }

    private static string? Read(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string BuildSsml(string text, string voice)
    {
        var body = SecurityElement.Escape(text) ?? string.Empty;

        return $"""
                <speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis"
                       xmlns:mstts="https://www.w3.org/2001/mstts" xml:lang="en-US">
                  <voice name="{SecurityElement.Escape(voice)}">
                    <mstts:express-as style="chat">
                      <prosody rate="-4%">{body}</prosody>
                    </mstts:express-as>
                  </voice>
                </speak>
                """;
    }
}
