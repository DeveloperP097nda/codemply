using System.Collections.Concurrent;
using Codemply.CompanionAgent;
using Microsoft.AspNetCore.SignalR.Client;

var settings = AgentSettings.Load();

Console.WriteLine();
Console.WriteLine("  Codemply companion");
Console.WriteLine("  ------------------");
Console.WriteLine();

if (args.Contains("--reset"))
{
    settings = new AgentSettings();
    settings.Save();

    Console.WriteLine("  Cleared the saved pairing.");
    Console.WriteLine();
}

var baseUrlArgument = ArgumentValue(args, "--api");

if (baseUrlArgument is not null)
{
    settings.ApiBaseUrl = baseUrlArgument;
    settings.Save();
}

var client = new CompanionClient(settings);

if (!settings.IsPaired && !await PairAsync())
{
    return 1;
}

var projects = new ConcurrentDictionary<string, ProjectSnapshot>(StringComparer.OrdinalIgnoreCase);

ProjectSnapshot ProjectFor(string path) =>
    projects.GetOrAdd(path, key => new ProjectSnapshot(key));

var hubUrl = settings.ApiBaseUrl.TrimEnd('/') + "/hubs/companion";

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options => options.Headers.Add("X-Companion-Token", settings.Token!))
    .WithAutomaticReconnect()
    .Build();

connection.On<Guid, string>("AnchorBaseline", (roadmapId, path) =>
{
    if (!Directory.Exists(path))
    {
        Console.WriteLine($"  [{Now()}] Cannot watch {path} — it does not exist.");

        return;
    }

    var project = ProjectFor(path);
    project.Anchor();

    Console.WriteLine($"  [{Now()}] Watching {path} from now.");
});

connection.On<Guid, string>("ScanProject", async (roadmapId, path) =>
{
    Console.WriteLine($"  [{Now()}] Reading your project at {path}");

    if (!Directory.Exists(path))
    {
        Console.WriteLine("  That folder does not exist.");

        await client.SendScanAsync(roadmapId, new ProjectScan([], string.Empty, 0, true));

        return;
    }

    var scan = ProjectFor(path).Scan();

    Console.WriteLine($"  Sending a listing of {scan.FileCount} files. No file contents leave "
        + "your machine except manifests and the readme.");

    await client.SendScanAsync(roadmapId, scan);
});

connection.On<Guid, string, Dictionary<string, string>>(
    "ScaffoldProject",
    async (roadmapId, path, files) =>
    {
        Console.WriteLine($"  [{Now()}] Writing {files.Count} starter files into {path}");

        Directory.CreateDirectory(path);

        var project = ProjectFor(path);
        var written = project.Write(files);

        foreach (var file in written.Take(15))
        {
            Console.WriteLine($"    {file}");
        }

        project.Anchor();

        await client.SendScaffoldResultAsync(roadmapId, written);

        Console.WriteLine("  Done.");
        Console.WriteLine();
    });

connection.On<Guid, Guid?, string?>("CaptureDiff", async (topicId, taskId, path) =>
{
    if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
    {
        Console.WriteLine($"  [{Now()}] Asked for changes but no folder is set for this roadmap.");

        await client.SendDiffAsync(
            topicId, taskId, new CapturedDiff("(no project folder)", []), path ?? string.Empty);

        return;
    }

    Console.WriteLine($"  [{Now()}] The web app asked for your changes.");

    var project = ProjectFor(path);
    var captured = project.Capture();

    if (captured.FilePaths.Count == 0)
    {
        Console.WriteLine("  Nothing has changed since your last review.");

        await client.SendDiffAsync(
            topicId, taskId, new CapturedDiff("(no changes since the last review)", []), path);

        return;
    }

    Console.WriteLine($"  Sending {captured.FilePaths.Count} changed file(s):");

    foreach (var file in captured.FilePaths.Take(10))
    {
        Console.WriteLine($"    {file}");
    }

    if (captured.FilePaths.Count > 10)
    {
        Console.WriteLine($"    and {captured.FilePaths.Count - 10} more");
    }

    if (await client.SendDiffAsync(topicId, taskId, captured, path))
    {
        project.Anchor();

        Console.WriteLine("  Sent.");
    }

    Console.WriteLine();
});

connection.Reconnected += _ =>
{
    Console.WriteLine($"  [{Now()}] Reconnected.");

    return Task.CompletedTask;
};

connection.Closed += _ =>
{
    Console.WriteLine($"  [{Now()}] Disconnected. Retrying...");

    return Task.CompletedTask;
};

try
{
    await connection.StartAsync();
}
catch (Exception exception)
{
    Console.WriteLine($"  Could not connect: {exception.Message}");
    Console.WriteLine($"  Is the backend running at {settings.ApiBaseUrl}?");

    return 1;
}

Console.WriteLine($"  Connected as \"{settings.DeviceName}\".");
Console.WriteLine();
Console.WriteLine("  Nothing is uploaded until you ask for it in the web app.");
Console.WriteLine("  Secrets and anything in .gitignore are never read.");
Console.WriteLine("  Leave this running. Ctrl+C to stop.");
Console.WriteLine();

using var quit = new ManualResetEventSlim();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    quit.Set();
};

quit.Wait();

await connection.StopAsync();

Console.WriteLine("  Stopped.");

return 0;

static string Now() => DateTime.Now.ToString("HH:mm:ss");

async Task<bool> PairAsync()
{
    Console.WriteLine("  Open Codemply in your browser, go to Settings, and start pairing.");
    Console.Write("  Pairing code: ");

    var code = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(code))
    {
        Console.WriteLine("  No code entered.");

        return false;
    }

    var result = await client.PairAsync(code, Environment.MachineName);

    if (result is null)
    {
        return false;
    }

    settings.Token = result.Token;
    settings.DeviceName = result.DeviceName;
    settings.Save();

    Console.WriteLine($"  Paired as \"{result.DeviceName}\".");
    Console.WriteLine();

    return true;
}

static string? ArgumentValue(string[] arguments, string name)
{
    var index = Array.IndexOf(arguments, name);

    return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
}
