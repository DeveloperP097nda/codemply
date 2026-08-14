using System.Runtime.CompilerServices;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Codemply.Api.Hubs;

[Authorize]
public class TutorHub(ITutorService tutorService, IApiKeyResolver keyResolver) : Hub
{
    public const string Path = "/hubs/tutor";

    public async IAsyncEnumerable<TutorStreamEvent> StreamReply(
        Guid topicId,
        string message,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var userId = Context.User?.GetUserId();

        if (userId is null)
        {
            yield return new TutorStreamEvent { Error = "Your session has expired." };

            yield break;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            yield return new TutorStreamEvent { Error = "Type a message first." };

            yield break;
        }

        var resolution = await keyResolver.ResolveAsync(userId.Value, cancellationToken);

        if (resolution.State != ApiKeyState.Ok)
        {
            yield return new TutorStreamEvent
            {
                Error = resolution.State == ApiKeyState.Missing
                    ? "Add an API key in Settings before starting a session."
                    : "Your stored API key could not be read. Add it again in Settings.",
            };

            yield break;
        }

        var events = tutorService.StreamMessageAsync(
            userId.Value, topicId, resolution.Credential!, message.Trim(), cancellationToken);

        await foreach (var next in events.WithCancellation(cancellationToken))
        {
            yield return next;
        }
    }
}
