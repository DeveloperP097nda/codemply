using System.Threading.Channels;
using Codemply.Api.Data;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Tutoring;

public record SummaryJob(Guid UserId, Guid RoadmapId, Guid TopicId, LlmCredential Credential);

public interface ISummaryQueue
{
    void Enqueue(SummaryJob job);
}

public class SummaryQueue(ILogger<SummaryQueue> logger) : ISummaryQueue
{
    private readonly Channel<SummaryJob> _jobs = Channel.CreateBounded<SummaryJob>(
        new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });

    public ChannelReader<SummaryJob> Reader => _jobs.Reader;

    public void Enqueue(SummaryJob job)
    {
        if (!_jobs.Writer.TryWrite(job))
        {
            logger.LogWarning("Dropped a rolling summary for roadmap {RoadmapId}", job.RoadmapId);
        }
    }
}

public class SummaryWorker(
    SummaryQueue queue,
    IServiceScopeFactory scopes,
    ILogger<SummaryWorker> logger) : BackgroundService
{
    private static readonly TimeSpan JobTimeout = TimeSpan.FromMinutes(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

            timeout.CancelAfter(JobTimeout);

            try
            {
                await RunAsync(job, timeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception,
                    "Rolling summary failed for roadmap {RoadmapId}", job.RoadmapId);
            }
        }
    }

    private async Task RunAsync(SummaryJob job, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();

        var provider = scope.ServiceProvider;

        var memory = provider.GetRequiredService<ILearnerMemoryStore>();
        var conversations = provider.GetRequiredService<IConversationStore>();
        var llmClient = provider.GetRequiredService<ILlmClient>();
        var options = provider.GetRequiredService<
            Microsoft.Extensions.Options.IOptions<Options.LlmOptions>>().Value;

        var previous = await memory.GetRollingSummaryAsync(
            job.UserId, job.RoadmapId, cancellationToken);

        var turns = await conversations.GetRecentTurnsAsync(
            job.UserId, job.TopicId, options.SummaryRefreshInterval, cancellationToken);

        if (turns.Count == 0)
        {
            return;
        }

        var summary = await llmClient.SummarizeLearnerAsync(
            job.Credential, previous, turns, cancellationToken);

        await memory.SetRollingSummaryAsync(
            job.UserId, job.RoadmapId, summary, cancellationToken);

        logger.LogInformation("Refreshed the rolling summary for roadmap {RoadmapId}",
            job.RoadmapId);
    }
}

public class CheatsheetQueue(ILogger<CheatsheetQueue> logger)
{
    private readonly Channel<CheatsheetJob> _jobs = Channel.CreateBounded<CheatsheetJob>(
        new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });

    public ChannelReader<CheatsheetJob> Reader => _jobs.Reader;

    public void Enqueue(CheatsheetJob job)
    {
        if (!_jobs.Writer.TryWrite(job))
        {
            logger.LogWarning("Dropped a cheatsheet for topic {TopicId}", job.TopicId);
        }
    }
}

public record CheatsheetJob(Guid TopicId, LlmCredential Credential);

public class CheatsheetWorker(
    CheatsheetQueue queue,
    IServiceScopeFactory scopes,
    ILogger<CheatsheetWorker> logger) : BackgroundService
{
    private static readonly TimeSpan JobTimeout = TimeSpan.FromMinutes(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

            timeout.CancelAfter(JobTimeout);

            try
            {
                using var scope = scopes.CreateScope();

                var dbContext = scope.ServiceProvider.GetRequiredService<CodemplyDbContext>();

                var topic = await dbContext.RoadmapTopics
                    .Include(entity => entity.Roadmap)
                    .FirstOrDefaultAsync(entity => entity.Id == job.TopicId, timeout.Token);

                if (topic is null)
                {
                    continue;
                }

                await scope.ServiceProvider
                    .GetRequiredService<ITopicCompletion>()
                    .WriteCheatsheetAsync(topic, job.Credential, timeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception,
                    "Cheatsheet generation failed for topic {TopicId}", job.TopicId);
            }
        }
    }
}
