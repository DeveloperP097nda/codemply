using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Services.Llm;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Conversations;

public class SqlConversationStore(CodemplyDbContext dbContext) : IConversationStore
{
    public async Task<IReadOnlyList<TranscriptTurn>> GetRecentTurnsAsync(
        Guid userId,
        Guid roadmapTopicId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var turns = await Query(userId, roadmapTopicId)
            .OrderByDescending(turn => turn.Sequence)
            .Take(limit)
            .Select(turn => new TranscriptTurn(turn.Role, turn.Text))
            .ToListAsync(cancellationToken);

        turns.Reverse();

        return turns;
    }

    public async Task<IReadOnlyList<TranscriptTurn>> GetTranscriptAsync(
        Guid userId,
        Guid roadmapTopicId,
        CancellationToken cancellationToken = default) =>
        await Query(userId, roadmapTopicId)
            .OrderBy(turn => turn.Sequence)
            .Select(turn => new TranscriptTurn(turn.Role, turn.Text))
            .ToListAsync(cancellationToken);

    public async Task<int> AppendAsync(
        Guid userId,
        Guid roadmapTopicId,
        IReadOnlyList<TranscriptTurn> turns,
        CancellationToken cancellationToken = default)
    {
        var lastSequence = await Query(userId, roadmapTopicId)
            .Select(turn => (int?)turn.Sequence)
            .MaxAsync(cancellationToken) ?? -1;

        var timestamp = DateTimeOffset.UtcNow;

        dbContext.ConversationTurns.AddRange(turns.Select((turn, index) => new ConversationTurn
        {
            UserId = userId,
            RoadmapTopicId = roadmapTopicId,
            Sequence = lastSequence + 1 + index,
            Role = turn.Role,
            Text = turn.Text,
            Timestamp = timestamp
        }));

        await dbContext.SaveChangesAsync(cancellationToken);

        return lastSequence + 1 + turns.Count;
    }

    public async Task DeleteTopicsAsync(
        Guid userId,
        IReadOnlyList<Guid> roadmapTopicIds,
        CancellationToken cancellationToken = default)
    {
        if (roadmapTopicIds.Count == 0)
        {
            return;
        }

        await dbContext.ConversationTurns
            .Where(turn => turn.UserId == userId && roadmapTopicIds.Contains(turn.RoadmapTopicId))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private IQueryable<ConversationTurn> Query(Guid userId, Guid roadmapTopicId) =>
        dbContext.ConversationTurns
            .AsNoTracking()
            .Where(turn => turn.UserId == userId && turn.RoadmapTopicId == roadmapTopicId);
}
