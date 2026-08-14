using System.Text.Json.Serialization;

namespace Codemply.Api.Entities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SubscriptionTier
{
    Free = 0,
    Pro = 1
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LlmProvider
{
    Anthropic = 0,
    OpenAI = 1,
    Gemini = 2,
    Groq = 3,
    Local = 4
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LocalLlmRuntime
{
    Ollama = 0,
    LmStudio = 1,
    Bionic = 2,
    Custom = 3
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RoadmapSourceType
{
    Resume = 0,
    Manual = 1
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RoadmapStatus
{
    Active = 0,
    Completed = 1,
    Archived = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LearnerStage
{
    Beginner = 0,
    Some = 1,
    Experienced = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TeachingStyle
{
    Balanced = 0,
    MoreTheory = 1,
    MoreCode = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProjectMode
{
    None = 0,
    Existing = 1,
    Scaffold = 2,
    FromScratch = 3
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChallengeLevel
{
    Intermediate = 0,
    Moderate = 1,
    Hard = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TopicStatus
{
    NotStarted = 0,
    InProgress = 1,
    Completed = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VerificationType
{
    CodeCheck = 0,
    Quiz = 1,
    Both = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LearningTaskStatus
{
    NotStarted = 0,
    InProgress = 1,
    AwaitingReview = 2,
    Completed = 3
}
