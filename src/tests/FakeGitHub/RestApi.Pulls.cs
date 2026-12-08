using System.Text.Json.Nodes;

namespace Dracarys.Fakes.GitHub;

public static partial class RestApi
{
    static void MapPulls(RouteGroupBuilder repository)
    {
        repository.MapPost("/pulls", CreatePullAsync).Requires(Permission.PullsWrite);
        repository.MapGet("/pulls", ListPulls).Requires(Permission.PullsRead);
        repository.MapGet("/pulls/{number:int}", GetPull).Requires(Permission.PullsRead);
        repository.MapPatch("/pulls/{number:int}", UpdatePullAsync).Requires(Permission.PullsWrite);
    }

    // The 422 "A pull request already exists" comes from the open pull request with the same head
    // and base, checked and recorded under the lock of the state: of two simultaneous requests,
    // exactly one creates it.
    static async Task<IResult> CreatePullAsync(HttpContext context, string owner, string repo, GitHubState state, GitRepositories repositories, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var title = Text(body, "title");
        var head = Text(body, "head");
        var baseRef = Text(body, "base");

        if (string.IsNullOrWhiteSpace(title))
        {
            return ValidationFailed("PullRequest", "missing_field", "title");
        }

        if (string.IsNullOrWhiteSpace(head))
        {
            return ValidationFailed("PullRequest", "missing_field", "head");
        }

        if (string.IsNullOrWhiteSpace(baseRef))
        {
            return ValidationFailed("PullRequest", "missing_field", "base");
        }

        var branch = HeadBranch(owner, head);

        if (branch is null)
        {
            return ValidationFailed("PullRequest", "invalid", "head");
        }

        string? headSha = null;
        string? baseSha = null;

        if (repositories.Exists(owner, repo))
        {
            headSha = (await repositories.RefAsync(owner, repo, $"refs/heads/{branch}"))?.Sha;
            baseSha = (await repositories.RefAsync(owner, repo, $"refs/heads/{baseRef}"))?.Sha;

            if (headSha is null)
            {
                return ValidationFailed("PullRequest", "invalid", "head");
            }

            if (baseSha is null)
            {
                return ValidationFailed("PullRequest", "invalid", "base");
            }
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);

            if (repository.Pulls.Any(pull => pull.State == "open" && pull.HeadRef == branch && pull.BaseRef == baseRef))
            {
                return ValidationFailed("PullRequest", "custom", message: $"A pull request already exists for {repository.Owner}:{branch}.");
            }

            var pull = new PullRecord(state.NewId(), repository.NextPullNumber++, Login(context), clock.GetUtcNow())
            {
                Title = title,
                Body = Text(body, "body"),
                Draft = Flag(body, "draft") ?? false,
                HeadRef = branch,
                HeadSha = headSha,
                BaseRef = baseRef,
                BaseSha = baseSha,
            };
            repository.Pulls.Add(pull);

            var view = PullView(context, repository, pull);
            context.Response.Headers.Location = view["url"]!.GetValue<string>();
            return Json(view, StatusCodes.Status201Created);
        }
    }

    // state: open (default), closed (merged or not) or all. head: "owner:branch" (the form GitHub
    // filters by); without the owner, the list answers 422, so that a caller that would get every
    // pull request from GitHub notices it here. base: the base branch.
    static IResult ListPulls(HttpContext context, string owner, string repo, GitHubState state)
    {
        var query = context.Request.Query;
        var wanted = query["state"].ToString() is { Length: > 0 } value ? value : "open";

        if (wanted is not ("open" or "closed" or "all"))
        {
            return ValidationFailed("PullRequest", "invalid", "state");
        }

        string? headOwner = null;
        string? headBranch = null;

        if (query["head"].ToString() is { Length: > 0 } head)
        {
            var colon = head.IndexOf(':');

            if (colon <= 0 || colon == head.Length - 1)
            {
                return ValidationFailed("PullRequest", "invalid", "head", "head must be in the format owner:branch.");
            }

            headOwner = head[..colon];
            headBranch = head[(colon + 1)..];
        }

        var baseRef = query["base"].ToString();

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var pulls = repository.Pulls
                .Where(pull => wanted == "all" || pull.State == wanted)
                .Where(pull => headBranch is null || (headOwner!.Equals(repository.Owner, StringComparison.OrdinalIgnoreCase) && pull.HeadRef == headBranch))
                .Where(pull => baseRef.Length == 0 || pull.BaseRef == baseRef);

            return Page(context, Ordered(context, pulls, pull => pull.CreatedAt, pull => pull.Id)
                .Select(pull => (JsonNode)PullView(context, repository, pull)).ToList());
        }
    }

    static IResult GetPull(HttpContext context, string owner, string repo, int number, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var pull = repository.Pulls.FirstOrDefault(candidate => candidate.Number == number);
            return pull is null ? NotFound() : Json(PullView(context, repository, pull));
        }
    }

    static async Task<IResult> UpdatePullAsync(HttpContext context, string owner, string repo, int number, GitHubState state, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var newState = Text(body, "state");

        if (Has(body, "state") && newState is not ("open" or "closed"))
        {
            return ValidationFailed("PullRequest", "invalid", "state");
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var pull = repository.Pulls.FirstOrDefault(candidate => candidate.Number == number);

            if (pull is null)
            {
                return NotFound();
            }

            if (newState == "open" && pull.Merged)
            {
                return ValidationFailed("PullRequest", "custom", "state", "A merged pull request cannot be reopened.");
            }

            if (newState == "open" && pull.State != "open"
                && repository.Pulls.Any(other => other != pull && other.State == "open" && other.HeadRef == pull.HeadRef && other.BaseRef == pull.BaseRef))
            {
                return ValidationFailed("PullRequest", "custom", message: $"A pull request already exists for {repository.Owner}:{pull.HeadRef}.");
            }

            if (Text(body, "title") is { Length: > 0 } title)
            {
                pull.Title = title;
            }

            if (Has(body, "body"))
            {
                pull.Body = Text(body, "body");
            }

            var now = clock.GetUtcNow();

            if (newState is not null && newState != pull.State)
            {
                pull.State = newState;
                pull.ClosedAt = newState == "closed" ? now : null;
            }

            pull.UpdatedAt = now;
            return Json(PullView(context, repository, pull));
        }
    }

    // The branch of head: "branch" or "owner:branch" of the same owner (no forks in the fake).
    static string? HeadBranch(string owner, string head)
    {
        var colon = head.IndexOf(':');

        if (colon < 0)
        {
            return head;
        }

        return head[..colon].Equals(owner, StringComparison.OrdinalIgnoreCase) && colon < head.Length - 1 ? head[(colon + 1)..] : null;
    }

    /// <summary>A pull request as GitHub shows it. Call under the lock of the state.</summary>
    internal static JsonObject PullView(HttpContext context, RepositoryState repository, PullRecord pull)
    {
        var api = $"{ApiBase(context.Request)}/repos/{repository.FullName}";
        var html = context.RequestServices.GetRequiredService<GitHubOptions>().HtmlUrl;

        return new JsonObject
        {
            ["id"] = pull.Id,
            ["node_id"] = NodeId("PR", pull.Id),
            ["number"] = pull.Number,
            ["state"] = pull.State,
            ["title"] = pull.Title,
            ["body"] = pull.Body,
            ["draft"] = pull.Draft,
            ["merged"] = pull.Merged,
            ["merged_at"] = pull.MergedAt is { } mergedAt ? Timestamp(mergedAt) : null,
            ["merge_commit_sha"] = pull.MergeCommitSha,
            ["user"] = User(pull.User),
            ["head"] = new JsonObject
            {
                ["label"] = $"{repository.Owner}:{pull.HeadRef}",
                ["ref"] = pull.HeadRef,
                ["sha"] = pull.HeadSha,
            },
            ["base"] = new JsonObject
            {
                ["label"] = $"{repository.Owner}:{pull.BaseRef}",
                ["ref"] = pull.BaseRef,
                ["sha"] = pull.BaseSha,
            },
            ["url"] = $"{api}/pulls/{pull.Number}",
            ["issue_url"] = $"{api}/issues/{pull.Number}",
            ["html_url"] = $"{html}/{repository.FullName}/pull/{pull.Number}",
            ["created_at"] = Timestamp(pull.CreatedAt),
            ["updated_at"] = Timestamp(pull.UpdatedAt),
            ["closed_at"] = pull.ClosedAt is { } closedAt ? Timestamp(closedAt) : null,
        };
    }
}
