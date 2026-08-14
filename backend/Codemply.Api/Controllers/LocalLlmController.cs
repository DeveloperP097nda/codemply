using System.ComponentModel.DataAnnotations;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Codemply.Api.Controllers;

public record LocalRuntimeOption
{
    public required string Runtime { get; init; }

    public required string DisplayName { get; init; }

    public required string DefaultBaseUrl { get; init; }

    public required string Hint { get; init; }
}

public record LocalLlmSettingsResponse
{
    public required bool UseLocalLlm { get; init; }

    public string? Runtime { get; init; }

    public string? BaseUrl { get; init; }

    public string? Model { get; init; }
}

public record SaveLocalLlmRequest
{
    [Required]
    public LocalLlmRuntime Runtime { get; init; }

    [Required, MaxLength(500)]
    public string BaseUrl { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? Model { get; init; }
}

public record ProbeLocalLlmRequest
{
    [Required]
    public LocalLlmRuntime Runtime { get; init; }

    [Required, MaxLength(500)]
    public string BaseUrl { get; init; } = string.Empty;
}

public record ToggleLocalLlmRequest
{
    public bool UseLocalLlm { get; init; }
}

[ApiController]
[Route("api/me/local-llm")]
[Authorize]
public class LocalLlmController(
    UserManager<ApplicationUser> userManager,
    ILlmClient llmClient,
    ILogger<LocalLlmController> logger) : ControllerBase
{
    [HttpGet("/api/local-runtimes")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<LocalRuntimeOption>), StatusCodes.Status200OK)]
    public IActionResult GetRuntimes() => Ok(LlmProviders.Runtimes
        .Select(runtime => new LocalRuntimeOption
        {
            Runtime = runtime.Runtime.ToString(),
            DisplayName = runtime.DisplayName,
            DefaultBaseUrl = runtime.DefaultBaseUrl,
            Hint = runtime.Hint,
        })
        .ToList());

    [HttpGet]
    [ProducesResponseType(typeof(LocalLlmSettingsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var user = await CurrentUserAsync();

        return user is null ? Unauthorized() : Ok(ToResponse(user));
    }

    [HttpPost("probe")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Probe(
        ProbeLocalLlmRequest request, CancellationToken cancellationToken)
    {
        var endpoint = LocalEndpoint.Validate(request.BaseUrl);

        if (!endpoint.Allowed)
        {
            return BadRequest(new { error = endpoint.Problem });
        }

        try
        {
            var models = await llmClient.ListModelsAsync(
                new LlmCredential(LlmProvider.Local, "local", null, endpoint.Normalised),
                cancellationToken);

            if (models.Count == 0)
            {
                return BadRequest(new
                {
                    error = "That server answered but has no models loaded. Pull or load one first."
                });
            }

            return Ok(models);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Local model probe failed for {BaseUrl}", endpoint.Normalised);

            return BadRequest(new
            {
                error = $"Could not reach {endpoint.Normalised}. Is {request.Runtime} running?"
            });
        }
    }

    [HttpPut]
    [ProducesResponseType(typeof(LocalLlmSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Save(SaveLocalLlmRequest request)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var endpoint = LocalEndpoint.Validate(request.BaseUrl);

        if (!endpoint.Allowed)
        {
            ModelState.AddModelError(nameof(request.BaseUrl), endpoint.Problem!);

            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(request.Model))
        {
            ModelState.AddModelError(nameof(request.Model), "Choose a model.");

            return ValidationProblem(ModelState);
        }

        user.LocalRuntime = request.Runtime;
        user.LocalBaseUrl = endpoint.Normalised;
        user.LocalModel = request.Model.Trim();

        await userManager.UpdateAsync(user);

        logger.LogInformation(
            "Saved {Runtime} at {BaseUrl} for learner {UserId}",
            request.Runtime, endpoint.Normalised, user.Id);

        return Ok(ToResponse(user));
    }

    [HttpPut("mode")]
    [ProducesResponseType(typeof(LocalLlmSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetMode(ToggleLocalLlmRequest request)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        if (request.UseLocalLlm &&
            (string.IsNullOrWhiteSpace(user.LocalBaseUrl) ||
             string.IsNullOrWhiteSpace(user.LocalModel)))
        {
            return BadRequest(new { error = "Set up a local model before switching to it." });
        }

        if (!request.UseLocalLlm && user.ActiveApiKeyId is null)
        {
            return BadRequest(new
            {
                error = "You have no hosted API key saved, so there is nothing to switch back to."
            });
        }

        user.UseLocalLlm = request.UseLocalLlm;

        await userManager.UpdateAsync(user);

        return Ok(ToResponse(user));
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete()
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        user.UseLocalLlm = false;
        user.LocalRuntime = null;
        user.LocalBaseUrl = null;
        user.LocalModel = null;

        await userManager.UpdateAsync(user);

        return NoContent();
    }

    private static LocalLlmSettingsResponse ToResponse(ApplicationUser user) => new()
    {
        UseLocalLlm = user.UseLocalLlm,
        Runtime = user.LocalRuntime?.ToString(),
        BaseUrl = user.LocalBaseUrl,
        Model = user.LocalModel,
    };

    private async Task<ApplicationUser?> CurrentUserAsync()
    {
        var userId = User.GetUserId();

        return userId is null ? null : await userManager.FindByIdAsync(userId.Value.ToString());
    }
}
