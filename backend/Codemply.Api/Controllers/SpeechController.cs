using Codemply.Api.Contracts;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Codemply.Api.Services.Speech;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class SpeechController(
    ISpeechService speech,
    IApiKeyProtector protector,
    UserManager<ApplicationUser> userManager,
    ILogger<SpeechController> logger) : ControllerBase
{
    [HttpGet("me/speech-key")]
    [ProducesResponseType(typeof(SpeechKeyStatusResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetKey()
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(user.EncryptedSpeechKey))
        {
            return Ok(new SpeechKeyStatusResponse { HasSpeechKey = false });
        }

        var plaintext = protector.Unprotect(user.EncryptedSpeechKey);

        return Ok(plaintext is null
            ? new SpeechKeyStatusResponse { HasSpeechKey = false }
            : new SpeechKeyStatusResponse
            {
                HasSpeechKey = true,
                Hint = protector.Mask(plaintext),
                Region = user.SpeechRegion,
                Voice = user.SpeechVoice ?? SpeechService.DefaultVoice,
            });
    }

    [HttpPut("me/speech-key")]
    [ProducesResponseType(typeof(SpeechKeyStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetKey(
        SetSpeechKeyRequest request, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var apiKey = request.ApiKey.Trim();
        var region = request.Region.Trim().ToLowerInvariant();
        var voice = string.IsNullOrWhiteSpace(request.Voice)
            ? SpeechService.DefaultVoice
            : request.Voice.Trim();

        try
        {
            await speech.ListVoicesAsync(
                new SpeechCredential(apiKey, region, voice), cancellationToken);
        }
        catch (SpeechException ex)
        {
            ModelState.AddModelError(nameof(request.ApiKey), ex.Message);

            return ValidationProblem(ModelState);
        }

        user.EncryptedSpeechKey = protector.Protect(apiKey);
        user.SpeechRegion = region;
        user.SpeechVoice = voice;

        await userManager.UpdateAsync(user);

        logger.LogInformation("Stored Azure Speech key for learner {UserId}", user.Id);

        return Ok(new SpeechKeyStatusResponse
        {
            HasSpeechKey = true,
            Hint = protector.Mask(apiKey),
            Region = region,
            Voice = voice,
        });
    }

    [HttpPut("me/speech-key/voice")]
    [ProducesResponseType(typeof(SpeechKeyStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetVoice(SetSpeechVoiceRequest request)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrEmpty(user.EncryptedSpeechKey))
        {
            return BadRequest(new { error = "Add an Azure Speech key first." });
        }

        user.SpeechVoice = request.Voice.Trim();

        await userManager.UpdateAsync(user);

        var plaintext = protector.Unprotect(user.EncryptedSpeechKey);

        return Ok(new SpeechKeyStatusResponse
        {
            HasSpeechKey = true,
            Hint = plaintext is null ? null : protector.Mask(plaintext),
            Region = user.SpeechRegion,
            Voice = user.SpeechVoice,
        });
    }

    [HttpDelete("me/speech-key")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteKey()
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        user.EncryptedSpeechKey = null;
        user.SpeechRegion = null;
        user.SpeechVoice = null;

        await userManager.UpdateAsync(user);

        return NoContent();
    }

    [HttpGet("speech/voices")]
    [ProducesResponseType(typeof(IReadOnlyList<SpeechVoiceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetVoices(CancellationToken cancellationToken)
    {
        var (credential, problem) = await ResolveAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        try
        {
            var voices = await speech.ListVoicesAsync(credential!, cancellationToken);

            return Ok(voices.Select(voice => new SpeechVoiceResponse
            {
                Name = voice.Name,
                DisplayName = voice.DisplayName,
                Locale = voice.Locale,
                Gender = voice.Gender,
            }).ToList());
        }
        catch (SpeechException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("speech/narrate")]
    [ProducesResponseType(typeof(NarrateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Narrate(
        NarrateRequest request,
        [FromServices] IApiKeyResolver keyResolver,
        [FromServices] ILlmClient llmClient,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var resolution = await keyResolver.ResolveAsync(userId.Value, cancellationToken);

        if (resolution.State != ApiKeyState.Ok)
        {
            return BadRequest(new { error = "Add an API key before using voice." });
        }

        try
        {
            var script = await llmClient.NarrateAsync(
                resolution.Credential!, request.Text, cancellationToken);

            return Ok(new NarrateResponse { Script = script.Trim() });
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Narration failed for learner {UserId}", userId);

            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("speech/synthesize")]
    [Produces("audio/mpeg")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Synthesize(
        SynthesizeRequest request, CancellationToken cancellationToken)
    {
        var (credential, problem) = await ResolveAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        try
        {
            var audio = await speech.SynthesizeAsync(credential!, request.Text, cancellationToken);

            return File(audio, "audio/mpeg");
        }
        catch (SpeechException ex)
        {
            logger.LogWarning(ex, "Speech synthesis failed");

            return BadRequest(new { error = ex.Message });
        }
    }

    private async Task<(SpeechCredential? Credential, IActionResult? Problem)> ResolveAsync(
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return (null, Unauthorized());
        }

        var credential = await speech.ResolveAsync(userId.Value, cancellationToken);

        return credential is null
            ? (null, BadRequest(new
            {
                error = "No Azure Speech key on file. Add one in Settings for the better voice."
            }))
            : (credential, null);
    }

    private async Task<ApplicationUser?> CurrentUserAsync()
    {
        var userId = User.GetUserId();

        return userId is null ? null : await userManager.FindByIdAsync(userId.Value.ToString());
    }
}
