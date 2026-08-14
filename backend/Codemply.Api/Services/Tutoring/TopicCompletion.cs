using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Tutoring;

public interface ITopicCompletion
{
    Task<bool> TryCompleteAsync(
        Guid userId, Guid topicId, LlmCredential credential, CancellationToken cancellationToken);

    Task WriteCheatsheetAsync(
        RoadmapTopic topic, LlmCredential credential, CancellationToken cancellationToken);
}

public class TopicCompletion(
    CodemplyDbContext dbContext,
    ILearnerMemoryStore memory,
    ILlmClient llmClient,
    CheatsheetQueue cheatsheets,
    ILogger<TopicCompletion> logger) : ITopicCompletion
{
    public async Task<bool> TryCompleteAsync(
        Guid userId,
        Guid topicId,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var topic = await dbContext.RoadmapTopics
            .Include(entity => entity.Roadmap)
            .FirstOrDefaultAsync(
                entity => entity.Id == topicId && entity.Roadmap.UserId == userId,
                cancellationToken);

        if (topic is null || topic.Status == TopicStatus.Completed)
        {
            return false;
        }

        var tasks = await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.RoadmapTopicId == topicId && !task.IsChallenge)
            .Select(task => task.Status)
            .ToListAsync(cancellationToken);

        if (tasks.Count == 0 || tasks.Exists(status => status != LearningTaskStatus.Completed))
        {
            return false;
        }

        topic.Status = TopicStatus.Completed;
        topic.CompletedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Topic {TopicId} passed all tasks and was completed", topicId);

        cheatsheets.Enqueue(new CheatsheetJob(topic.Id, credential));

        return true;
    }

    public async Task WriteCheatsheetAsync(
        RoadmapTopic topic, LlmCredential credential, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(topic.Cheatsheet))
        {
            return;
        }

        try
        {
            var tasks = await dbContext.Tasks
                .AsNoTracking()
                .Where(task => task.RoadmapTopicId == topic.Id && !task.IsChallenge)
                .OrderBy(task => task.OrderIndex)
                .Select(task => task.Description)
                .ToListAsync(cancellationToken);

            var rollingSummary = await memory.GetRollingSummaryAsync(
                topic.Roadmap.UserId, topic.RoadmapId, cancellationToken);

            var cheatsheet = await llmClient.WriteCheatsheetAsync(credential, new CheatsheetRequest
            {
                Skill = topic.Roadmap.Topic,
                TopicTitle = topic.Title,
                TopicSummary = topic.Summary,
                Tasks = tasks,
                RollingSummary = rollingSummary
            }, cancellationToken);

            topic.Cheatsheet = cheatsheet.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is LlmException or OperationCanceledException)
        {
            logger.LogWarning(ex, "Cheatsheet generation failed for topic {TopicId}", topic.Id);
        }
    }
}
