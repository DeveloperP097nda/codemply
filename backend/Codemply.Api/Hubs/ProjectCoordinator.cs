using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Codemply.Api.Hubs;

public interface IProjectCoordinator
{
    Task<bool> RequestScanAsync(Guid userId, Guid roadmapId, string path, TimeSpan timeout);

    void CompleteScan(Guid userId, Guid roadmapId);

    Task<IReadOnlyList<string>?> WriteScaffoldAsync(
        Guid userId,
        Guid roadmapId,
        string path,
        IReadOnlyDictionary<string, string> files,
        TimeSpan timeout);

    void CompleteScaffold(Guid userId, Guid roadmapId, IReadOnlyList<string> written);

    Task AnchorAsync(Guid userId, Guid roadmapId, string path);
}

public class ProjectCoordinator(
    IHubContext<CompanionHub> hub, ILogger<ProjectCoordinator> logger) : IProjectCoordinator
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<bool>> _scans = new();

    private readonly ConcurrentDictionary<string, TaskCompletionSource<IReadOnlyList<string>>>
        _scaffolds = new();

    public async Task<bool> RequestScanAsync(
        Guid userId, Guid roadmapId, string path, TimeSpan timeout)
    {
        var key = Key(userId, roadmapId);

        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _scans[key] = completion;

        try
        {
            await hub.Clients
                .Group(CompanionHub.GroupFor(userId))
                .SendAsync("ScanProject", roadmapId, path);

            return await Task.WhenAny(completion.Task, Task.Delay(timeout)) == completion.Task;
        }
        finally
        {
            _scans.TryRemove(key, out _);
        }
    }

    public void CompleteScan(Guid userId, Guid roadmapId)
    {
        if (_scans.TryGetValue(Key(userId, roadmapId), out var completion))
        {
            completion.TrySetResult(true);
        }
    }

    public async Task<IReadOnlyList<string>?> WriteScaffoldAsync(
        Guid userId,
        Guid roadmapId,
        string path,
        IReadOnlyDictionary<string, string> files,
        TimeSpan timeout)
    {
        var key = Key(userId, roadmapId);

        var completion = new TaskCompletionSource<IReadOnlyList<string>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _scaffolds[key] = completion;

        try
        {
            await hub.Clients
                .Group(CompanionHub.GroupFor(userId))
                .SendAsync("ScaffoldProject", roadmapId, path, files);

            return await Task.WhenAny(completion.Task, Task.Delay(timeout)) == completion.Task
                ? completion.Task.Result
                : null;
        }
        finally
        {
            _scaffolds.TryRemove(key, out _);
        }
    }

    public void CompleteScaffold(Guid userId, Guid roadmapId, IReadOnlyList<string> written)
    {
        if (_scaffolds.TryGetValue(Key(userId, roadmapId), out var completion))
        {
            completion.TrySetResult(written);
        }
    }

    public async Task AnchorAsync(Guid userId, Guid roadmapId, string path)
    {
        try
        {
            await hub.Clients
                .Group(CompanionHub.GroupFor(userId))
                .SendAsync("AnchorBaseline", roadmapId, path);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not anchor baseline for roadmap {RoadmapId}",
                roadmapId);
        }
    }

    private static string Key(Guid userId, Guid roadmapId) => $"{userId}:{roadmapId}";
}
