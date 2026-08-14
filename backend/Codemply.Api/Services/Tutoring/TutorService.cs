using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Hubs;
using Codemply.Api.Options;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Codemply.Api.Services.Tutoring;

public enum TutorOutcome
{
    Ok,

    TopicNotFound
}

public record TutorTurnResult(TutorOutcome Outcome, string? Reply, TopicStatus? TopicStatus);

public record TaskListResult(TutorOutcome Outcome, IReadOnlyList<LearningTask>? Tasks);

public record TutorStreamEvent
{
    public string? Text { get; init; }

    public string? TopicStatus { get; init; }

    public string? Error { get; init; }
}

public record TranscriptResult(
    TutorOutcome Outcome, IReadOnlyList<TranscriptTurn>? Turns, TopicStatus? TopicStatus);

public interface ITutorService
{
    Task<TutorTurnResult> SendMessageAsync(
        Guid userId, Guid topicId, LlmCredential credential, string message, CancellationToken cancellationToken);

    IAsyncEnumerable<TutorStreamEvent> StreamMessageAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        string message,
        CancellationToken cancellationToken);

    Task<TranscriptResult> GetTranscriptAsync(
        Guid userId, Guid topicId, CancellationToken cancellationToken);

    Task<TutorTurnResult> CompleteTopicAsync(
        Guid userId, Guid topicId, LlmCredential credential, CancellationToken cancellationToken);

    Task<TutorTurnResult> ReopenTopicAsync(
        Guid userId, Guid topicId, CancellationToken cancellationToken);

    Task<TaskListResult> GetTasksAsync(
        Guid userId, Guid topicId, CancellationToken cancellationToken);

    Task<TaskListResult> GenerateTasksAsync(
        Guid userId, Guid topicId, LlmCredential credential, CancellationToken cancellationToken);

    Task<TaskListResult> SetTaskStatusAsync(
        Guid userId,
        Guid taskId,
        LearningTaskStatus status,
        LlmCredential? credential,
        CancellationToken cancellationToken);

    Task<TaskReviewResult> ReviewTaskAsync(
        Guid userId,
        Guid taskId,
        Guid? snapshotId,
        LlmCredential credential,
        CancellationToken cancellationToken);
}

public enum ReviewOutcome
{
    Ok,

    TaskNotFound,

    NoSnapshot
}

public record TaskReviewResult(
    ReviewOutcome Outcome, CodeReviewResult? Review, LearningTaskStatus? TaskStatus);

public class TutorService(
    CodemplyDbContext dbContext,
    IConversationStore conversations,
    ILearnerMemoryStore memory,
    ILlmClient llmClient,
    IDiffRequestCoordinator diffRequests,
    IProjectCoordinator projects,
    ITopicCompletion topicCompletion,
    ISummaryQueue summaries,
    IOptions<LlmOptions> options,
    ILogger<TutorService> logger) : ITutorService
{
    private readonly LlmOptions _llm = options.Value;

    public async Task<TutorTurnResult> SendMessageAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        string message,
        CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TutorTurnResult(TutorOutcome.TopicNotFound, null, null);
        }

        var turnRequest = await BuildTurnRequestAsync(
            userId, topic, topicId, message, cancellationToken);

        var reply = await llmClient.ContinueTutorSessionAsync(
            credential, turnRequest, cancellationToken);

        var status = await PersistTurnAsync(
            userId, topic, topicId, message, reply, credential, cancellationToken);

        return new TutorTurnResult(TutorOutcome.Ok, reply, status);
    }

    private async Task<TutorTurnRequest> BuildTurnRequestAsync(
        Guid userId,
        RoadmapTopic topic,
        Guid topicId,
        string message,
        CancellationToken cancellationToken)
    {
        var topicCount = await dbContext.RoadmapTopics
            .CountAsync(entity => entity.RoadmapId == topic.RoadmapId, cancellationToken);

        var rollingSummary = await memory.GetRollingSummaryAsync(
            userId, topic.RoadmapId, cancellationToken);

        var recentTurns = await conversations.GetRecentTurnsAsync(
            userId, topicId, _llm.RecentMessageWindow, cancellationToken);

        var tasks = await LoadTasksAsync(topicId, cancellationToken);

        return new TutorTurnRequest
        {
            Skill = topic.Roadmap.Topic,
            TopicTitle = topic.Title,
            TopicSummary = topic.Summary,
            TopicPosition = topic.OrderIndex + 1,
            TopicCount = topicCount,
            RollingSummary = rollingSummary,
            RecentTurns = recentTurns,
            Tasks = [.. tasks.Select(task => new TutorTaskContext(
                task.Description, task.Status == LearningTaskStatus.Completed))],
            LearnerMessage = message
        };
    }

    private async Task<TopicStatus> PersistTurnAsync(
        Guid userId,
        RoadmapTopic topic,
        Guid topicId,
        string message,
        string reply,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var appended = new List<TranscriptTurn>
        {
            new(TranscriptTurn.Learner, message),
            new(TranscriptTurn.Tutor, reply)
        };

        var totalMessages = await conversations.AppendAsync(
            userId, topicId, appended, cancellationToken);

        if (topic.Status == TopicStatus.NotStarted)
        {
            topic.Status = TopicStatus.InProgress;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (CrossedSummaryBoundary(totalMessages, appended.Count))
        {
            summaries.Enqueue(new SummaryJob(userId, topic.RoadmapId, topicId, credential));
        }

        return topic.Status;
    }

    public async IAsyncEnumerable<TutorStreamEvent> StreamMessageAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        string message,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            yield return new TutorStreamEvent { Error = "This topic no longer exists." };

            yield break;
        }

        var turnRequest = await BuildTurnRequestAsync(
            userId, topic, topicId, message, cancellationToken);

        var reply = new StringBuilder();

        var chunks = llmClient
            .StreamTutorSessionAsync(credential, turnRequest, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        string? failure = null;

        try
        {
            while (true)
            {
                bool moved;

                try
                {
                    moved = await chunks.MoveNextAsync();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    yield break;
                }
                catch (LlmException ex)
                {
                    logger.LogWarning(ex, "Tutor stream failed on topic {TopicId}", topicId);

                    failure = ex.Message;
                    moved = false;
                }

                if (!moved)
                {
                    break;
                }

                reply.Append(chunks.Current);

                yield return new TutorStreamEvent { Text = chunks.Current };
            }
        }
        finally
        {
            await chunks.DisposeAsync();
        }

        if (failure is not null)
        {
            yield return new TutorStreamEvent { Error = failure };

            yield break;
        }

        if (reply.Length == 0)
        {
            yield return new TutorStreamEvent
            {
                Error = "The model replied with nothing usable. Reasoning models can spend their "
                    + "whole budget thinking — try a non-reasoning model in Settings.",
            };

            yield break;
        }

        var status = await PersistTurnAsync(
            userId, topic, topicId, message, reply.ToString(), credential, CancellationToken.None);

        yield return new TutorStreamEvent { TopicStatus = status.ToString() };
    }

    public async Task<TranscriptResult> GetTranscriptAsync(
        Guid userId,
        Guid topicId,
        CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TranscriptResult(TutorOutcome.TopicNotFound, null, null);
        }

        var turns = await conversations.GetTranscriptAsync(userId, topicId, cancellationToken);

        return new TranscriptResult(TutorOutcome.Ok, turns, topic.Status);
    }

    public async Task<TutorTurnResult> CompleteTopicAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TutorTurnResult(TutorOutcome.TopicNotFound, null, null);
        }

        if (topic.Status != TopicStatus.Completed)
        {
            topic.Status = TopicStatus.Completed;
            topic.CompletedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        summaries.Enqueue(new SummaryJob(userId, topic.RoadmapId, topicId, credential));

        return new TutorTurnResult(TutorOutcome.Ok, null, topic.Status);
    }

    public async Task<TutorTurnResult> ReopenTopicAsync(
        Guid userId,
        Guid topicId,
        CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TutorTurnResult(TutorOutcome.TopicNotFound, null, null);
        }

        if (topic.Status == TopicStatus.Completed)
        {
            var turns = await conversations.GetRecentTurnsAsync(userId, topicId, 1, cancellationToken);

            topic.Status = turns.Count > 0 ? TopicStatus.InProgress : TopicStatus.NotStarted;
            topic.CompletedAt = null;

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new TutorTurnResult(TutorOutcome.Ok, null, topic.Status);
    }

    public async Task<TaskListResult> GetTasksAsync(
        Guid userId, Guid topicId, CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TaskListResult(TutorOutcome.TopicNotFound, null);
        }

        return new TaskListResult(
            TutorOutcome.Ok, await LoadTasksAsync(topicId, cancellationToken));
    }

    public async Task<TaskListResult> GenerateTasksAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var topic = await LoadOwnedTopicAsync(userId, topicId, cancellationToken);

        if (topic is null)
        {
            return new TaskListResult(TutorOutcome.TopicNotFound, null);
        }

        var existing = await LoadTasksAsync(topicId, cancellationToken);

        if (existing.Count > 0)
        {
            return new TaskListResult(TutorOutcome.Ok, existing);
        }

        var rollingSummary = await memory.GetRollingSummaryAsync(
            userId, topic.RoadmapId, cancellationToken);

        var earlier = await dbContext.RoadmapTopics
            .AsNoTracking()
            .Where(entity => entity.RoadmapId == topic.RoadmapId &&
                             entity.OrderIndex < topic.OrderIndex &&
                             entity.Status == TopicStatus.Completed)
            .OrderBy(entity => entity.OrderIndex)
            .Select(entity => entity.Title)
            .ToListAsync(cancellationToken);

        var generated = await llmClient.GenerateTopicTasksAsync(credential, new TopicTaskRequest
        {
            Skill = topic.Roadmap.Topic,
            TopicTitle = topic.Title,
            TopicSummary = topic.Summary,
            TopicPosition = topic.OrderIndex + 1,
            RollingSummary = rollingSummary,
            BuildGoal = topic.Roadmap.BuildGoal,
            Stage = topic.Roadmap.Stage.ToString(),
            Style = topic.Roadmap.Style.ToString(),
            ProjectSummary = topic.Roadmap.ProjectSummary,
            EarlierTopics = earlier
        }, cancellationToken);

        var tasks = generated.Tasks
            .Where(task => !string.IsNullOrWhiteSpace(task.Description))
            .Select((task, index) => new LearningTask
            {
                RoadmapTopicId = topicId,
                Description = Truncate(task.Description.Trim(), 4000),
                OrderIndex = index,
                VerificationType = ParseVerification(task.Verification),
                Status = LearningTaskStatus.NotStarted
            })
            .ToList();

        if (tasks.Count == 0)
        {
            throw new LlmException(LlmFailure.InvalidResponse,
                "The model returned no tasks for this topic. Please try again.");
        }

        dbContext.Tasks.AddRange(tasks);
        topic.TasksGenerated = true;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Generated {TaskCount} tasks for topic {TopicId}", tasks.Count, topicId);

        if (!string.IsNullOrWhiteSpace(topic.Roadmap.ProjectPath))
        {
            await projects.AnchorAsync(userId, topic.RoadmapId, topic.Roadmap.ProjectPath);
        }

        return new TaskListResult(
            TutorOutcome.Ok, await LoadTasksAsync(topicId, cancellationToken));
    }

    public async Task<TaskListResult> SetTaskStatusAsync(
        Guid userId,
        Guid taskId,
        LearningTaskStatus status,
        LlmCredential? credential,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .Include(entity => entity.RoadmapTopic)
            .FirstOrDefaultAsync(
                entity => entity.Id == taskId &&
                          entity.RoadmapTopic.Roadmap.UserId == userId,
                cancellationToken);

        if (task is null)
        {
            return new TaskListResult(TutorOutcome.TopicNotFound, null);
        }

        task.Status = status;

        if (status != LearningTaskStatus.NotStarted &&
            task.RoadmapTopic.Status == TopicStatus.NotStarted)
        {
            task.RoadmapTopic.Status = TopicStatus.InProgress;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (status == LearningTaskStatus.Completed && credential is not null)
        {
            await topicCompletion.TryCompleteAsync(
                userId, task.RoadmapTopicId, credential, cancellationToken);
        }

        return new TaskListResult(
            TutorOutcome.Ok, await LoadTasksAsync(task.RoadmapTopicId, cancellationToken));
    }

    public async Task<TaskReviewResult> ReviewTaskAsync(
        Guid userId,
        Guid taskId,
        Guid? snapshotId,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .Include(entity => entity.RoadmapTopic)
            .ThenInclude(topic => topic.Roadmap)
            .FirstOrDefaultAsync(
                entity => entity.Id == taskId && entity.RoadmapTopic.Roadmap.UserId == userId,
                cancellationToken);

        if (task is null)
        {
            return new TaskReviewResult(ReviewOutcome.TaskNotFound, null, null);
        }

        var topicId = task.RoadmapTopicId;

        await diffRequests.RequestAsync(
            userId, topicId, taskId, task.RoadmapTopic.Roadmap.ProjectPath,
            TimeSpan.FromSeconds(25));

        var snapshot = await dbContext.CodeSnapshots
            .Where(entity => entity.UserId == userId && entity.RoadmapTopicId == topicId)
            .Where(entity => snapshotId == null || entity.Id == snapshotId)
            .OrderByDescending(entity => entity.CapturedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (snapshot is null)
        {
            return new TaskReviewResult(ReviewOutcome.NoSnapshot, null, task.Status);
        }

        var rollingSummary = await memory.GetRollingSummaryAsync(
            userId, task.RoadmapTopic.RoadmapId, cancellationToken);

        var review = await llmClient.ReviewCodeAsync(credential, new CodeReviewRequest
        {
            Skill = task.RoadmapTopic.Roadmap.Topic,
            TopicTitle = task.RoadmapTopic.Title,
            TaskDescription = task.Description,
            FilePaths = JsonSerializer.Deserialize<List<string>>(snapshot.FilePaths) ?? [],
            Diff = snapshot.Diff,
            RollingSummary = rollingSummary
        }, cancellationToken);

        var passed = string.Equals(review.Verdict, "Pass", StringComparison.OrdinalIgnoreCase);

        task.Status = passed && string.IsNullOrWhiteSpace(review.VerificationQuestion)
            ? LearningTaskStatus.Completed
            : passed
                ? LearningTaskStatus.AwaitingReview
                : LearningTaskStatus.InProgress;

        snapshot.AiReview = review.Feedback;
        snapshot.Verdict = review.Verdict;
        task.TutorFeedback = review.Feedback;

        if (task.RoadmapTopic.Status == TopicStatus.NotStarted)
        {
            task.RoadmapTopic.Status = TopicStatus.InProgress;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (task.Status == LearningTaskStatus.Completed)
        {
            await topicCompletion.TryCompleteAsync(
                userId, topicId, credential, cancellationToken);
        }

        var transcript = new List<TranscriptTurn>
        {
            new(TranscriptTurn.Learner,
                $"I finished this task: {task.Description}\n\nHere is what I changed:\n\n"
                + $"```diff\n{Truncate(snapshot.Diff, 4000)}\n```"),
            new(TranscriptTurn.Tutor, FormatReview(review))
        };

        await conversations.AppendAsync(userId, topicId, transcript, cancellationToken);

        return new TaskReviewResult(ReviewOutcome.Ok, review, task.Status);
    }

    private static string FormatReview(CodeReviewResult review) =>
        string.IsNullOrWhiteSpace(review.VerificationQuestion)
            ? review.Feedback
            : $"{review.Feedback}\n\n{review.VerificationQuestion}";

    private async Task<IReadOnlyList<LearningTask>> LoadTasksAsync(
        Guid topicId, CancellationToken cancellationToken) =>
        await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.RoadmapTopicId == topicId)
            .OrderBy(task => task.OrderIndex)
            .ToListAsync(cancellationToken);

    private static VerificationType ParseVerification(string value) =>
        Enum.TryParse<VerificationType>(value, ignoreCase: true, out var parsed)
            ? parsed
            : VerificationType.CodeCheck;

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private async Task<RoadmapTopic?> LoadOwnedTopicAsync(
        Guid userId, Guid topicId, CancellationToken cancellationToken) =>
        await dbContext.RoadmapTopics
            .Include(topic => topic.Roadmap)

            .FirstOrDefaultAsync(
                topic => topic.Id == topicId && topic.Roadmap.UserId == userId, cancellationToken);

    private bool CrossedSummaryBoundary(int totalMessages, int appendedCount)
    {
        var before = totalMessages - appendedCount;

        return totalMessages / _llm.SummaryRefreshInterval > before / _llm.SummaryRefreshInterval;
    }

}
