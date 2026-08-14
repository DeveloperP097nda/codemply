using System.Text.RegularExpressions;

namespace Codemply.CompanionAgent;

public class IgnoreRules
{
    private static readonly string[] AlwaysIgnoredDirectories =
    [
        ".git", ".svn", ".hg", "node_modules", "bin", "obj", "dist", "build", "out",
        ".next", ".nuxt", ".venv", "venv", "__pycache__", ".idea", ".vs", ".vscode",
        "target", "vendor", "Pods", ".gradle", ".terraform", "coverage", ".cache",
    ];

    private static readonly string[] SecretPatterns =
    [
        @"^\.env($|\.)", @"\.pem$", @"\.key$", @"\.pfx$", @"\.p12$", @"\.keystore$",
        @"^id_rsa", @"^id_ed25519", @"^\.npmrc$", @"^\.netrc$", @"^credentials$",
        @"secrets?\.(json|ya?ml|toml|ini|txt)$", @"\.pgpass$", @"^\.aws$", @"appsettings\..*\.json$",
    ];

    private static readonly Regex[] Secrets =
        [.. SecretPatterns.Select(pattern => new Regex(pattern, RegexOptions.IgnoreCase))];

    private readonly List<Regex> _gitignore = [];

    public IgnoreRules(string root)
    {
        Load(Path.Combine(root, ".gitignore"));
    }

    public int GitignoreRuleCount => _gitignore.Count;

    public bool IgnoresDirectory(string name, string relativePath) =>
        AlwaysIgnoredDirectories.Contains(name, StringComparer.OrdinalIgnoreCase) ||
        Matches($"{relativePath}/");

    public bool IsSecret(string name) => Secrets.Any(pattern => pattern.IsMatch(name));

    public bool IgnoresFile(string name, string relativePath) =>
        IsSecret(name) || Matches(relativePath);

    private bool Matches(string relativePath) =>
        _gitignore.Any(pattern => pattern.IsMatch(relativePath));

    private void Load(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();

            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith('!'))
            {
                continue;
            }

            var expression = Translate(line.TrimStart('/').TrimEnd('/'));

            if (expression is not null)
            {
                _gitignore.Add(new Regex(expression, RegexOptions.IgnoreCase));
            }
        }
    }

    private static string? Translate(string pattern)
    {
        if (pattern.Length == 0)
        {
            return null;
        }

        var builder = new System.Text.StringBuilder("(^|/)");

        for (var index = 0; index < pattern.Length; index += 1)
        {
            var character = pattern[index];

            if (character == '*')
            {
                if (index + 1 < pattern.Length && pattern[index + 1] == '*')
                {
                    builder.Append(".*");
                    index += 1;
                }
                else
                {
                    builder.Append("[^/]*");
                }
            }
            else if (character == '?')
            {
                builder.Append("[^/]");
            }
            else
            {
                builder.Append(Regex.Escape(character.ToString()));
            }
        }

        builder.Append("($|/)");

        return builder.ToString();
    }
}
