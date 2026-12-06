using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Dracarys.Fakes.GitHub;

/// <summary>A ref of a bare repository: its name, the object it points to and the type of that object.</summary>
public sealed record GitRef(string Name, string Sha, string Type);

/// <summary>The outcome of a git command.</summary>
public sealed record GitOutcome(int ExitCode, string Stdout, string Stderr);

/// <summary>
/// The bare repositories on disk, under FAKE_GITHUB_REPOS_DIR/&lt;owner&gt;/&lt;repo&gt;.git, and the git
/// commands the fake runs on them. git runs without the system and global configuration, with
/// safe.directory=* (the repositories may belong to another user, as in a container volume).
/// </summary>
public sealed partial class GitRepositories(GitHubOptions options)
{
    static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(30);

    public string Root => options.ReposDirectory;

    /// <summary>The repository name without the .git suffix that git URLs carry.</summary>
    public static string NameOf(string repo) => repo.EndsWith(".git", StringComparison.Ordinal) ? repo[..^4] : repo;

    /// <summary>Owner and repository names that are a single safe path segment.</summary>
    public static bool IsValidName(string segment) =>
        SegmentPattern().IsMatch(segment) && segment != "." && segment != ".." && !segment.StartsWith('.');

    public string PathOf(string owner, string repo) => Path.Combine(Root, owner, NameOf(repo) + ".git");

    public bool Exists(string owner, string repo) =>
        IsValidName(owner) && IsValidName(NameOf(repo)) && File.Exists(Path.Combine(PathOf(owner, repo), "HEAD"));

    /// <summary>The repositories on disk, as owner and name.</summary>
    public IReadOnlyList<(string Owner, string Name)> OnDisk()
    {
        if (!Directory.Exists(Root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(Root)
            .SelectMany(owner => Directory.EnumerateDirectories(owner, "*.git")
                .Where(repo => File.Exists(Path.Combine(repo, "HEAD")))
                .Select(repo => (Path.GetFileName(owner), NameOf(Path.GetFileName(repo)))))
            .OrderBy(pair => $"{pair.Item1}/{pair.Item2}", StringComparer.Ordinal)
            .ToList();
    }

    public async Task<IReadOnlyList<GitRef>> RefsAsync(string owner, string repo)
    {
        if (!Exists(owner, repo))
        {
            return [];
        }

        var outcome = await RunAsync(PathOf(owner, repo), "for-each-ref", "--format=%(refname) %(objectname) %(objecttype)");

        return outcome.ExitCode != 0
            ? []
            : outcome.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(' '))
                .Where(parts => parts.Length == 3)
                .Select(parts => new GitRef(parts[0], parts[1], parts[2]))
                .ToList();
    }

    /// <summary>The ref with exactly this name, such as refs/heads/main.</summary>
    public async Task<GitRef?> RefAsync(string owner, string repo, string name) =>
        (await RefsAsync(owner, repo)).FirstOrDefault(candidate => candidate.Name == name);

    /// <summary>The full SHA of the commit a branch, tag or SHA names, or null.</summary>
    public async Task<string?> ResolveCommitAsync(string owner, string repo, string commitish)
    {
        if (!Exists(owner, repo) || commitish.StartsWith('-'))
        {
            return null;
        }

        var outcome = await RunAsync(PathOf(owner, repo), "rev-parse", "--verify", "--quiet", "--end-of-options", $"{commitish}^{{commit}}");
        return outcome.ExitCode == 0 ? outcome.Stdout.Trim() : null;
    }

    /// <summary>Creates a ref that must not exist yet. Returns false when the name is invalid or taken.</summary>
    public async Task<bool> CreateRefAsync(string owner, string repo, string name, string sha)
    {
        var path = PathOf(owner, repo);

        if ((await RunAsync(path, "check-ref-format", name)).ExitCode != 0)
        {
            return false;
        }

        // The empty old value makes update-ref fail when the ref already exists.
        return (await RunAsync(path, "update-ref", name, sha, "")).ExitCode == 0;
    }

    /// <summary>The start of a git process with the isolated environment of the fake.</summary>
    public ProcessStartInfo StartInfo(string workingDirectory, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(options.GitExecutable)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        Isolate(start.Environment);
        return start;
    }

    /// <summary>Removes the inherited git variables and sets the configuration of the fake.</summary>
    public static void Isolate(IDictionary<string, string?> environment)
    {
        foreach (var name in environment.Keys.Where(name => name.StartsWith("GIT_", StringComparison.Ordinal)).ToList())
        {
            environment.Remove(name);
        }

        environment["GIT_CONFIG_NOSYSTEM"] = "1";
        environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        environment["GIT_TERMINAL_PROMPT"] = "0";
        environment["GIT_CONFIG_COUNT"] = "1";
        environment["GIT_CONFIG_KEY_0"] = "safe.directory";
        environment["GIT_CONFIG_VALUE_0"] = "*";
    }

    async Task<GitOutcome> RunAsync(string gitDirectory, params string[] arguments)
    {
        using var process = Process.Start(StartInfo(gitDirectory, arguments))
            ?? throw new InvalidOperationException("git did not start.");
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        using var deadline = new CancellationTokenSource(CommandTimeout);

        try
        {
            await process.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"git {string.Join(' ', arguments)} did not end in {CommandTimeout.TotalSeconds} s.");
        }

        return new GitOutcome(process.ExitCode, await stdout, await stderr);
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]+$")]
    private static partial Regex SegmentPattern();
}
