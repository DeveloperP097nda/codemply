using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Mvc;

namespace Codemply.Api.Controllers;

public abstract class LlmControllerBase(IApiKeyResolver keyResolver) : ControllerBase
{
    protected IApiKeyResolver KeyResolver { get; } = keyResolver;

    protected async Task<(LlmCredential? Credential, IActionResult? Problem)> ResolveCredentialAsync(
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return (null, Unauthorized());
        }

        var resolution = await KeyResolver.ResolveAsync(userId.Value, cancellationToken);

        return resolution.State switch
        {
            ApiKeyState.Ok => (resolution.Credential, null),

            ApiKeyState.Missing => (null, BadRequest(new
            {
                error = "No API key on file. Add one in Settings before using the tutor."
            })),

            ApiKeyState.Unreadable => (null, BadRequest(new
            {
                error = "Your stored API key could not be read. Please enter it again."
            })),

            _ => (null, StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "Could not resolve an API key."
            }))
        };
    }

    protected IActionResult MapLlmFailure(LlmException exception) => exception.Failure switch
    {
        LlmFailure.InvalidApiKey => BadRequest(new
        {
            error = "The provider rejected your API key. Please check it and enter it again."
        }),

        LlmFailure.RateLimited => StatusCode(StatusCodes.Status429TooManyRequests, new
        {
            error = "Your provider account is rate-limited right now. Try again shortly."
        }),

        LlmFailure.ProviderRejected => BadRequest(new { error = exception.Message }),

        LlmFailure.Refused => UnprocessableEntity(new
        {
            error = "The model declined this request. Try rephrasing what you want to learn."
        }),

        LlmFailure.InvalidResponse => StatusCode(StatusCodes.Status502BadGateway, new
        {
            error = "The model returned an unusable response. Please try again."
        }),

        _ => StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            error = "The model provider is unavailable. Please try again shortly."
        })
    };
}
