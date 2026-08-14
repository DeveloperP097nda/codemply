using Codemply.Api.Data;
using Codemply.Api.Documents;
using MongoDB.Driver;

namespace Codemply.Api.Services.Conversations;

public interface ILearnerMemoryStore
{
    Task<string?> GetRollingSummaryAsync(
        Guid userId, Guid roadmapId, CancellationToken cancellationToken = default);

    Task SetRollingSummaryAsync(
        Guid userId, Guid roadmapId, string summary, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid userId, Guid roadmapId, CancellationToken cancellationToken = default);
}

public class LearnerMemoryStore(MongoContext mongo) : ILearnerMemoryStore
{
    public async Task<string?> GetRollingSummaryAsync(
        Guid userId,
        Guid roadmapId,
        CancellationToken cancellationToken = default)
    {
        var document = await mongo.LearnerMemory
            .Find(Filter(userId, roadmapId))
            .FirstOrDefaultAsync(cancellationToken);

        return document?.RollingSummary;
    }

    public async Task SetRollingSummaryAsync(
        Guid userId,
        Guid roadmapId,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var update = Builders<LearnerMemoryDocument>.Update
            .SetOnInsert(document => document.UserId, userId)
            .SetOnInsert(document => document.RoadmapId, roadmapId)
            .Set(document => document.RollingSummary, summary)
            .Set(document => document.LastUpdated, DateTimeOffset.UtcNow);

        await mongo.LearnerMemory.UpdateOneAsync(
            Filter(userId, roadmapId),
            update,
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }

    public async Task DeleteAsync(
        Guid userId, Guid roadmapId, CancellationToken cancellationToken = default) =>
        await mongo.LearnerMemory.DeleteManyAsync(
            Filter(userId, roadmapId), cancellationToken);

    private static FilterDefinition<LearnerMemoryDocument> Filter(Guid userId, Guid roadmapId) =>
        Builders<LearnerMemoryDocument>.Filter.And(
            Builders<LearnerMemoryDocument>.Filter.Eq(document => document.UserId, userId),
            Builders<LearnerMemoryDocument>.Filter.Eq(document => document.RoadmapId, roadmapId));
}
