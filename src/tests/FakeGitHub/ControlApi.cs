using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dracarys.Fakes.GitHub;

/// <summary>
/// The control routes of the tests (F03-T08), without authentication:
/// <list type="bullet">
/// <item>GET /_control/state: issues, labels, pull requests, releases and refs of every repository;</item>
/// <item>POST /_control/reset {"first_pull_number"?: n, "next_issue_number"?: n}: forgets the REST
/// state, the faults and the tokens added by the tests; the repositories on disk stay;</item>
/// <item>GET, POST {"target", "count"?, "status"?, "delay_ms"?, "skip"?} and DELETE /_control/faults;</item>
/// <item>POST /_control/tokens {"token", "login", "scopes"}: adds or replaces a token.</item>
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
    }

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
