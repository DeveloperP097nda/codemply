using Codemply.Api.Entities;

namespace Codemply.Api.Services.Llm;

public record LlmCredential(
    LlmProvider Provider, string ApiKey, string? Model = null, string? BaseUrl = null);

public record LocalRuntimeProfile(
    LocalLlmRuntime Runtime, string DisplayName, string DefaultBaseUrl, string Hint);

public record LlmProviderProfile
{
    public required LlmProvider Provider { get; init; }

    public required string DisplayName { get; init; }

    public string? BaseUrl { get; init; }

    public required string DefaultModel { get; init; }

    public string? DefaultSummaryModel { get; init; }

    public required bool EnforcesJsonSchema { get; init; }

    public required string ConsoleUrl { get; init; }

    public int? MaxOutputTokens { get; init; }
}

public static class LlmProviders
{
    private static readonly Dictionary<LlmProvider, LlmProviderProfile> Profiles = new()
    {
        [LlmProvider.Anthropic] = new LlmProviderProfile
        {
            Provider = LlmProvider.Anthropic,
            DisplayName = "Anthropic",
            BaseUrl = null,
            DefaultModel = "claude-opus-5",
            DefaultSummaryModel = "claude-haiku-4-5",
            EnforcesJsonSchema = true,
            ConsoleUrl = "https://console.anthropic.com/settings/keys",
        },

        [LlmProvider.Gemini] = new LlmProviderProfile
        {
            Provider = LlmProvider.Gemini,
            DisplayName = "Google Gemini",

            BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai",
            DefaultModel = "gemini-2.5-flash",
            EnforcesJsonSchema = true,
            ConsoleUrl = "https://aistudio.google.com/apikey",
        },

        [LlmProvider.Groq] = new LlmProviderProfile
        {
            Provider = LlmProvider.Groq,
            DisplayName = "Groq",
            BaseUrl = "https://api.groq.com/openai/v1",
            DefaultModel = "llama-3.3-70b-versatile",

            EnforcesJsonSchema = false,
            ConsoleUrl = "https://console.groq.com/keys",
            MaxOutputTokens = 4000,
        },

        [LlmProvider.OpenAI] = new LlmProviderProfile
        {
            Provider = LlmProvider.OpenAI,
            DisplayName = "OpenAI",
            BaseUrl = "https://api.openai.com/v1",
            DefaultModel = "gpt-4.1",
            EnforcesJsonSchema = true,
            ConsoleUrl = "https://platform.openai.com/api-keys",
        },

        [LlmProvider.Local] = new LlmProviderProfile
        {
            Provider = LlmProvider.Local,
            DisplayName = "Local model",
            BaseUrl = null,
            DefaultModel = string.Empty,
            EnforcesJsonSchema = false,
            ConsoleUrl = "https://ollama.com/download",
        },
    };

    private static readonly LocalRuntimeProfile[] LocalRuntimes =
    [
        new(LocalLlmRuntime.Ollama, "Ollama", "http://localhost:11434/v1",
            "Run: ollama serve. Pull a model first, for example ollama pull qwen2.5-coder:14b"),

        new(LocalLlmRuntime.LmStudio, "LM Studio", "http://localhost:1234/v1",
            "Start the local server from the Developer tab, then load a model."),

        new(LocalLlmRuntime.Bionic, "Bionic", "http://localhost:3000/v1",
            "Use the API endpoint shown in your Bionic deployment."),

        new(LocalLlmRuntime.Custom, "Something else", "http://localhost:8080/v1",
            "Any server that speaks the OpenAI chat completions format."),
    ];

    public static IReadOnlyList<LocalRuntimeProfile> Runtimes => LocalRuntimes;

    public static LocalRuntimeProfile RuntimeFor(LocalLlmRuntime runtime) =>
        LocalRuntimes.First(profile => profile.Runtime == runtime);

    public static LlmProviderProfile For(LlmProvider provider) => Profiles[provider];

    public static IReadOnlyCollection<LlmProviderProfile> All =>
        [.. Profiles.Values.Where(profile => profile.Provider != LlmProvider.Local)];

    public static bool UsesOpenAiWireFormat(LlmProvider provider) => provider != LlmProvider.Anthropic;
}
