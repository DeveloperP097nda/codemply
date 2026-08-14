using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Tutoring;

public record ChallengeCreation(TutorOutcome Outcome, Guid TopicId, LearningTask? Challenge);

public interface IChallengeService
{
    Task<ChallengeCreation> CreateAsync(
        Guid userId,
        Guid roadmapId,
        ChallengeLevel level,
        LlmCredential credential,
        CancellationToken cancellationToken);
}

public class ChallengeService(
    CodemplyDbContext dbContext,
    ILearnerMemoryStore memory,
    ILlmClient llmClient,
    ILogger<ChallengeService> logger) : IChallengeService
{
    public async Task<ChallengeCreation> CreateAsync(
        Guid userId,
        Guid roadmapId,
        ChallengeLevel level,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var roadmap = await dbContext.Roadmaps
            .Include(entity => entity.Topics)
            .FirstOrDefaultAsync(
                entity => entity.Id == roadmapId && entity.UserId == userId, cancellationToken);

        if (roadmap is null)
        {
            return new ChallengeCreation(TutorOutcome.TopicNotFound, Guid.Empty, null);
        }

        var covered = roadmap.Topics
            .Where(topic => !topic.IsChallengeTopic)
            .OrderBy(topic => topic.OrderIndex)
            .Select(topic => topic.Title)
            .ToList();

        var host = roadmap.Topics.FirstOrDefault(topic => topic.IsChallengeTopic);

        if (host is null)
        {
            host = new RoadmapTopic
            {
                RoadmapId = roadmapId,
                Title = "Challenges",
                Summary = "Real work of the kind this technology is used for.",
                OrderIndex = covered.Count,
                Status = TopicStatus.InProgress,
                IsChallengeTopic = true,
                TasksGenerated = true
            };

            dbContext.RoadmapTopics.Add(host);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var asked = await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.RoadmapTopicId == host.Id && task.IsChallenge)
            .Select(task => task.Description)
            .ToListAsync(cancellationToken);

        var rollingSummary = await memory.GetRollingSummaryAsync(
            userId, roadmapId, cancellationToken);

        var generated = await llmClient.GenerateChallengeAsync(credential, new ChallengeBrief
        {
            Skill = roadmap.Topic,
            Level = level.ToString(),
            BuildGoal = roadmap.BuildGoal,
            ProjectSummary = roadmap.ProjectSummary,
            RollingSummary = rollingSummary,
            CoveredTopics = covered,
            AlreadyAsked = [.. asked.Select(FirstLine)]
        }, cancellationToken);

        if (string.IsNullOrWhiteSpace(generated.Task))
        {
            throw new LlmException(LlmFailure.InvalidResponse,
                "The model returned an empty challenge. Please try again.");
        }

        var acceptance = generated.Acceptance.Count == 0
            ? string.Empty
            : "\n\n**Done when**\n"
              + string.Join("\n", generated.Acceptance.Select(item => $"- {item}"));

        var description = $"**{generated.Title.Trim()}**\n\n{generated.Scenario.Trim()}"
            + $"\n\n{generated.Task.Trim()}{acceptance}";

        var nextIndex = await dbContext.Tasks
            .Where(task => task.RoadmapTopicId == host.Id)
            .Select(task => (int?)task.OrderIndex)
            .MaxAsync(cancellationToken) ?? -1;

        var challenge = new LearningTask
        {
            RoadmapTopicId = host.Id,
            Description = description.Length > 4000 ? description[..4000] : description,
            OrderIndex = nextIndex + 1,
            VerificationType = VerificationType.Both,
            Status = LearningTaskStatus.NotStarted,
            IsChallenge = true,
            Level = level
        };

        dbContext.Tasks.Add(challenge);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Created a {Level} challenge on roadmap {RoadmapId}", level, roadmapId);

        return new ChallengeCreation(TutorOutcome.Ok, host.Id, challenge);
    }

    private static string FirstLine(string description)
    {
        var line = description.Split('\n').FirstOrDefault() ?? description;

        return line.Trim('*', ' ');
    }
}
