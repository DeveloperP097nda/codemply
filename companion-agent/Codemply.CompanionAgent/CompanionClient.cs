using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Codemply.CompanionAgent;

public record PairResult(
    [property: JsonPropertyName("deviceId")] Guid DeviceId,
    [property: JsonPropertyName("token")] string Token,
    [property: JsonPropertyName("deviceName")] string DeviceName);

public class CompanionClient(AgentSettings settings)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(settings.ApiBaseUrl.TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromMinutes(2),
    };

    public async Task<PairResult?> PairAsync(string code, string deviceName)
    {
        var response = await _http.PostAsJsonAsync(
            "api/companion/pair", new { code, deviceName }, Json);

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"  Pairing failed: {await ReadErrorAsync(response)}");

            return null;
        }

        return await response.Content.ReadFromJsonAsync<PairResult>(Json);
    }

    public Task<bool> SendDiffAsync(
        Guid topicId, Guid? taskId, CapturedDiff diff, string watchedPath) =>
        PostAsync("api/companion/diffs", new
        {
            roadmapTopicId = topicId,
            taskId,
            diff = diff.Diff,
            filePaths = diff.FilePaths,
            watchedPath,
        });

    public Task<bool> SendScanAsync(Guid roadmapId, ProjectScan scan) =>
        PostAsync("api/companion/scan", new
        {
            roadmapId,
            files = scan.Files,
            manifests = scan.Manifests,
            looksEmpty = scan.LooksEmpty,
        });

    public Task<bool> SendScaffoldResultAsync(Guid roadmapId, IReadOnlyList<string> written) =>
        PostAsync("api/companion/scaffold-result", new { roadmapId, written });

    private async Task<bool> PostAsync(string path, object payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(payload, options: Json),
        };

        request.Headers.Add("X-Companion-Token", settings.Token);

        var response = await _http.SendAsync(request);

        if (response.IsSuccessStatusCode)
        {
            return true;
        }

        Console.WriteLine($"  Upload failed: {await ReadErrorAsync(response)}");

        return false;
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        try
        {
            using var document = JsonDocument.Parse(body);

            return document.RootElement.TryGetProperty("error", out var error)
                ? error.GetString() ?? body
                : body;
        }
        catch (JsonException)
        {
            return $"{(int)response.StatusCode} {response.ReasonPhrase}";
        }
    }
}
