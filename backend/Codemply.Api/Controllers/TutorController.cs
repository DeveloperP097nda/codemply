using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Codemply.Api.Services.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/topics/{topicId:guid}")]
[Authorize]
public class TutorController(
    ITutorService tutorService,
    IApiKeyResolver keyResolver,
    ILogger<TutorController> logger) : LlmControllerBase(keyResolver)
{
    [HttpPost("messages")]
    [ProducesResponseType(typeof(TutorMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendMessage(
        Guid topicId,
        TutorMessageRequest request,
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

        TutorTurnResult result;

        try
        {
            result = await tutorService.SendMessageAsync(
                userId.Value, topicId, credential!, request.Message, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Tutor turn failed on topic {TopicId}", topicId);

            return MapLlmFailure(ex);
        }

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new TutorMessageResponse
        {
            Reply = result.Reply!,
            TopicStatus = result.TopicStatus!.ToString()!
        });
    }

    [HttpGet("messages")]
    [ProducesResponseType(typeof(TutorTranscriptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTranscript(Guid topicId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await tutorService.GetTranscriptAsync(userId.Value, topicId, cancellationToken);

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new TutorTranscriptResponse
        {
            TopicStatus = result.TopicStatus!.ToString()!,
            Messages = result.Turns!
                .Select(turn => new TutorTurnResponse { Role = turn.Role, Text = turn.Text })
                .ToList()
        });
    }

    [HttpPost("complete")]
    [ProducesResponseType(typeof(TutorMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid topicId, CancellationToken cancellationToken)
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

        var result = await tutorService.CompleteTopicAsync(
            userId.Value, topicId, credential!, cancellationToken);

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new { topicStatus = result.TopicStatus!.ToString() });
    }

    [HttpGet]
    [ProducesResponseType(typeof(TopicDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTopic(
        Guid topicId,
        [FromServices] CodemplyDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var topic = await dbContext.RoadmapTopics
            .AsNoTracking()
            .Include(entity => entity.Roadmap)
            .FirstOrDefaultAsync(
                entity => entity.Id == topicId && entity.Roadmap.UserId == userId.Value,
                cancellationToken);

        if (topic is null)
        {
            return NotFound();
        }

        var siblings = await dbContext.RoadmapTopics
            .AsNoTracking()
            .Where(entity => entity.RoadmapId == topic.RoadmapId)
            .OrderBy(entity => entity.OrderIndex)
            .Select(entity => new { entity.Id, entity.OrderIndex, entity.Status })
            .ToListAsync(cancellationToken);

        var next = siblings
            .FirstOrDefault(entity => entity.OrderIndex > topic.OrderIndex &&
                                      entity.Status != Entities.TopicStatus.Completed);

        return Ok(new TopicDetailResponse
        {
            Id = topic.Id,
            RoadmapId = topic.RoadmapId,
            RoadmapTopic = topic.Roadmap.Topic,
            Title = topic.Title,
            Summary = topic.Summary,
            Position = topic.OrderIndex + 1,
            TopicCount = siblings.Count,
            Status = topic.Status.ToString(),
            Cheatsheet = topic.Cheatsheet,
            ProjectPath = topic.Roadmap.ProjectPath,
            NextTopicId = next?.Id,
        });
    }

    [HttpGet("tasks")]
    [ProducesResponseType(typeof(IReadOnlyList<LearningTaskResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTasks(Guid topicId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await tutorService.GetTasksAsync(userId.Value, topicId, cancellationToken);

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        if (result.Tasks!.Count > 0)
        {
            return Ok(result.Tasks.Select(ToResponse).ToList());
        }

        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return Ok(new List<LearningTaskResponse>());
        }

        try
        {
            var generated = await tutorService.GenerateTasksAsync(
                userId.Value, topicId, credential!, cancellationToken);

            return Ok(generated.Tasks!.Select(ToResponse).ToList());
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Automatic task generation failed on topic {TopicId}", topicId);

            return MapLlmFailure(ex);
        }
    }

    [HttpPost("tasks")]
    [ProducesResponseType(typeof(IReadOnlyList<LearningTaskResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateTasks(Guid topicId, CancellationToken cancellationToken)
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

        TaskListResult result;

        try
        {
            result = await tutorService.GenerateTasksAsync(
                userId.Value, topicId, credential!, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Task generation failed on topic {TopicId}", topicId);

            return MapLlmFailure(ex);
        }

        return result.Outcome == TutorOutcome.TopicNotFound
            ? NotFound()
            : Ok(result.Tasks!.Select(ToResponse).ToList());
    }

    [HttpPost("reopen")]
    [ProducesResponseType(typeof(TutorMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reopen(Guid topicId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await tutorService.ReopenTopicAsync(userId.Value, topicId, cancellationToken);

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new { topicStatus = result.TopicStatus!.ToString() });
    }

    internal static LearningTaskResponse ToResponse(Entities.LearningTask task) => new()
    {
        Id = task.Id,
        Description = task.Description,
        OrderIndex = task.OrderIndex,
        VerificationType = task.VerificationType.ToString(),
        Status = task.Status.ToString(),
        TutorFeedback = task.TutorFeedback,
        IsChallenge = task.IsChallenge,
        Level = task.Level?.ToString()
    };
}

[ApiController]
[Route("api/tasks/{taskId:guid}")]
[Authorize]
public class TasksController(
    ITutorService tutorService,
    IApiKeyResolver keyResolver,
    ILogger<TasksController> logger) : LlmControllerBase(keyResolver)
{
    [HttpPost("review")]
    [ProducesResponseType(typeof(CodeReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Review(
        Guid taskId,
        ReviewTaskRequest request,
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

        TaskReviewResult result;

        try
        {
            result = await tutorService.ReviewTaskAsync(
                userId.Value, taskId, request.SnapshotId, credential!, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Code review failed for task {TaskId}", taskId);

            return MapLlmFailure(ex);
        }

        if (result.Outcome == ReviewOutcome.TaskNotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ReviewOutcome.NoSnapshot)
        {
            return BadRequest(new
            {
                error = "No code has arrived from your companion agent for this topic yet."
            });
        }

        return Ok(new CodeReviewResponse
        {
            Verdict = result.Review!.Verdict,
            Feedback = result.Review.Feedback,
            VerificationQuestion = result.Review.VerificationQuestion,
            TaskStatus = result.TaskStatus!.ToString()!,
        });
    }

    [HttpPut("status")]
    [ProducesResponseType(typeof(IReadOnlyList<LearningTaskResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(
        Guid taskId,
        SetTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var (credential, _) = await ResolveCredentialAsync(cancellationToken);

        var result = await tutorService.SetTaskStatusAsync(
            userId.Value, taskId, request.Status, credential, cancellationToken);

        return result.Outcome == TutorOutcome.TopicNotFound
            ? NotFound()
            : Ok(result.Tasks!.Select(TutorController.ToResponse).ToList());
    }
}
