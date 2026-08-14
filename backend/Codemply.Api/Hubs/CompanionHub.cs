using System.Collections.Concurrent;
using Codemply.Api.Extensions;
using Codemply.Api.Services.Companion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Codemply.Api.Hubs;

public interface IDiffRequestCoordinator
{
    Task<bool> RequestAsync(
        Guid userId, Guid topicId, Guid? taskId, string? path, TimeSpan timeout);

    void Complete(Guid userId, Guid topicId);
}

public class DiffRequestCoordinator(
    IHubContext<CompanionHub> hub, ILogger<DiffRequestCoordinator> logger) : IDiffRequestCoordinator
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<bool>> _pending = new();

    public async Task<bool> RequestAsync(
        Guid userId, Guid topicId, Guid? taskId, string? path, TimeSpan timeout)
    {
        var key = Key(userId, topicId);

        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _pending[key] = completion;

        try
        {
            await hub.Clients
                .Group(CompanionHub.GroupFor(userId))
                .SendAsync("CaptureDiff", topicId, taskId, path);

            var winner = await Task.WhenAny(completion.Task, Task.Delay(timeout));

            if (winner != completion.Task)
            {
                logger.LogInformation(
                    "No companion diff arrived for topic {TopicId} within {Timeout}s",
                    topicId, timeout.TotalSeconds);

                return false;
            }

            return true;
        }
        finally
        {
            _pending.TryRemove(key, out _);
        }
    }

    public void Complete(Guid userId, Guid topicId)
    {
        if (_pending.TryGetValue(Key(userId, topicId), out var completion))
        {
            completion.TrySetResult(true);
        }
    }

    private static string Key(Guid userId, Guid topicId) => $"{userId}:{topicId}";
}

[Authorize(AuthenticationSchemes = CompanionAuthenticationHandler.SchemeName)]
public class CompanionHub : Hub
{
    public const string Path = "/hubs/companion";

    public static string GroupFor(Guid userId) => $"companion:{userId}";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.GetUserId();

        if (userId is null)
        {
            Context.Abort();

            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(userId.Value));

        await base.OnConnectedAsync();
    }
}
