using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace Dracarys.Fakes.Tests.Support;

/// <summary>An automation built from a clean copy of its folder.</summary>
public sealed record BuiltAutomation(string Name, string Version, string Source, string Dll, ProcessOutcome Build);

/// <summary>A run of an automation: exit code, result file and output.</summary>
public sealed record AutomationRun(int ExitCode, JsonObject? Result, ProcessOutcome Process)
{
    public JsonNode? Data => Result?["data"];

    public string? FailureCode => Result?["failure"]?["code"]?.GetValue<string>();
}

/// <summary>
/// Builds the reference automations as Drogon does, once per test run: a copy of the automation
/// folder alone (without bin/ and obj/), built with the installed SDK, with warnings as errors.
/// Version B is the copy of version A with the patch of the fixture applied by git apply.
/// The automations target net8.0, and this host has no .NET 8 runtime: the tests run them with
/// DOTNET_ROLL_FORWARD=Major, on the newest runtime installed. This is a test-only setting; the
/// real .NET 8 runtime runs them in the container image of Phase 05.
/// </summary>
public static class Automations
{
    static readonly string Root = Path.Combine(Path.GetTempPath(), "dracarys-fakes-tests", $"automations-{Guid.NewGuid():N}");
    static readonly ConcurrentDictionary<string, Lazy<Task<BuiltAutomation>>> Builds = new();

    static Automations() => AppDomain.CurrentDomain.ProcessExit += (_, _) =>
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The folder stays in the temporary folder.
        }
    };

    public static Task<BuiltAutomation> ExtractOrdersA() => Get("extract-orders", "A");

    public static Task<BuiltAutomation> ExtractOrdersB() => Get("extract-orders", "B");

    public static Task<BuiltAutomation> Audit() => Get("extract-orders-audit", "A");

    /// <summary>The .NET Framework automation; it builds here with the reference assemblies package but runs only on Windows.</summary>
    public static Task<BuiltAutomation> WinForms() => Get("extract-orders-winforms", "A");

    static Task<BuiltAutomation> Get(string name, string version) =>
        Builds.GetOrAdd($"{name}@{version}", _ => new Lazy<Task<BuiltAutomation>>(() => BuildAsync(name, version))).Value;

    static async Task<BuiltAutomation> BuildAsync(string name, string version)
    {
        var tree = Path.Combine(Root, $"{name}-{version}");
        var source = Path.Combine(tree, "automations", name);
        CopyFolder(Path.Combine(Sources.Automations, name), source);

        if (version == "B")
        {
            var patch = Path.Combine(Root, $"{name}-{version}.diff");
            await File.WriteAllTextAsync(patch, FixtureDocument.Patch);
            await GitCli.MustAsync(tree, null, "apply", patch);
        }

        var manifest = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(source, "dracarys.json")))!;
        var project = Path.Combine(source, manifest.Text("project"));
        var output = Path.Combine(tree, "out");

        var build = await Processes.RunAsync(
            Processes.Dotnet,
            ["build", project, "-c", "Release", "-o", output, "-warnaserror", "--disable-build-servers", "-nodeReuse:false", "-v:minimal"],
            tree,
            timeout: TimeSpan.FromMinutes(5),
            prepare: Processes.CleanDotnetEnvironment);

        if (build.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet build of {name} ({version}) failed:\n{build.Output}");
        }

        var assembly = Path.GetFileNameWithoutExtension(project);
        var dll = Path.Combine(output, $"{assembly}.dll");
        var exe = Path.Combine(output, $"{assembly}.exe");
        return new BuiltAutomation(name, version, source, File.Exists(dll) ? dll : exe, build);
    }

    /// <summary>
    /// Runs a built Console automation as Drogon does: the parameters file, the result file and
    /// DRACARYS_TARGET_URL.
    /// </summary>
    public static async Task<AutomationRun> RunAsync(
        BuiltAutomation automation,
        string? targetUrl,
        JsonObject parameters,
        IReadOnlyDictionary<string, string?>? environment = null,
        TimeSpan? timeout = null)
    {
        var work = Path.Combine(Root, "runs", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        var parametersFile = Path.Combine(work, "parameters.json");
        var resultFile = Path.Combine(work, "result.json");
        await File.WriteAllTextAsync(parametersFile, parameters.ToJsonString());

        var variables = new Dictionary<string, string?>
        {
            ["DRACARYS_TARGET_URL"] = targetUrl,
            ["DRACARYS_TARGET_TIMEOUT_SECONDS"] = null,
            ["DOTNET_ROLL_FORWARD"] = "Major",
        };

        foreach (var (name, value) in environment ?? new Dictionary<string, string?>())
        {
            variables[name] = value;
        }

        var process = await Processes.RunAsync(
            Processes.Dotnet,
            [automation.Dll, "--dracarys-parameters", parametersFile, "--dracarys-result", resultFile],
            work,
            variables,
            timeout ?? TimeSpan.FromSeconds(60),
            Processes.CleanDotnetEnvironment);

        var result = File.Exists(resultFile) ? JsonNode.Parse(await File.ReadAllTextAsync(resultFile)) as JsonObject : null;
        return new AutomationRun(process.ExitCode, result, process);
    }

    public static JsonObject Date(string referenceDate) => new() { ["reference_date"] = referenceDate };

    static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);

        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.EnumerateDirectories(from))
        {
            var name = Path.GetFileName(folder);

            if (name is not ("bin" or "obj"))
            {
                CopyFolder(folder, Path.Combine(to, name));
            }
        }
    }
}
