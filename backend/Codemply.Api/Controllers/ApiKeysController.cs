using System.ComponentModel.DataAnnotations;
using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

public record ApiKeyResponse
{
    public required Guid Id { get; init; }

    public required string Provider { get; init; }

    public required string Label { get; init; }

    public required string Hint { get; init; }

    public string? Model { get; init; }

    public required bool IsActive { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}

public record AddApiKeyRequest
{
    [Required]
    public LlmProvider Provider { get; init; }

    [Required, MinLength(20), MaxLength(512)]
    public string ApiKey { get; init; } = string.Empty;

    [MaxLength(80)]
    public string? Label { get; init; }

    [MaxLength(200)]
    public string? Model { get; init; }
}

public record EditApiKeyRequest
{
    [MaxLength(80)]
    public string? Label { get; init; }

    [MaxLength(512)]
    public string? ApiKey { get; init; }

    [MaxLength(200)]
    public string? Model { get; init; }
}

[ApiController]
[Route("api/me/api-keys")]
[Authorize]
public class ApiKeysController(
    UserManager<ApplicationUser> userManager,
    CodemplyDbContext dbContext,
    IApiKeyProtector protector,
    ILlmClient llmClient,
    ILogger<ApiKeysController> logger) : ControllerBase
{
    [HttpGet("/api/llm-providers")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<LlmProviderOption>), StatusCodes.Status200OK)]
    public IActionResult GetProviders() => Ok(LlmProviders.All
        .Select(profile => new LlmProviderOption
        {
            Provider = profile.Provider.ToString(),
            DisplayName = profile.DisplayName,
            DefaultModel = profile.DefaultModel,
            ConsoleUrl = profile.ConsoleUrl,
            HasFreeTier = profile.Provider is LlmProvider.Gemini or LlmProvider.Groq,
            Note = profile.Provider switch
            {
                LlmProvider.Gemini => "Free tier available. Best quality of the free options.",
                LlmProvider.Groq => "Free tier available. Very fast, runs open models.",
                LlmProvider.Anthropic =>
                    "Paid API credits required — a Claude Pro or Max subscription does not include API access.",
                _ => "Paid API credits required.",
            },
        })
        .OrderByDescending(option => option.HasFreeTier)
        .ToList());

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ApiKeyResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var keys = await dbContext.UserApiKeys
            .AsNoTracking()
            .Where(key => key.UserId == user.Id)
            .OrderByDescending(key => key.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(keys.Select(key => ToResponse(key, user.ActiveApiKeyId)).ToList());
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiKeyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Add(AddApiKeyRequest request, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        if (request.Provider == LlmProvider.Local)
        {
            ModelState.AddModelError(nameof(request.Provider),
                "Local models are set up under \"Run models on your machine\".");

            return ValidationProblem(ModelState);
        }

        var model = Normalise(request.Model);

        if (model is not null && model.Any(char.IsWhiteSpace))
        {
            ModelState.AddModelError(nameof(request.Model),
                "Model ids have no spaces. Pick one from the list.");

            return ValidationProblem(ModelState);
        }

        var apiKey = request.ApiKey.Trim();

        var count = await dbContext.UserApiKeys
            .CountAsync(key => key.UserId == user.Id && key.Provider == request.Provider,
                cancellationToken);

        var entry = new UserApiKey
        {
            UserId = user.Id,
            Provider = request.Provider,
            Label = Normalise(request.Label)
                    ?? DefaultLabel(request.Provider, count),
            EncryptedKey = protector.Protect(apiKey),
            Hint = protector.Mask(apiKey),
            Model = model,
        };

        dbContext.UserApiKeys.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (user.ActiveApiKeyId is null)
        {
            user.ActiveApiKeyId = entry.Id;
            await userManager.UpdateAsync(user);
        }

        logger.LogInformation(
            "Added a {Provider} key for learner {UserId}", request.Provider, user.Id);

        return Ok(ToResponse(entry, user.ActiveApiKeyId));
    }

    [HttpPut("{keyId:guid}")]
    [ProducesResponseType(typeof(ApiKeyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Edit(
        Guid keyId, EditApiKeyRequest request, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var entry = await dbContext.UserApiKeys.FirstOrDefaultAsync(
            key => key.Id == keyId && key.UserId == user.Id, cancellationToken);

        if (entry is null)
        {
            return NotFound();
        }

        var label = Normalise(request.Label);
        var model = Normalise(request.Model);
        var apiKey = Normalise(request.ApiKey);

        if (model is not null && model.Any(char.IsWhiteSpace))
        {
            ModelState.AddModelError(nameof(request.Model), "Model ids have no spaces.");

            return ValidationProblem(ModelState);
        }

        if (apiKey is not null && apiKey.Length < 20)
        {
            ModelState.AddModelError(nameof(request.ApiKey), "That key looks too short.");

            return ValidationProblem(ModelState);
        }

        if (label is not null) entry.Label = label;
        if (model is not null) entry.Model = model;

        if (apiKey is not null)
        {
            entry.EncryptedKey = protector.Protect(apiKey);
            entry.Hint = protector.Mask(apiKey);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(entry, user.ActiveApiKeyId));
    }

    [HttpPut("{keyId:guid}/activate")]
    [ProducesResponseType(typeof(ApiKeyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid keyId, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var entry = await dbContext.UserApiKeys.AsNoTracking().FirstOrDefaultAsync(
            key => key.Id == keyId && key.UserId == user.Id, cancellationToken);

        if (entry is null)
        {
            return NotFound();
        }

        user.ActiveApiKeyId = entry.Id;
        user.UseLocalLlm = false;

        await userManager.UpdateAsync(user);

        return Ok(ToResponse(entry, user.ActiveApiKeyId));
    }

    [HttpDelete("{keyId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid keyId, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync();

        if (user is null)
        {
            return Unauthorized();
        }

        var removed = await dbContext.UserApiKeys
            .Where(key => key.Id == keyId && key.UserId == user.Id)
            .ExecuteDeleteAsync(cancellationToken);

        if (removed == 0)
        {
            return NotFound();
        }

        if (user.ActiveApiKeyId == keyId)
        {
            user.ActiveApiKeyId = await dbContext.UserApiKeys
                .Where(key => key.UserId == user.Id)
                .OrderByDescending(key => key.CreatedAt)
                .Select(key => (Guid?)key.Id)
                .FirstOrDefaultAsync(cancellationToken);

            await userManager.UpdateAsync(user);
        }

        return NoContent();
    }

    [HttpPost("/api/me/models")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListModels(
        ListModelsRequest request,
        [FromServices] IApiKeyResolver keyResolver,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var candidate = request.ApiKey?.Trim();
        LlmCredential credential;

        if (!string.IsNullOrEmpty(candidate))
        {
            credential = new LlmCredential(request.Provider, candidate);
        }
        else
        {
            var resolution = await keyResolver.ResolveAsync(userId.Value, cancellationToken);

            if (resolution.State != ApiKeyState.Ok ||
                resolution.Credential!.Provider != request.Provider)
            {
                return BadRequest(new
                {
                    error = $"Paste a {LlmProviders.For(request.Provider).DisplayName} key first, "
                        + "then fetch its models.",
                });
            }

            credential = resolution.Credential;
        }

        try
        {
            return Ok(await llmClient.ListModelsAsync(credential, cancellationToken));
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Could not list {Provider} models", request.Provider);

            return BadRequest(new { error = ex.Message });
        }
    }

    private static string DefaultLabel(LlmProvider provider, int existing) =>
        existing == 0
            ? LlmProviders.For(provider).DisplayName
            : $"{LlmProviders.For(provider).DisplayName} {existing + 1}";

    private static string? Normalise(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ApiKeyResponse ToResponse(UserApiKey key, Guid? activeId) => new()
    {
        Id = key.Id,
        Provider = key.Provider.ToString(),
        Label = key.Label,
        Hint = key.Hint,
        Model = key.Model ?? LlmProviders.For(key.Provider).DefaultModel,
        IsActive = key.Id == activeId,
        CreatedAt = key.CreatedAt,
    };

    private async Task<ApplicationUser?> CurrentUserAsync()
    {
        var userId = User.GetUserId();

        return userId is null ? null : await userManager.FindByIdAsync(userId.Value.ToString());
    }
}
