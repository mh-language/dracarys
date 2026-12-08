using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dracarys.Fakes.GitHub;

/// <summary>
/// The control routes of the tests (F03-T08, F09-T01), without authentication:
/// <list type="bullet">
/// <item>GET /_control/state: issues, labels, pull requests and refs of every repository;</item>
/// <item>POST /_control/reset {"first_pull_number"?: n, "next_issue_number"?: n}: forgets the REST
/// state, the faults and the tokens added by the tests; the repositories on disk stay;</item>
/// <item>GET, POST {"target", "count"?, "status"?, "delay_ms"?, "skip"?} and DELETE /_control/faults;</item>
/// <item>POST /_control/tokens {"token", "login", "scopes"}: adds or replaces a token;</item>
/// <item>POST /_control/repos/{owner}/{repo}/pulls/{number}/merge: the person who merges a pull
/// request. The base branch of the bare repository moves to the head (fast-forward) or to a new
/// merge commit, and the pull request is closed with merged true. 200 with the pull request; 404
/// for an unknown pull request; 409 {"message", "conflicts"} for a conflict, with nothing changed;
/// 422 for a pull request that is not open, a repository without a bare repository on disk or a
/// missing branch;</item>
/// <item>POST /_control/repos/{owner}/{repo}/pulls/{number}/close: the person who closes a pull
/// request without merging it (merged false). 200 with the pull request, also when it was already
/// closed; 404 for an unknown pull request; 422 for a merged one.</item>
/// </list>
/// </summary>
public static class ControlApi
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var control = app.MapGroup("/_control");
        control.MapGet("/state", StateAsync);
        control.MapPost("/reset", ResetAsync);
        control.MapGet("/faults", (FaultRegistry faults) => Results.Ok(new { faults = faults.All().Select(FaultJson) }));
        control.MapPost("/faults", AddFaultAsync);
        control.MapDelete("/faults", (FaultRegistry faults) =>
        {
            faults.Clear();
            return Results.NoContent();
        });
        control.MapPost("/tokens", SetTokenAsync);

        var pull = control.MapGroup("/repos/{owner}/{repo}/pulls/{number:int}");
        pull.MapPost("/merge", MergePullAsync);
        pull.MapPost("/close", ClosePull);
    }

    static async Task<IResult> MergePullAsync(HttpContext context, string owner, string repo, int number, GitHubState state, GitRepositories repositories, TimeProvider clock)
    {
        if (!GitRepositories.IsValidName(owner) || !GitRepositories.IsValidName(repo))
        {
            return PullNotFound(owner, repo, number);
        }

        string headRef;
        string baseRef;
        string title;

        lock (state.Gate)
        {
            var pull = state.Repository(owner, repo).Pulls.FirstOrDefault(candidate => candidate.Number == number);

            if (pull is null)
            {
                return PullNotFound(owner, repo, number);
            }

            if (pull.State != "open")
            {
                return NotOpen(pull);
            }

            (headRef, baseRef, title) = (pull.HeadRef, pull.BaseRef, pull.Title);
        }

        if (!repositories.Exists(owner, repo))
        {
            return Unprocessable($"{owner}/{repo} has no bare repository in {GitHubOptions.ReposVariable}: nothing to merge.");
        }

        var merge = await repositories.MergeAsync(owner, repo, baseRef, headRef, $"Merge pull request #{number} from {owner}/{headRef}\n\n{title}", clock.GetUtcNow());

        switch (merge.Kind)
        {
            case MergeKind.Conflict:
                return Results.Json(new { message = $"Merge conflict between {headRef} and {baseRef}: nothing changed.", conflicts = merge.Conflicts }, statusCode: StatusCodes.Status409Conflict);
            case MergeKind.BaseChanged:
                return Results.Json(new { message = $"The branch {baseRef} changed during the merge: nothing changed; try again.", conflicts = Array.Empty<string>() }, statusCode: StatusCodes.Status409Conflict);
            case MergeKind.Refused:
                return Unprocessable(merge.Reason!);
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var pull = repository.Pulls.FirstOrDefault(candidate => candidate.Number == number);

            // Closed or merged meanwhile (by PATCH or by another merge): the base already has the head.
            if (pull is null || pull.State != "open")
            {
                return pull is null ? PullNotFound(owner, repo, number) : NotOpen(pull);
            }

            var now = clock.GetUtcNow();
            pull.State = "closed";
            pull.Merged = true;
            pull.MergedAt = now;
            pull.ClosedAt = now;
            pull.MergeCommitSha = merge.Result;
            pull.HeadSha = merge.Head;
            pull.UpdatedAt = now;
            return RestApi.Json(RestApi.PullView(context, repository, pull));
        }
    }

    static IResult ClosePull(HttpContext context, string owner, string repo, int number, GitHubState state, TimeProvider clock)
    {
        if (!GitRepositories.IsValidName(owner) || !GitRepositories.IsValidName(repo))
        {
            return PullNotFound(owner, repo, number);
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var pull = repository.Pulls.FirstOrDefault(candidate => candidate.Number == number);

            if (pull is null)
            {
                return PullNotFound(owner, repo, number);
            }

            if (pull.Merged)
            {
                return NotOpen(pull);
            }

            if (pull.State == "open")
            {
                var now = clock.GetUtcNow();
                pull.State = "closed";
                pull.ClosedAt = now;
                pull.UpdatedAt = now;
            }

            return RestApi.Json(RestApi.PullView(context, repository, pull));
        }
    }

    static IResult PullNotFound(string owner, string repo, int number) =>
        Results.NotFound(new { message = $"Pull request #{number} not found in {owner}/{repo}." });

    static IResult NotOpen(PullRecord pull) =>
        Unprocessable(pull.Merged ? $"Pull request #{pull.Number} is already merged." : $"Pull request #{pull.Number} is closed.");

    static IResult Unprocessable(string message) => Results.UnprocessableEntity(new { message });

    static async Task<IResult> StateAsync(HttpContext context, GitHubState state, GitRepositories repositories, TokenRegistry tokens, FaultRegistry faults)
    {
        var onDisk = repositories.OnDisk();
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var views = new Dictionary<string, JsonObject>(StringComparer.OrdinalIgnoreCase);

        lock (state.Gate)
        {
            foreach (var repository in state.Repositories())
            {
                names.Add(repository.FullName);
                views[repository.FullName] = RestApi.StateView(context, repository);
            }

            foreach (var (owner, name) in onDisk.Where(pair => !views.ContainsKey($"{pair.Owner}/{pair.Name}")))
            {
                var repository = state.Repository(owner, name);
                names.Add(repository.FullName);
                views[repository.FullName] = RestApi.StateView(context, repository);
            }
        }

        var list = new JsonArray();

        foreach (var fullName in names)
        {
            var view = views[fullName];
            var slash = fullName.IndexOf('/');
            var refs = new JsonObject();

            foreach (var found in await repositories.RefsAsync(fullName[..slash], fullName[(slash + 1)..]))
            {
                refs[found.Name] = found.Sha;
            }

            view["refs"] = refs;
            list.Add(view);
        }

        return RestApi.Json(new JsonObject
        {
            ["repositories"] = list,
            ["first_pull_number"] = state.FirstPullNumber,
            ["next_issue_number"] = state.NextIssueNumber,
            ["tokens"] = new JsonArray(tokens.All().Select(grant => (JsonNode)new JsonObject
            {
                ["token"] = grant.Token,
                ["login"] = grant.Login,
                ["scopes"] = new JsonArray(grant.Scopes.Select(scope => (JsonNode)JsonValue.Create(scope)).ToArray()),
            }).ToArray()),
            ["faults"] = new JsonArray(faults.All().Select(fault => JsonSerializer.SerializeToNode(FaultJson(fault))).ToArray()),
        });
    }

    static async Task<IResult> ResetAsync(HttpRequest request, GitHubState state, TokenRegistry tokens, FaultRegistry faults)
    {
        int? firstPull = null;
        int? nextIssue = null;

        if (request.ContentLength is > 0 || request.Headers.TransferEncoding.Count > 0)
        {
            var (body, problem) = await RestApi.ReadBodyAsync(request);

            if (problem is not null)
            {
                return problem;
            }

            if (!TryNumber(body, "first_pull_number", out firstPull) || !TryNumber(body, "next_issue_number", out nextIssue))
            {
                return Invalid("first_pull_number and next_issue_number: expected positive whole numbers.");
            }
        }

        state.Reset(firstPull, nextIssue);
        tokens.Reset();
        faults.Clear();
        return Results.Ok(new { first_pull_number = state.FirstPullNumber, next_issue_number = state.NextIssueNumber });
    }

    static async Task<IResult> AddFaultAsync(HttpRequest request, FaultRegistry faults)
    {
        var (body, problem) = await RestApi.ReadBodyAsync(request);

        if (problem is not null)
        {
            return problem;
        }

        var target = RestApi.Text(body, "target");

        if (string.IsNullOrWhiteSpace(target))
        {
            return Invalid("target: expected git-upload-pack, git-receive-pack or \"<METHOD> <path>\".");
        }

        if (!TryNumber(body, "count", out var count) || !TryNumber(body, "status", out var status)
            || !TryNumber(body, "delay_ms", out var delay, allowZero: true) || !TryNumber(body, "skip", out var skip, allowZero: true))
        {
            return Invalid("count, status, delay_ms and skip: expected whole numbers.");
        }

        if (status is not null and (< 400 or > 599))
        {
            return Invalid("status: expected an HTTP error status, from 400 to 599.");
        }

        var fault = faults.Add(target, count ?? 1, status, delay, skip ?? 0);
        return Results.Json(FaultJson(fault), statusCode: StatusCodes.Status201Created);
    }

    static async Task<IResult> SetTokenAsync(HttpRequest request, TokenRegistry tokens)
    {
        var (body, problem) = await RestApi.ReadBodyAsync(request);

        if (problem is not null)
        {
            return problem;
        }

        var token = RestApi.Text(body, "token");
        var login = RestApi.Text(body, "login");
        var scopes = body is JsonObject json && json["scopes"] is JsonArray array
            ? array.Select(item => item is JsonValue value && value.TryGetValue<string>(out var scope) ? scope : null).ToList()
            : null;

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(login) || scopes is null
            || scopes.Any(scope => scope is null || !TokenRegistry.KnownScopes.Contains(scope)))
        {
            return Invalid($"expected {{\"token\", \"login\", \"scopes\"}}, with scopes among {string.Join(", ", TokenRegistry.KnownScopes)}.");
        }

        var grant = new TokenGrant(token, login, scopes!.Distinct().ToList()!);
        tokens.Set(grant);
        return Results.Ok(new { grant.Token, grant.Login, grant.Scopes });
    }

    static object FaultJson(FaultView fault) =>
        new { target = fault.Target, remaining = fault.Remaining, status = fault.Status, delay_ms = fault.DelayMs, skip = fault.Skip };

    static IResult Invalid(string message) => Results.BadRequest(new { message });

    static bool TryNumber(JsonNode? body, string name, out int? number, bool allowZero = false)
    {
        number = null;

        if (body is not JsonObject json || !json.TryGetPropertyValue(name, out var node) || node is null)
        {
            return true;
        }

        if (node is JsonValue value && value.TryGetValue<int>(out var parsed) && (parsed > 0 || (allowZero && parsed == 0)))
        {
            number = parsed;
            return true;
        }

        return false;
    }
}
