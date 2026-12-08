using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Dracarys.Fakes.GitHub;

/// <summary>A ref of a bare repository: its name, the object it points to and the type of that object.</summary>
public sealed record GitRef(string Name, string Sha, string Type);

/// <summary>The outcome of a git command.</summary>
public sealed record GitOutcome(int ExitCode, string Stdout, string Stderr);

/// <summary>How the merge of a head branch into a base branch ended.</summary>
public enum MergeKind
{
    /// <summary>The base was an ancestor of the head: the base now points to the head.</summary>
    FastForward,

    /// <summary>The branches had diverged without conflicts: the base now points to a new merge commit.</summary>
    MergeCommit,

    /// <summary>The head was already in the base: the base did not change.</summary>
    UpToDate,

    /// <summary>The branches change the same lines: nothing changed.</summary>
    Conflict,

    /// <summary>The base moved while the merge was computed: nothing changed.</summary>
    BaseChanged,

    /// <summary>The head or the base branch is missing, or git refused the merge: nothing changed.</summary>
    Refused,
}

/// <summary>
/// The outcome of <see cref="GitRepositories.MergeAsync"/>: the head commit merged, the commit the
/// base points to afterwards, the conflicting paths and, when refused, the reason.
/// </summary>
public sealed record MergeOutcome(MergeKind Kind, string? Head = null, string? Result = null, IReadOnlyList<string>? Conflicts = null, string? Reason = null)
{
    public bool Merged => Kind is MergeKind.FastForward or MergeKind.MergeCommit or MergeKind.UpToDate;
}

/// <summary>
/// The bare repositories on disk, under FAKE_GITHUB_REPOS_DIR/&lt;owner&gt;/&lt;repo&gt;.git, and the git
/// commands the fake runs on them. git runs without the system and global configuration, with
/// safe.directory=* (the repositories may belong to another user, as in a container volume).
/// </summary>
public sealed partial class GitRepositories(GitHubOptions options)
{
    /// <summary>Author and committer of the merge commits, as GitHub signs the merges of its interface.</summary>
    public const string MergeAuthorName = "FakeGitHub";
    public const string MergeAuthorEmail = "noreply@github.example.test";

    static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(30);

    // One merge at a time: the merges come from the control route of the tests.
    readonly SemaphoreSlim mergeGate = new(1, 1);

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

    /// <summary>
    /// Merges the branch <paramref name="headBranch"/> into <paramref name="baseBranch"/> in the bare
    /// repository, without a working tree, as the merge button of GitHub does:
    /// <list type="bullet">
    /// <item>a head already in the base leaves the base as it is;</item>
    /// <item>a base that is an ancestor of the head moves to the head (fast-forward);</item>
    /// <item>otherwise git merge-tree computes the merged tree and git commit-tree creates the merge
    /// commit, with the base as first parent and <paramref name="message"/> as message.</item>
    /// </list>
    /// The base moves by compare-and-swap (update-ref with its old value), so a push in between
    /// answers <see cref="MergeKind.BaseChanged"/>. Conflicts are found in a quarantined object
    /// directory: a refused merge leaves the refs and the objects of the repository as they were.
    /// </summary>
    public async Task<MergeOutcome> MergeAsync(string owner, string repo, string baseBranch, string headBranch, string message, DateTimeOffset when)
    {
        var path = PathOf(owner, repo);
        var baseRef = $"refs/heads/{baseBranch}";

        await mergeGate.WaitAsync();

        try
        {
            var baseSha = (await RefAsync(owner, repo, baseRef))?.Sha;
            var headSha = (await RefAsync(owner, repo, $"refs/heads/{headBranch}"))?.Sha;

            if (baseSha is null || headSha is null)
            {
                return new MergeOutcome(MergeKind.Refused, Reason: $"The branch {(baseSha is null ? baseBranch : headBranch)} does not exist.");
            }

            if (await IsAncestorAsync(path, headSha, baseSha))
            {
                return new MergeOutcome(MergeKind.UpToDate, headSha, baseSha);
            }

            if (await IsAncestorAsync(path, baseSha, headSha))
            {
                return await MoveAsync(path, baseRef, headSha, baseSha)
                    ? new MergeOutcome(MergeKind.FastForward, headSha, headSha)
                    : new MergeOutcome(MergeKind.BaseChanged, headSha);
            }

            var quarantine = Directory.CreateTempSubdirectory("fake-github-merge-");

            try
            {
                var probe = await MergeTreeAsync(path, baseSha, headSha, new Dictionary<string, string>
                {
                    ["GIT_OBJECT_DIRECTORY"] = quarantine.FullName,
                    ["GIT_ALTERNATE_OBJECT_DIRECTORIES"] = Path.Combine(path, "objects"),
                });

                if (probe.Kind != MergeKind.MergeCommit)
                {
                    return probe with { Head = headSha };
                }
            }
            finally
            {
                quarantine.Delete(recursive: true);
            }

            var merged = await MergeTreeAsync(path, baseSha, headSha, null);

            if (merged.Kind != MergeKind.MergeCommit)
            {
                return merged with { Head = headSha };
            }

            var date = $"@{when.ToUnixTimeSeconds()} +0000";
            var commit = await RunAsync(path, new Dictionary<string, string>
            {
                ["GIT_AUTHOR_NAME"] = MergeAuthorName,
                ["GIT_AUTHOR_EMAIL"] = MergeAuthorEmail,
                ["GIT_AUTHOR_DATE"] = date,
                ["GIT_COMMITTER_NAME"] = MergeAuthorName,
                ["GIT_COMMITTER_EMAIL"] = MergeAuthorEmail,
                ["GIT_COMMITTER_DATE"] = date,
            }, "commit-tree", merged.Result!, "-p", baseSha, "-p", headSha, "-m", message);

            if (commit.ExitCode != 0)
            {
                throw new InvalidOperationException($"git commit-tree failed: {commit.Stderr.Trim()}");
            }

            var merge = commit.Stdout.Trim();
            return await MoveAsync(path, baseRef, merge, baseSha)
                ? new MergeOutcome(MergeKind.MergeCommit, headSha, merge)
                : new MergeOutcome(MergeKind.BaseChanged, headSha);
        }
        finally
        {
            mergeGate.Release();
        }
    }

    // git merge-tree --write-tree -z --name-only: "<tree>\0" when clean (exit 0), and
    // "<tree>\0<path>\0..." with the conflicting paths (exit 1). Other exits are refusals, such as
    // unrelated histories.
    async Task<MergeOutcome> MergeTreeAsync(string path, string baseSha, string headSha, IReadOnlyDictionary<string, string>? environment)
    {
        var outcome = await RunAsync(path, environment, "merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", baseSha, headSha);
        var fields = outcome.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries);

        return outcome.ExitCode switch
        {
            0 when fields.Length > 0 => new MergeOutcome(MergeKind.MergeCommit, Result: fields[0].Trim()),
            1 => new MergeOutcome(MergeKind.Conflict, Conflicts: fields.Skip(1).ToList()),
            _ => new MergeOutcome(MergeKind.Refused, Reason: $"git merge-tree refused the merge: {outcome.Stderr.Trim()}"),
        };
    }

    async Task<bool> IsAncestorAsync(string path, string ancestor, string descendant)
    {
        var outcome = await RunAsync(path, "merge-base", "--is-ancestor", ancestor, descendant);

        return outcome.ExitCode switch
        {
            0 => true,
            1 => false,
            _ => throw new InvalidOperationException($"git merge-base failed: {outcome.Stderr.Trim()}"),
        };
    }

    // update-ref with the old value fails when the ref moved since it was read.
    async Task<bool> MoveAsync(string path, string name, string sha, string old) =>
        (await RunAsync(path, "update-ref", name, sha, old)).ExitCode == 0;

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

    Task<GitOutcome> RunAsync(string gitDirectory, params string[] arguments) => RunAsync(gitDirectory, null, arguments);

    // The variables are set after the isolation, which removes the inherited GIT_* ones.
    async Task<GitOutcome> RunAsync(string gitDirectory, IReadOnlyDictionary<string, string>? environment, params string[] arguments)
    {
        var start = StartInfo(gitDirectory, arguments);

        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)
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
