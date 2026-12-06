namespace Dracarys.Fakes.Tests.Support;

/// <summary>
/// git as the agents run it against the FakeGitHub: without the system and global configuration,
/// without prompts, and with an empty credential helper before the one that reads the token from
/// the environment. The empty helper resets the inherited helpers (osxkeychain on macOS, manager
/// on Windows), so the token never reaches the keychain (F00-T11). The token is never in argv.
/// </summary>
public static class GitCli
{
    const string TokenVariable = "FAKES_TEST_GIT_TOKEN";

    const string Helper = "!f() { test \"$1\" = get || exit 0; echo username=x-access-token; echo \"password=$" + TokenVariable + "\"; }; f";

    public static Task<ProcessOutcome> RunAsync(string workingDirectory, string? token, params string[] arguments)
    {
        string[] prefix = token is null
            ? ["-c", "credential.helper="]
            : ["-c", "credential.helper=", "-c", $"credential.helper={Helper}"];

        return Processes.RunAsync(
            "git",
            [.. prefix, "-c", "user.name=Dracarys Tests", "-c", "user.email=tests@dracarys.invalid", "-c", "init.defaultBranch=main", .. arguments],
            workingDirectory,
            new Dictionary<string, string?> { [TokenVariable] = token },
            TimeSpan.FromSeconds(60),
            Isolate);
    }

    /// <summary>Runs git and fails the test when it does not exit with 0.</summary>
    public static async Task<string> MustAsync(string workingDirectory, string? token, params string[] arguments)
    {
        var outcome = await RunAsync(workingDirectory, token, arguments);
        Assert.True(outcome.ExitCode == 0, $"git {string.Join(' ', arguments)}\n{outcome.Output}");
        return outcome.Stdout.Trim();
    }

    /// <summary>A bare repository at root/owner/name.git with one commit on main; returns its SHA.</summary>
    public static async Task<string> CreateBareAsync(string root, string owner, string name)
    {
        var bare = Path.Combine(root, owner, $"{name}.git");
        var work = Path.Combine(Path.GetTempPath(), "dracarys-fakes-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(bare)!);
        Directory.CreateDirectory(work);

        try
        {
            await MustAsync(root, null, "init", "--quiet", "--bare", bare);
            await MustAsync(work, null, "init", "--quiet");
            await File.WriteAllTextAsync(Path.Combine(work, "README.md"), "test repository\n");
            await MustAsync(work, null, "add", "README.md");
            await MustAsync(work, null, "commit", "--quiet", "-m", "A");
            await MustAsync(work, null, "push", "--quiet", bare, "HEAD:refs/heads/main");
            return await MustAsync(work, null, "rev-parse", "HEAD");
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    static void Isolate(IDictionary<string, string?> environment)
    {
        foreach (var name in environment.Keys
            .Where(name => name.StartsWith("GIT_", StringComparison.Ordinal) || name.EndsWith("_ASKPASS", StringComparison.Ordinal))
            .ToList())
        {
            environment.Remove(name);
        }

        environment["GIT_CONFIG_NOSYSTEM"] = "1";
        environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        environment["GIT_TERMINAL_PROMPT"] = "0";
        environment["GIT_CEILING_DIRECTORIES"] = Path.GetTempPath();
    }
}
