namespace Codemply.Api.Options;

public enum ConversationStoreProvider
{
    SqlServer = 0,
    MongoDb = 1
}

public class StorageOptions
{
    public const string SectionName = "Storage";

    public ConversationStoreProvider ConversationStore { get; set; } =
        ConversationStoreProvider.SqlServer;
}
