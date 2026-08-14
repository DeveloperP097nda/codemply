using Codemply.Api.Documents;
using MongoDB.Driver;

namespace Codemply.Api.Data;

public class MongoIndexInitializer(
    IServiceProvider services, ILogger<MongoIndexInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var mongo = scope.ServiceProvider.GetRequiredService<MongoContext>();

        try
        {
            await mongo.Conversations.Indexes.CreateOneAsync(
                new CreateIndexModel<ConversationDocument>(
                    Builders<ConversationDocument>.IndexKeys
                        .Ascending(document => document.UserId)
                        .Ascending(document => document.RoadmapTopicId),
                    new CreateIndexOptions { Name = "user_topic", Unique = true }),
                cancellationToken: cancellationToken);

            await mongo.LearnerMemory.Indexes.CreateOneAsync(
                new CreateIndexModel<LearnerMemoryDocument>(
                    Builders<LearnerMemoryDocument>.IndexKeys
                        .Ascending(document => document.UserId)
                        .Ascending(document => document.RoadmapId),
                    new CreateIndexOptions { Name = "user_roadmap", Unique = true }),
                cancellationToken: cancellationToken);

            await mongo.CodeSnapshots.Indexes.CreateOneAsync(
                new CreateIndexModel<CodeSnapshotDocument>(
                    Builders<CodeSnapshotDocument>.IndexKeys
                        .Ascending(document => document.UserId)
                        .Ascending(document => document.TaskId)
                        .Descending(document => document.Timestamp),
                    new CreateIndexOptions { Name = "user_task_recent" }),
                cancellationToken: cancellationToken);

            logger.LogInformation("MongoDB indexes ensured");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not ensure MongoDB indexes");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
