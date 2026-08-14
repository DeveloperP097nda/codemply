using System.Text;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace Codemply.CompanionAgent;

public record CapturedDiff(string Diff, IReadOnlyList<string> FilePaths);

public record ProjectScan(
    IReadOnlyList<string> Files, string Manifests, int FileCount, bool LooksEmpty);

public class ProjectSnapshot(string root)
{
    private const long MaxFileBytes = 256 * 1024;

    private const int MaxDiffCharacters = 120_000;

    private const int MaxScanFiles = 400;

    private static readonly string[] TextExtensions =
    [
        ".cs", ".ts", ".tsx", ".js", ".jsx", ".mjs", ".cjs", ".py", ".rb", ".go", ".rs",
        ".java", ".kt", ".swift", ".c", ".h", ".cpp", ".hpp", ".cc", ".m", ".php", ".sql",
        ".html", ".css", ".scss", ".sass", ".less", ".vue", ".svelte", ".json", ".yaml",
        ".yml", ".toml", ".xml", ".md", ".txt", ".sh", ".ps1", ".bat", ".ini",
        ".gradle", ".proto", ".graphql", ".razor", ".cshtml", ".csproj", ".sln", ".slnx",
    ];

    private static readonly string[] ManifestNames =
    [
        "package.json", "requirements.txt", "pyproject.toml", "go.mod", "Cargo.toml",
        "pom.xml", "build.gradle", "Gemfile", "composer.json", "README.md",
    ];

    private Dictionary<string, string> _baseline = new(StringComparer.OrdinalIgnoreCase);

    public string Root { get; } = root;

    public bool HasBaseline { get; private set; }

    public void Anchor()
    {
        _baseline = Read();
        HasBaseline = true;
    }

    public CapturedDiff Capture()
    {
        var current = Read();

        if (!HasBaseline)
        {
            _baseline = current;
            HasBaseline = true;

            return new CapturedDiff(string.Empty, []);
        }

        var builder = new StringBuilder();
        var changed = new List<string>();

        foreach (var path in current.Keys.Union(_baseline.Keys).OrderBy(path => path))
        {
            _baseline.TryGetValue(path, out var before);
            current.TryGetValue(path, out var after);

            if (before == after)
            {
                continue;
            }

            changed.Add(path);

            builder.AppendLine($"--- a/{path}");
            builder.AppendLine($"+++ b/{path}");
            builder.AppendLine(BuildHunks(before ?? string.Empty, after ?? string.Empty));

            if (builder.Length > MaxDiffCharacters)
            {
                builder.AppendLine("... diff truncated ...");

                break;
            }
        }

        return new CapturedDiff(builder.ToString().TrimEnd(), changed);
    }

    public ProjectScan Scan()
    {
        var rules = new IgnoreRules(Root);
        var files = new List<string>();
        var manifests = new StringBuilder();

        foreach (var file in Walk(new DirectoryInfo(Root), rules))
        {
            var relative = Relative(file);

            files.Add(relative);

            if (files.Count > MaxScanFiles)
            {
                break;
            }

            if (!ManifestNames.Contains(file.Name, StringComparer.OrdinalIgnoreCase) ||
                file.Length > MaxFileBytes)
            {
                continue;
            }

            try
            {
                manifests.AppendLine($"--- {relative} ---");
                manifests.AppendLine(File.ReadAllText(file.FullName));
                manifests.AppendLine();
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        files.Sort(StringComparer.OrdinalIgnoreCase);

        return new ProjectScan(files, manifests.ToString(), files.Count, files.Count == 0);
    }

    public IReadOnlyList<string> Write(IReadOnlyDictionary<string, string> files)
    {
        var written = new List<string>();

        foreach (var (relative, contents) in files)
        {
            var normalised = relative.Replace('\\', '/').TrimStart('/');

            if (normalised.Contains("..", StringComparison.Ordinal))
            {
                continue;
            }

            var target = Path.GetFullPath(Path.Combine(Root, normalised));

            if (!target.StartsWith(Path.GetFullPath(Root), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, contents);

            written.Add(normalised);
        }

        return written;
    }

    private string Relative(FileInfo file) =>
        Path.GetRelativePath(Root, file.FullName).Replace('\\', '/');

    private static string BuildHunks(string before, string after)
    {
        var diff = InlineDiffBuilder.Diff(before, after);
        var builder = new StringBuilder();

        var line = 0;
        var lastPrinted = -10;

        foreach (var piece in diff.Lines)
        {
            line += 1;

            var marker = piece.Type switch
            {
                ChangeType.Inserted => '+',
                ChangeType.Deleted => '-',
                _ => ' ',
            };

            if (marker == ' ')
            {
                continue;
            }

            if (line - lastPrinted > 4)
            {
                builder.AppendLine($"@@ line {line} @@");
            }

            builder.AppendLine($"{marker}{piece.Text}");
            lastPrinted = line;
        }

        return builder.ToString().TrimEnd();
    }

    private Dictionary<string, string> Read()
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(Root))
        {
            return files;
        }

        var rules = new IgnoreRules(Root);

        foreach (var file in Walk(new DirectoryInfo(Root), rules))
        {
            try
            {
                if (file.Length > MaxFileBytes || !IsText(file))
                {
                    continue;
                }

                files[Relative(file)] = File.ReadAllText(file.FullName);
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        return files;
    }

    private IEnumerable<FileInfo> Walk(DirectoryInfo directory, IgnoreRules rules)
    {
        IEnumerable<FileSystemInfo> entries;

        try
        {
            entries = directory.EnumerateFileSystemInfos();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var entry in entries)
        {
            if (entry is DirectoryInfo child)
            {
                var relative = Path.GetRelativePath(Root, child.FullName).Replace('\\', '/');

                if (rules.IgnoresDirectory(child.Name, relative))
                {
                    continue;
                }

                foreach (var nested in Walk(child, rules))
                {
                    yield return nested;
                }
            }
            else if (entry is FileInfo file)
            {
                var relative = Path.GetRelativePath(Root, file.FullName).Replace('\\', '/');

                if (!rules.IgnoresFile(file.Name, relative))
                {
                    yield return file;
                }
            }
        }
    }

    private static bool IsText(FileInfo file) =>
        TextExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase);
}
