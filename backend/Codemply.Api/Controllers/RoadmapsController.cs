using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Codemply.Api.Services.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoadmapsController(
    CodemplyDbContext dbContext,
    ILlmClient llmClient,
    IApiKeyResolver keyResolver,
    ILogger<RoadmapsController> logger) : LlmControllerBase(keyResolver)
{
    [HttpPost]
    [ProducesResponseType(typeof(RoadmapResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Generate(
        GenerateRoadmapRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        GeneratedRoadmap generated;

        try
        {
            generated = await llmClient.GenerateRoadmapAsync(credential!, new RoadmapBrief
            {
                TargetSkill = request.Topic,
                Stage = request.Stage.ToString(),
                Style = request.Style.ToString(),
                BuildGoal = request.BuildGoal,
                StartingPoint = request.Context,
                HasExistingProject = request.ProjectMode == ProjectMode.Existing,
                WantsScaffold = request.ProjectMode == ProjectMode.Scaffold
            }, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Roadmap generation failed for learner {UserId}", userId);

            return MapLlmFailure(ex);
        }

        var topics = generated.Topics
            .Where(topic => !string.IsNullOrWhiteSpace(topic.Title))
            .ToList();

        if (topics.Count == 0)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "The model returned an empty roadmap. Please try again."
            });
        }

        var roadmap = new Roadmap
        {
            UserId = userId.Value,
            Topic = request.Topic,
            SourceType = request.SourceType,
            Status = RoadmapStatus.Active,
            Stage = request.Stage,
            Style = request.Style,
            BuildGoal = string.IsNullOrWhiteSpace(request.BuildGoal) ? null : request.BuildGoal.Trim(),
            StartingPoint = string.IsNullOrWhiteSpace(request.Context) ? null : request.Context.Trim(),
            ProjectMode = request.ProjectMode,
            ProjectPath = string.IsNullOrWhiteSpace(request.ProjectPath)
                ? null
                : request.ProjectPath.Trim(),
            Topics = topics.Select((topic, index) => new RoadmapTopic
            {
                Title = topic.Title.Trim(),
                Summary = topic.Summary.Trim(),
                OrderIndex = index,
                Status = TopicStatus.NotStarted
            }).ToList()
        };

        dbContext.Roadmaps.Add(roadmap);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Generated roadmap {RoadmapId} with {TopicCount} topics for learner {UserId}",
            roadmap.Id, roadmap.Topics.Count, userId);

        return CreatedAtAction(nameof(GetById), new { id = roadmap.Id }, ToResponse(roadmap));
    }

    [HttpPost("build-ideas")]
    [ProducesResponseType(typeof(IReadOnlyList<BuildIdeaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BuildIdeas(
        BuildIdeasRequest request, CancellationToken cancellationToken)
    {
        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        try
        {
            var ideas = await llmClient.SuggestBuildIdeasAsync(
                credential!, request.Topic, request.Stage.ToString(), cancellationToken);

            return Ok(ideas.Ideas
                .Where(idea => !string.IsNullOrWhiteSpace(idea.Title))
                .Select(idea => new BuildIdeaResponse
                {
                    Title = idea.Title.Trim(),
                    Description = idea.Description.Trim(),
                    Teaches = idea.Teaches.Trim(),
                })
                .ToList());
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Build idea suggestion failed");

            return MapLlmFailure(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RoadmapSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmaps = await dbContext.Roadmaps
            .Where(roadmap => roadmap.UserId == userId.Value)
            .OrderByDescending(roadmap => roadmap.GeneratedAt)
            .Select(roadmap => new RoadmapSummaryResponse
            {
                Id = roadmap.Id,
                Topic = roadmap.Topic,
                SourceType = roadmap.SourceType.ToString(),
                Status = roadmap.Status.ToString(),
                GeneratedAt = roadmap.GeneratedAt,
                TopicCount = roadmap.Topics.Count(topic => !topic.IsChallengeTopic),
                CompletedTopicCount = roadmap.Topics.Count(
                    topic => !topic.IsChallengeTopic && topic.Status == TopicStatus.Completed)
            })
            .ToListAsync(cancellationToken);

        return Ok(roadmaps);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoadmapResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await dbContext.Roadmaps
            .Include(entity => entity.Topics)

            .FirstOrDefaultAsync(
                entity => entity.Id == id && entity.UserId == userId.Value, cancellationToken);

        return roadmap is null ? NotFound() : Ok(ToResponse(roadmap));
    }

    [HttpPost("{id:guid}/challenges")]
    [ProducesResponseType(typeof(ChallengeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateChallenge(
        Guid id,
        CreateChallengeRequest request,
        [FromServices] IChallengeService challenges,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        ChallengeCreation result;

        try
        {
            result = await challenges.CreateAsync(
                userId.Value, id, request.Level, credential!, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Challenge generation failed for roadmap {RoadmapId}", id);

            return MapLlmFailure(ex);
        }

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new ChallengeResponse
        {
            TopicId = result.TopicId,
            TaskId = result.Challenge!.Id,
            Description = result.Challenge.Description,
            Level = result.Challenge.Level!.ToString()!,
        });
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromServices] IConversationStore conversations,
        [FromServices] ILearnerMemoryStore memory,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await dbContext.Roadmaps
            .Include(entity => entity.Topics)
            .FirstOrDefaultAsync(
                entity => entity.Id == id && entity.UserId == userId.Value, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        var topicIds = roadmap.Topics.Select(topic => topic.Id).ToList();

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await conversations.DeleteTopicsAsync(userId.Value, topicIds, cancellationToken);
        await memory.DeleteAsync(userId.Value, roadmap.Id, cancellationToken);

        dbContext.Roadmaps.Remove(roadmap);
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Deleted roadmap {RoadmapId} and {TopicCount} topics for learner {UserId}",
            roadmap.Id, topicIds.Count, userId);

        return NoContent();
    }

    private static RoadmapResponse ToResponse(Roadmap roadmap) => new()
    {
        Id = roadmap.Id,
        Topic = roadmap.Topic,
        SourceType = roadmap.SourceType.ToString(),
        Status = roadmap.Status.ToString(),
        GeneratedAt = roadmap.GeneratedAt,
        Topics = roadmap.Topics
            .OrderBy(topic => topic.OrderIndex)
            .Select(topic => new RoadmapTopicResponse
            {
                Id = topic.Id,
                Title = topic.Title,
                Summary = topic.Summary,
                OrderIndex = topic.OrderIndex,
                Status = topic.Status.ToString(),
                CompletedAt = topic.CompletedAt,
                IsChallengeTopic = topic.IsChallengeTopic,
                HasCheatsheet = !string.IsNullOrWhiteSpace(topic.Cheatsheet)
            })
            .ToList()
    };
}
