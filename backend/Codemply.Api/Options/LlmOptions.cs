using System.ComponentModel.DataAnnotations;

namespace Codemply.Api.Options;

public class LlmOptions
{
    public const string SectionName = "Llm";

    public Dictionary<string, string> ModelOverrides { get; set; } = [];

    public Dictionary<string, string> SummaryModelOverrides { get; set; } = [];

    [Range(1024, 128000)]
    public int MaxTokens { get; set; } = 16000;

    [Range(512, 32000)]
    public int TutorMaxTokens { get; set; } = 4000;

    [Range(256, 8000)]
    public int SummaryMaxTokens { get; set; } = 1000;

    [Range(2, 40)]
    public int RecentMessageWindow { get; set; } = 8;

    [Range(2, 100)]
    public int SummaryRefreshInterval { get; set; } = 10;
}
