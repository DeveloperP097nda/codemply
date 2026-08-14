using Codemply.Api.Data;
using Codemply.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Services.Conversations;

public class SqlLearnerMemoryStore(CodemplyDbContext dbContext) : ILearnerMemoryStore
{
    public async Task<string?> GetRollingSummaryAsync(
        Guid userId,
        Guid roadmapId,
        CancellationToken cancellationToken = default) =>
        await dbContext.LearnerMemoryEntries
            .AsNoTracking()
            .Where(entry => entry.UserId == userId && entry.RoadmapId == roadmapId)
            .Select(entry => entry.RollingSummary)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task DeleteAsync(
        Guid userId, Guid roadmapId, CancellationToken cancellationToken = default) =>
        await dbContext.LearnerMemoryEntries
            .Where(entry => entry.UserId == userId && entry.RoadmapId == roadmapId)
            .ExecuteDeleteAsync(cancellationToken);

    public async Task SetRollingSummaryAsync(
        Guid userId,
        Guid roadmapId,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var entry = await dbContext.LearnerMemoryEntries
            .FirstOrDefaultAsync(
                entry => entry.UserId == userId && entry.RoadmapId == roadmapId,
                cancellationToken);

        if (entry is null)
        {
            dbContext.LearnerMemoryEntries.Add(new LearnerMemoryEntry
            {
                UserId = userId,
                RoadmapId = roadmapId,
                RollingSummary = summary,
                LastUpdated = DateTimeOffset.UtcNow
            });
        }
        else
        {
            entry.RollingSummary = summary;
            entry.LastUpdated = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
