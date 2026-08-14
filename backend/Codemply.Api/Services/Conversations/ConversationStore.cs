using Codemply.Api.Data;
using Codemply.Api.Documents;
using Codemply.Api.Services.Llm;
using MongoDB.Driver;

namespace Codemply.Api.Services.Conversations;

public interface IConversationStore
{
    Task<IReadOnlyList<TranscriptTurn>> GetRecentTurnsAsync(
        Guid userId, Guid roadmapTopicId, int limit, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranscriptTurn>> GetTranscriptAsync(
        Guid userId, Guid roadmapTopicId, CancellationToken cancellationToken = default);

    Task<int> AppendAsync(
        Guid userId,
        Guid roadmapTopicId,
        IReadOnlyList<TranscriptTurn> turns,
        CancellationToken cancellationToken = default);

    Task DeleteTopicsAsync(
        Guid userId,
        IReadOnlyList<Guid> roadmapTopicIds,
        CancellationToken cancellationToken = default);
}

public class ConversationStore(MongoContext mongo) : IConversationStore
{
    public async Task<IReadOnlyList<TranscriptTurn>> GetRecentTurnsAsync(
        Guid userId,
        Guid roadmapTopicId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var all = await GetTranscriptAsync(userId, roadmapTopicId, cancellationToken);

        return all.Count <= limit ? all : all.Skip(all.Count - limit).ToList();
    }

    public async Task<IReadOnlyList<TranscriptTurn>> GetTranscriptAsync(
        Guid userId,
        Guid roadmapTopicId,
        CancellationToken cancellationToken = default)
    {
        var document = await mongo.Conversations
            .Find(Filter(userId, roadmapTopicId))
            .FirstOrDefaultAsync(cancellationToken);

        if (document is null)
        {
            return [];
        }

        return document.Messages
            .Select(message => new TranscriptTurn(message.Role, message.Text))
            .ToList();
    }

    public async Task<int> AppendAsync(
        Guid userId,
        Guid roadmapTopicId,
        IReadOnlyList<TranscriptTurn> turns,
        CancellationToken cancellationToken = default)
    {
        var messages = turns.Select(turn => new ConversationMessage
        {
            Role = turn.Role,
            Text = turn.Text,
            Timestamp = DateTimeOffset.UtcNow
        });

        var update = Builders<ConversationDocument>.Update
            .SetOnInsert(document => document.UserId, userId)
            .SetOnInsert(document => document.RoadmapTopicId, roadmapTopicId)
            .PushEach(document => document.Messages, messages);

        var updated = await mongo.Conversations.FindOneAndUpdateAsync(
            Filter(userId, roadmapTopicId),
            update,
            new FindOneAndUpdateOptions<ConversationDocument>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            },
            cancellationToken);

        return updated?.Messages.Count ?? turns.Count;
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

        await mongo.Conversations.DeleteManyAsync(
            Builders<ConversationDocument>.Filter.And(
                Builders<ConversationDocument>.Filter.Eq(document => document.UserId, userId),
                Builders<ConversationDocument>.Filter.In(
                    document => document.RoadmapTopicId, roadmapTopicIds)),
            cancellationToken);
    }

    private static FilterDefinition<ConversationDocument> Filter(Guid userId, Guid roadmapTopicId) =>
        Builders<ConversationDocument>.Filter.And(
            Builders<ConversationDocument>.Filter.Eq(document => document.UserId, userId),
            Builders<ConversationDocument>.Filter.Eq(
                document => document.RoadmapTopicId, roadmapTopicId));
}
