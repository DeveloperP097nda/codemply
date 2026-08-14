using Codemply.Api.Documents;
using Codemply.Api.Options;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Codemply.Api.Data;

public class MongoContext
{
    private readonly IMongoDatabase _database;

    public MongoContext(IMongoClient client, IOptions<MongoDbOptions> options)
    {
        _database = client.GetDatabase(options.Value.DatabaseName);
    }

    public IMongoDatabase Database => _database;

    public IMongoCollection<ConversationDocument> Conversations =>
        _database.GetCollection<ConversationDocument>("conversations");

    public IMongoCollection<CodeSnapshotDocument> CodeSnapshots =>
        _database.GetCollection<CodeSnapshotDocument>("code_snapshots");

    public IMongoCollection<LearnerMemoryDocument> LearnerMemory =>
        _database.GetCollection<LearnerMemoryDocument>("learner_memory");
}
