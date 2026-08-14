using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Services.Conversations;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Tutoring;

public record QuizQuestion(Guid Id, string Question, string? Answer, bool? IsCorrect, string? Feedback);

public record QuizResultSet(TutorOutcome Outcome, IReadOnlyList<QuizQuestion>? Questions);

public record AnswerResult(
    TutorOutcome Outcome,
    QuizQuestion? Question,
    LearningTaskStatus? TaskStatus,
    bool AllAnswered);

public interface IQuizService
{
    Task<QuizResultSet> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task<QuizResultSet> GenerateAsync(
        Guid userId, Guid taskId, LlmCredential credential, CancellationToken cancellationToken);

    Task<AnswerResult> AnswerAsync(
        Guid userId,
        Guid quizResultId,
        string answer,
        LlmCredential credential,
        CancellationToken cancellationToken);
}

public class QuizService(
    CodemplyDbContext dbContext,
    ILearnerMemoryStore memory,
    ILlmClient llmClient,
    ITopicCompletion topicCompletion,
    ILogger<QuizService> logger) : IQuizService
{
    public async Task<QuizResultSet> GetAsync(
        Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        if (!await OwnsTaskAsync(userId, taskId, cancellationToken))
        {
            return new QuizResultSet(TutorOutcome.TopicNotFound, null);
        }

        return new QuizResultSet(TutorOutcome.Ok, await LoadAsync(taskId, cancellationToken));
    }

    public async Task<QuizResultSet> GenerateAsync(
        Guid userId,
        Guid taskId,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var task = await LoadTaskAsync(userId, taskId, cancellationToken);

        if (task is null)
        {
            return new QuizResultSet(TutorOutcome.TopicNotFound, null);
        }

        var unanswered = await dbContext.QuizResults
            .AsNoTracking()
            .Where(entry => entry.TaskId == taskId && entry.LearnerAnswer == string.Empty)
            .AnyAsync(cancellationToken);

        if (unanswered)
        {
            return new QuizResultSet(TutorOutcome.Ok, await LoadAsync(taskId, cancellationToken));
        }

        var previous = await dbContext.QuizResults
            .AsNoTracking()
            .Where(entry => entry.TaskId == taskId)
            .Select(entry => entry.Question)
            .ToListAsync(cancellationToken);

        var rollingSummary = await memory.GetRollingSummaryAsync(
            userId, task.RoadmapTopic.RoadmapId, cancellationToken);

        var quiz = await llmClient.GenerateQuizAsync(credential, new QuizRequest
        {
            Skill = task.RoadmapTopic.Roadmap.Topic,
            TopicTitle = task.RoadmapTopic.Title,
            TaskDescription = task.Description,
            RollingSummary = rollingSummary,
            PreviousQuestions = previous
        }, cancellationToken);

        var questions = quiz.Questions
            .Where(question => !string.IsNullOrWhiteSpace(question))
            .Take(3)
            .Select(question => new QuizResult
            {
                TaskId = taskId,
                Question = question.Trim(),
                LearnerAnswer = string.Empty,
                IsCorrect = false
            })
            .ToList();

        if (questions.Count == 0)
        {
            throw new LlmException(LlmFailure.InvalidResponse,
                "The model returned no questions. Please try again.");
        }

        dbContext.QuizResults.AddRange(questions);

        if (task.Status == LearningTaskStatus.NotStarted)
        {
            task.Status = LearningTaskStatus.InProgress;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Generated {Count} quiz questions for task {TaskId}", questions.Count, taskId);

        return new QuizResultSet(TutorOutcome.Ok, await LoadAsync(taskId, cancellationToken));
    }

    public async Task<AnswerResult> AnswerAsync(
        Guid userId,
        Guid quizResultId,
        string answer,
        LlmCredential credential,
        CancellationToken cancellationToken)
    {
        var entry = await dbContext.QuizResults
            .Include(quiz => quiz.Task)
            .ThenInclude(task => task.RoadmapTopic)
            .FirstOrDefaultAsync(
                quiz => quiz.Id == quizResultId &&
                        quiz.Task.RoadmapTopic.Roadmap.UserId == userId,
                cancellationToken);

        if (entry is null)
        {
            return new AnswerResult(TutorOutcome.TopicNotFound, null, null, false);
        }

        var grade = await llmClient.GradeAnswerAsync(credential, new QuizGradeRequest
        {
            TopicTitle = entry.Task.RoadmapTopic.Title,
            TaskDescription = entry.Task.Description,
            Question = entry.Question,
            Answer = answer
        }, cancellationToken);

        entry.LearnerAnswer = answer;
        entry.IsCorrect = grade.Correct;
        entry.Feedback = grade.Feedback;
        entry.Timestamp = DateTimeOffset.UtcNow;

        var siblings = await dbContext.QuizResults
            .Where(quiz => quiz.TaskId == entry.TaskId && quiz.Id != entry.Id)
            .ToListAsync(cancellationToken);

        var allAnswered = siblings.TrueForAll(quiz => quiz.LearnerAnswer != string.Empty);
        var allCorrect = allAnswered && grade.Correct && siblings.TrueForAll(quiz => quiz.IsCorrect);

        if (allCorrect)
        {
            entry.Task.Status = LearningTaskStatus.Completed;
        }
        else if (entry.Task.Status == LearningTaskStatus.NotStarted)
        {
            entry.Task.Status = LearningTaskStatus.InProgress;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (allCorrect)
        {
            await topicCompletion.TryCompleteAsync(
                userId, entry.Task.RoadmapTopicId, credential, cancellationToken);
        }

        return new AnswerResult(
            TutorOutcome.Ok,
            new QuizQuestion(entry.Id, entry.Question, entry.LearnerAnswer, entry.IsCorrect, entry.Feedback),
            entry.Task.Status,
            allAnswered);
    }

    private async Task<IReadOnlyList<QuizQuestion>> LoadAsync(
        Guid taskId, CancellationToken cancellationToken) =>
        await dbContext.QuizResults
            .AsNoTracking()
            .Where(entry => entry.TaskId == taskId)
            .OrderBy(entry => entry.Timestamp)
            .Select(entry => new QuizQuestion(
                entry.Id,
                entry.Question,
                entry.LearnerAnswer == string.Empty ? null : entry.LearnerAnswer,
                entry.LearnerAnswer == string.Empty ? null : entry.IsCorrect,
                entry.Feedback))
            .ToListAsync(cancellationToken);

    private Task<bool> OwnsTaskAsync(
        Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        dbContext.Tasks.AnyAsync(
            task => task.Id == taskId && task.RoadmapTopic.Roadmap.UserId == userId,
            cancellationToken);

    private Task<LearningTask?> LoadTaskAsync(
        Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        dbContext.Tasks
            .Include(task => task.RoadmapTopic)
            .ThenInclude(topic => topic.Roadmap)
            .FirstOrDefaultAsync(
                task => task.Id == taskId && task.RoadmapTopic.Roadmap.UserId == userId,
                cancellationToken);
}
