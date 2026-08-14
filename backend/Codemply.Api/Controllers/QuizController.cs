using System.ComponentModel.DataAnnotations;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Codemply.Api.Services.Tutoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Codemply.Api.Controllers;

public record QuizQuestionResponse
{
    public required Guid Id { get; init; }

    public required string Question { get; init; }

    public string? Answer { get; init; }

    public bool? IsCorrect { get; init; }

    public string? Feedback { get; init; }
}

public record AnswerQuizRequest
{
    [Required, MinLength(1), MaxLength(4000)]
    public string Answer { get; init; } = string.Empty;
}

public record AnswerQuizResponse
{
    public required QuizQuestionResponse Question { get; init; }

    public required string TaskStatus { get; init; }

    public required bool AllAnswered { get; init; }
}

[ApiController]
[Authorize]
[Route("api")]
public class QuizController(
    IQuizService quizzes,
    IApiKeyResolver keyResolver,
    ILogger<QuizController> logger) : LlmControllerBase(keyResolver)
{
    [HttpGet("tasks/{taskId:guid}/quiz")]
    [ProducesResponseType(typeof(IReadOnlyList<QuizQuestionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid taskId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await quizzes.GetAsync(userId.Value, taskId, cancellationToken);

        return result.Outcome == TutorOutcome.TopicNotFound
            ? NotFound()
            : Ok(result.Questions!.Select(ToResponse).ToList());
    }

    [HttpPost("tasks/{taskId:guid}/quiz")]
    [ProducesResponseType(typeof(IReadOnlyList<QuizQuestionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Generate(Guid taskId, CancellationToken cancellationToken)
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

        QuizResultSet result;

        try
        {
            result = await quizzes.GenerateAsync(
                userId.Value, taskId, credential!, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Quiz generation failed for task {TaskId}", taskId);

            return MapLlmFailure(ex);
        }

        return result.Outcome == TutorOutcome.TopicNotFound
            ? NotFound()
            : Ok(result.Questions!.Select(ToResponse).ToList());
    }

    [HttpPost("quiz/{quizId:guid}/answer")]
    [ProducesResponseType(typeof(AnswerQuizResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Answer(
        Guid quizId, AnswerQuizRequest request, CancellationToken cancellationToken)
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

        AnswerResult result;

        try
        {
            result = await quizzes.AnswerAsync(
                userId.Value, quizId, request.Answer.Trim(), credential!, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Grading failed for quiz {QuizId}", quizId);

            return MapLlmFailure(ex);
        }

        if (result.Outcome == TutorOutcome.TopicNotFound)
        {
            return NotFound();
        }

        return Ok(new AnswerQuizResponse
        {
            Question = ToResponse(result.Question!),
            TaskStatus = result.TaskStatus!.ToString()!,
            AllAnswered = result.AllAnswered,
        });
    }

    private static QuizQuestionResponse ToResponse(QuizQuestion question) => new()
    {
        Id = question.Id,
        Question = question.Question,
        Answer = question.Answer,
        IsCorrect = question.IsCorrect,
        Feedback = question.Feedback,
    };
}

[ApiController]
[Authorize]
[Route("api/progress")]
public class ProgressController(IProgressService progress) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ProgressSummary), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        return userId is null
            ? Unauthorized()
            : Ok(await progress.GetAsync(userId.Value, cancellationToken));
    }
}
