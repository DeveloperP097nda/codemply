using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services;

public enum ApiKeyState
{
    Ok,

    Missing,

    Unreadable
}

public record ApiKeyResolution(ApiKeyState State, LlmCredential? Credential);

public interface IApiKeyResolver
{
    Task<ApiKeyResolution> ResolveAsync(Guid userId, CancellationToken cancellationToken = default);
}

public class ApiKeyResolver(
    UserManager<ApplicationUser> userManager,
    CodemplyDbContext dbContext,
    IApiKeyProtector protector) : IApiKeyResolver
{
    public async Task<ApiKeyResolution> ResolveAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return new ApiKeyResolution(ApiKeyState.Missing, null);
        }

        if (user.UseLocalLlm)
        {
            var endpoint = LocalEndpoint.Validate(user.LocalBaseUrl);

            return endpoint.Allowed && !string.IsNullOrWhiteSpace(user.LocalModel)
                ? new ApiKeyResolution(
                    ApiKeyState.Ok,
                    new LlmCredential(
                        LlmProvider.Local, "local", user.LocalModel, endpoint.Normalised))
                : new ApiKeyResolution(ApiKeyState.Missing, null);
        }

        var key = await dbContext.UserApiKeys
            .AsNoTracking()
            .Where(entry => entry.UserId == userId)
            .OrderByDescending(entry => entry.Id == user.ActiveApiKeyId)
            .ThenByDescending(entry => entry.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (key is null)
        {
            return new ApiKeyResolution(ApiKeyState.Missing, null);
        }

        var plaintext = protector.Unprotect(key.EncryptedKey);

        return plaintext is null
            ? new ApiKeyResolution(ApiKeyState.Unreadable, null)
            : new ApiKeyResolution(
                ApiKeyState.Ok, new LlmCredential(key.Provider, plaintext, key.Model));
    }
}
