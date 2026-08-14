using System.Text.Json;

namespace Codemply.Api.Services.Llm;

public static class JsonPayload
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static bool TryParse<T>(string reply, out T? result)
    {
        result = default;

        var json = Isolate(reply);

        if (json is null)
        {
            return false;
        }

        try
        {
            result = JsonSerializer.Deserialize<T>(json, Options);
            return result is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? Isolate(string reply)
    {
        var start = reply.IndexOf('{');

        if (start < 0)
        {
            return null;
        }

        var depth = 0;
        var inString = false;
        var escaped = false;

        for (var index = start; index < reply.Length; index++)
        {
            var character = reply[index];

            if (escaped)
            {
                escaped = false;
                continue;
            }

            if (character == '\\' && inString)
            {
                escaped = true;
                continue;
            }

            if (character == '"')
            {
                inString = !inString;
                continue;
            }

            if (inString) continue;

            if (character == '{') depth++;
            else if (character == '}' && --depth == 0) return reply[start..(index + 1)];
        }

        return null;
    }
}
