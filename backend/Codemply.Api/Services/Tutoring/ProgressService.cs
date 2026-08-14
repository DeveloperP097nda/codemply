using Codemply.Api.Data;
using Codemply.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Tutoring;

public record ActivityDay(DateOnly Date, int Events);

public record RecentTopic(
    Guid TopicId, Guid RoadmapId, string RoadmapTopic, string Title, string Status, DateTimeOffset At);

public record ProgressSummary
{
    public required int RoadmapCount { get; init; }

    public required int TopicCount { get; init; }

    public required int TopicsCompleted { get; init; }

    public required int TaskCount { get; init; }

    public required int TasksCompleted { get; init; }

    public required int QuestionsAnswered { get; init; }

    public required int QuestionsCorrect { get; init; }

    public required int CodeReviews { get; init; }

    public required int CurrentStreak { get; init; }

    public required int LongestStreak { get; init; }

    public required IReadOnlyList<ActivityDay> Activity { get; init; }

    public required IReadOnlyList<RecentTopic> Recent { get; init; }
}

public interface IProgressService
{
    Task<ProgressSummary> GetAsync(Guid userId, CancellationToken cancellationToken);
}

public class ProgressService(CodemplyDbContext dbContext) : IProgressService
{
    private const int ActivityWindowDays = 84;

    public async Task<ProgressSummary> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow.AddDays(-ActivityWindowDays);

        var roadmapCount = await dbContext.Roadmaps
            .CountAsync(roadmap => roadmap.UserId == userId, cancellationToken);

        var topics = await dbContext.RoadmapTopics
            .AsNoTracking()
            .Where(topic => topic.Roadmap.UserId == userId && !topic.IsChallengeTopic)
            .Select(topic => new { topic.Status, topic.CompletedAt })
            .ToListAsync(cancellationToken);

        var tasks = await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.RoadmapTopic.Roadmap.UserId == userId)
            .Select(task => task.Status)
            .ToListAsync(cancellationToken);

        var quizzes = await dbContext.QuizResults
            .AsNoTracking()
            .Where(quiz => quiz.Task.RoadmapTopic.Roadmap.UserId == userId)
            .Where(quiz => quiz.LearnerAnswer != string.Empty)
            .Select(quiz => new { quiz.IsCorrect, quiz.Timestamp })
            .ToListAsync(cancellationToken);

        var reviews = await dbContext.CodeSnapshots
            .AsNoTracking()
            .Where(snapshot => snapshot.UserId == userId && snapshot.Verdict != null)
            .Select(snapshot => snapshot.CapturedAt)
            .ToListAsync(cancellationToken);

        var turns = await dbContext.ConversationTurns
            .AsNoTracking()
            .Where(turn => turn.UserId == userId && turn.Timestamp >= since)
            .Select(turn => turn.Timestamp)
            .ToListAsync(cancellationToken);

        var stamps = turns
            .Concat(quizzes.Where(quiz => quiz.Timestamp >= since).Select(quiz => quiz.Timestamp))
            .Concat(reviews.Where(captured => captured >= since))
            .Concat(topics
                .Where(topic => topic.CompletedAt >= since)
                .Select(topic => topic.CompletedAt!.Value))
            .ToList();

        var byDay = stamps
            .GroupBy(stamp => DateOnly.FromDateTime(stamp.UtcDateTime))
            .ToDictionary(group => group.Key, group => group.Count());

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);

        var activity = Enumerable.Range(0, ActivityWindowDays)
            .Select(offset => today.AddDays(-(ActivityWindowDays - 1 - offset)))
            .Select(date => new ActivityDay(date, byDay.GetValueOrDefault(date)))
            .ToList();

        var recent = await dbContext.RoadmapTopics
            .AsNoTracking()
            .Where(topic => topic.Roadmap.UserId == userId && topic.Status != TopicStatus.NotStarted)
            .OrderByDescending(topic => topic.CompletedAt ?? DateTimeOffset.MinValue)
            .ThenByDescending(topic => topic.OrderIndex)
            .Take(5)
            .Select(topic => new RecentTopic(
                topic.Id,
                topic.RoadmapId,
                topic.Roadmap.Topic,
                topic.Title,
                topic.Status.ToString(),
                topic.CompletedAt ?? topic.Roadmap.GeneratedAt))
            .ToListAsync(cancellationToken);

        var (current, longest) = Streaks(byDay.Keys, today);

        return new ProgressSummary
        {
            RoadmapCount = roadmapCount,
            TopicCount = topics.Count,
            TopicsCompleted = topics.Count(topic => topic.Status == TopicStatus.Completed),
            TaskCount = tasks.Count,
            TasksCompleted = tasks.Count(status => status == LearningTaskStatus.Completed),
            QuestionsAnswered = quizzes.Count,
            QuestionsCorrect = quizzes.Count(quiz => quiz.IsCorrect),
            CodeReviews = reviews.Count,
            CurrentStreak = current,
            LongestStreak = longest,
            Activity = activity,
            Recent = recent
        };
    }

    private static (int Current, int Longest) Streaks(
        IEnumerable<DateOnly> activeDays, DateOnly today)
    {
        var days = activeDays.ToHashSet();

        if (days.Count == 0)
        {
            return (0, 0);
        }

        var current = 0;
        var cursor = days.Contains(today) ? today : today.AddDays(-1);

        while (days.Contains(cursor))
        {
            current += 1;
            cursor = cursor.AddDays(-1);
        }

        var longest = 0;
        var run = 0;

        foreach (var day in days.Order())
        {
            run = days.Contains(day.AddDays(-1)) ? run + 1 : 1;
            longest = Math.Max(longest, run);
        }

        return (current, longest);
    }
}
