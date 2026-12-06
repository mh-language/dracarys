namespace Dracarys.Fakes.GitHub;

public sealed class LabelRecord(long id, string name, string color, string? description)
{
    public long Id { get; } = id;

    public string Name { get; } = name;

    public string Color { get; } = color;

    public string? Description { get; } = description;
}

public sealed class CommentRecord(long id, string body, string user, DateTimeOffset createdAt)
{
    public long Id { get; } = id;

    public string Body { get; } = body;

    public string User { get; } = user;

    public DateTimeOffset CreatedAt { get; } = createdAt;
}

public sealed class IssueRecord(long id, int number, string user, DateTimeOffset createdAt)
{
    public long Id { get; } = id;

    public int Number { get; } = number;

    public string User { get; } = user;

    public DateTimeOffset CreatedAt { get; } = createdAt;

    public string Title { get; set; } = "";

    public string? Body { get; set; }

    public string State { get; set; } = "open";

    public string? StateReason { get; set; }

    public List<string> Labels { get; } = [];

    public List<CommentRecord> Comments { get; } = [];

    public DateTimeOffset UpdatedAt { get; set; } = createdAt;

    public DateTimeOffset? ClosedAt { get; set; }
}

public sealed class PullRecord(long id, int number, string user, DateTimeOffset createdAt)
{
    public long Id { get; } = id;

    public int Number { get; } = number;

    public string User { get; } = user;

    public DateTimeOffset CreatedAt { get; } = createdAt;

    public string Title { get; set; } = "";

    public string? Body { get; set; }

    public string State { get; set; } = "open";

    public bool Draft { get; set; }

    public string HeadRef { get; set; } = "";

    public string? HeadSha { get; set; }

    public string BaseRef { get; set; } = "";

    public string? BaseSha { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = createdAt;
}

public sealed class ReleaseRecord(long id, string tagName, string user, DateTimeOffset createdAt)
{
    public long Id { get; } = id;

    public string TagName { get; } = tagName;

    public string User { get; } = user;

    public DateTimeOffset CreatedAt { get; } = createdAt;

    public string TargetCommitish { get; set; } = "main";

    public string? Name { get; set; }

    public string? Body { get; set; }

    public bool Draft { get; set; }

    public bool Prerelease { get; set; }
}

/// <summary>The REST state of one repository.</summary>
public sealed class RepositoryState(string owner, string name, int nextIssueNumber, int nextPullNumber)
{
    public string Owner { get; } = owner;

    public string Name { get; } = name;

    public string FullName => $"{Owner}/{Name}";

    public int NextIssueNumber { get; set; } = nextIssueNumber;

    public int NextPullNumber { get; set; } = nextPullNumber;

    public List<IssueRecord> Issues { get; } = [];

    public List<LabelRecord> Labels { get; } = [];

    public List<PullRecord> Pulls { get; } = [];

    public List<ReleaseRecord> Releases { get; } = [];
}

/// <summary>
/// The in-memory REST state of every repository. The routes run their reads and changes under
/// <see cref="Gate"/>, so a change and its checks (as the 422 of a repeated pull request) are atomic.
/// </summary>
public sealed class GitHubState(GitHubOptions options)
{
    readonly Dictionary<string, RepositoryState> repositories = new(StringComparer.OrdinalIgnoreCase);
    long nextId = 1000;

    public Lock Gate { get; } = new();

    public int FirstPullNumber { get; private set; } = options.FirstPullNumber;

    public int NextIssueNumber { get; private set; } = options.NextIssueNumber;

    /// <summary>The repository, created empty on first use. Call under <see cref="Gate"/>.</summary>
    public RepositoryState Repository(string owner, string name)
    {
        var key = $"{owner}/{name}";

        if (!repositories.TryGetValue(key, out var repository))
        {
            repository = new RepositoryState(owner, name, NextIssueNumber, FirstPullNumber);
            repositories[key] = repository;
        }

        return repository;
    }

    /// <summary>The repositories with REST state. Call under <see cref="Gate"/>.</summary>
    public IReadOnlyList<RepositoryState> Repositories() =>
        repositories.Values.OrderBy(repository => repository.FullName, StringComparer.Ordinal).ToList();

    /// <summary>A new identifier for an issue, a comment, a label, a pull request or a release.</summary>
    public long NewId() => ++nextId;

    /// <summary>Forgets every repository; the numbers apply to the repositories used next.</summary>
    public void Reset(int? firstPullNumber, int? nextIssueNumber)
    {
        lock (Gate)
        {
            repositories.Clear();
            nextId = 1000;
            FirstPullNumber = firstPullNumber ?? options.FirstPullNumber;
            NextIssueNumber = nextIssueNumber ?? options.NextIssueNumber;
        }
    }
}
