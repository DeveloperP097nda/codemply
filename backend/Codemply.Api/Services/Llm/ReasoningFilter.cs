using System.Text;

namespace Codemply.Api.Services.Llm;

public sealed class ReasoningFilter
{
    private static readonly string[] OpenTags = ["<think>", "<thinking>", "<reason>", "<reasoning>"];

    private static readonly string[] CloseTags =
        ["</think>", "</thinking>", "</reason>", "</reasoning>"];

    private static readonly int LongestTag =
        OpenTags.Concat(CloseTags).Max(tag => tag.Length);

    private readonly StringBuilder _buffer = new();

    private bool _inside;

    public static string Strip(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('<'))
        {
            return text;
        }

        var filter = new ReasoningFilter();

        return (filter.Push(text) + filter.Flush()).TrimStart('\n', '\r', ' ');
    }

    public string Push(string chunk)
    {
        _buffer.Append(chunk);

        var emitted = new StringBuilder();

        while (true)
        {
            var text = _buffer.ToString();

            if (_inside)
            {
                var close = IndexOfAny(text, CloseTags, out var closeLength);

                if (close < 0)
                {
                    Keep(text, Math.Min(text.Length, LongestTag - 1));

                    break;
                }

                _buffer.Remove(0, close + closeLength);
                _inside = false;

                continue;
            }

            var open = IndexOfAny(text, OpenTags, out var openLength);

            if (open >= 0)
            {
                emitted.Append(text, 0, open);
                _buffer.Remove(0, open + openLength);
                _inside = true;

                continue;
            }

            var hold = PartialTagLength(text);

            emitted.Append(text, 0, text.Length - hold);
            Keep(text, hold);

            break;
        }

        return emitted.ToString();
    }

    public string Flush()
    {
        if (_inside)
        {
            _buffer.Clear();

            return string.Empty;
        }

        var remaining = _buffer.ToString();

        _buffer.Clear();

        return remaining;
    }

    private void Keep(string text, int tailLength)
    {
        _buffer.Clear();

        if (tailLength > 0)
        {
            _buffer.Append(text, text.Length - tailLength, tailLength);
        }
    }

    private static int IndexOfAny(string text, string[] tags, out int matchLength)
    {
        var best = -1;

        matchLength = 0;

        foreach (var tag in tags)
        {
            var index = text.IndexOf(tag, StringComparison.OrdinalIgnoreCase);

            if (index >= 0 && (best < 0 || index < best))
            {
                best = index;
                matchLength = tag.Length;
            }
        }

        return best;
    }

    private static int PartialTagLength(string text)
    {
        var maximum = Math.Min(text.Length, LongestTag - 1);

        for (var length = maximum; length > 0; length -= 1)
        {
            var tail = text[^length..];

            if (OpenTags.Concat(CloseTags).Any(tag =>
                    tag.StartsWith(tail, StringComparison.OrdinalIgnoreCase)))
            {
                return length;
            }
        }

        return 0;
    }
}
