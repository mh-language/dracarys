using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dracarys.Fakes.GitHub;

/// <summary>The permission a REST route needs, as endpoint metadata.</summary>
public sealed record RequiredPermission(Permission Value);

/// <summary>
/// The minimal GitHub REST API used by the agents (F03-T06), every route under
/// /repos/{owner}/{repo}: issues (create, list by label and state, get, edit, labels and
/// comments), labels, pulls (create, with 422 "A pull request already exists" for the same open
/// head and base, list by head, get and edit), git/ref/{ref} and releases (create, get by tag and
/// list). The state lives in memory; refs, tags and branches come from the bare repository on
/// disk, when it exists. Errors follow the GitHub format: {"message", "documentation_url",
/// "status", "errors"?}.
/// </summary>
public static partial class RestApi
{
    public const string DocumentationUrl = "https://docs.github.com/rest";
    const string GrantItem = "fake-github-grant";

    public static void Map(IEndpointRouteBuilder app)
    {
        var repository = app.MapGroup("/repos/{owner}/{repo}");
        repository.AddEndpointFilter(AuthorizeAsync);

        MapIssues(repository);
        MapPulls(repository);
        MapReleases(repository);

        repository.MapGet("/git/ref/{**name}", GetRefAsync).Requires(Permission.ContentsRead);
    }

    static RouteHandlerBuilder Requires(this RouteHandlerBuilder builder, Permission permission) =>
        builder.WithMetadata(new RequiredPermission(permission));

    // Repository names, then the token: 404 for an invalid name, 401 without a valid token and 403
    // outside the scopes of the token.
    static async ValueTask<object?> AuthorizeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var context = invocation.HttpContext;
        var owner = context.Request.RouteValues["owner"] as string ?? "";
        var repo = context.Request.RouteValues["repo"] as string ?? "";

        if (!GitRepositories.IsValidName(owner) || !GitRepositories.IsValidName(repo))
        {
            return NotFound();
        }

        var tokens = context.RequestServices.GetRequiredService<TokenRegistry>();
        var token = TokenRegistry.TokenOf(context.Request);
        var grant = tokens.Find(token);

        if (grant is null)
        {
            return Error(StatusCodes.Status401Unauthorized, token is null ? "Requires authentication" : "Bad credentials");
        }

        var required = context.GetEndpoint()?.Metadata.GetMetadata<RequiredPermission>();

        if (required is null || !TokenRegistry.Allows(grant, required.Value))
        {
            return Error(StatusCodes.Status403Forbidden, "Resource not accessible by personal access token");
        }

        context.Items[GrantItem] = grant;
        return await next(invocation);
    }

    static string Login(HttpContext context) => ((TokenGrant)context.Items[GrantItem]!).Login;

    static async Task<IResult> GetRefAsync(HttpContext context, string owner, string repo, string name, GitRepositories repositories)
    {
        var found = await repositories.RefAsync(owner, repo, $"refs/{name}");

        if (found is null)
        {
            return NotFound();
        }

        var api = ApiBase(context.Request);
        return Json(new JsonObject
        {
            ["ref"] = found.Name,
            ["node_id"] = NodeId("REF", found.Name),
            ["url"] = $"{api}/repos/{owner}/{repo}/git/{found.Name}",
            ["object"] = new JsonObject
            {
                ["sha"] = found.Sha,
                ["type"] = found.Type,
                ["url"] = $"{api}/repos/{owner}/{repo}/git/{found.Type}s/{found.Sha}",
            },
        });
    }

    // Common helpers of the routes.

    internal static string ApiBase(HttpRequest request) => $"{request.Scheme}://{request.Host}{request.PathBase}";

    internal static string Timestamp(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    internal static string NodeId(string kind, object id) =>
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{kind}:{id}"));

    internal static IResult Json(JsonNode body, int status = StatusCodes.Status200OK) =>
        Results.Json(body, (JsonSerializerOptions?)null, "application/json; charset=utf-8", status);

    internal static IResult Error(int status, string message, JsonArray? errors = null)
    {
        var body = new JsonObject
        {
            ["message"] = message,
            ["documentation_url"] = DocumentationUrl,
            ["status"] = status.ToString(CultureInfo.InvariantCulture),
        };

        if (errors is not null)
        {
            body["errors"] = errors;
        }

        return Json(body, status);
    }

    internal static IResult NotFound(string message = "Not Found") => Error(StatusCodes.Status404NotFound, message);

    internal static IResult ValidationFailed(string resource, string code, string? field = null, string? message = null)
    {
        var error = new JsonObject { ["resource"] = resource, ["code"] = code };

        if (field is not null)
        {
            error["field"] = field;
        }

        if (message is not null)
        {
            error["message"] = message;
        }

        return Error(StatusCodes.Status422UnprocessableEntity, "Validation Failed", [error]);
    }

    /// <summary>The JSON body, or the 400 "Problems parsing JSON" of GitHub.</summary>
    internal static async Task<(JsonNode? Body, IResult? Problem)> ReadBodyAsync(HttpRequest request)
    {
        try
        {
            var body = await JsonNode.ParseAsync(request.Body);
            return body is null ? (null, Error(StatusCodes.Status400BadRequest, "Problems parsing JSON")) : (body, null);
        }
        catch (JsonException)
        {
            return (null, Error(StatusCodes.Status400BadRequest, "Problems parsing JSON"));
        }
    }

    internal static string? Text(JsonNode? body, string name) =>
        body is JsonObject json && json[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    internal static bool? Flag(JsonNode? body, string name) =>
        body is JsonObject json && json[name] is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : null;

    internal static bool Has(JsonNode? body, string name) => body is JsonObject json && json.ContainsKey(name);

    /// <summary>Names of a list of labels: strings or objects with name.</summary>
    internal static List<string>? LabelNames(JsonNode? node)
    {
        if (node is not JsonArray array)
        {
            return null;
        }

        var names = new List<string>();

        foreach (var item in array)
        {
            var name = item is JsonValue value && value.TryGetValue<string>(out var text) ? text : Text(item, "name");

            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            names.Add(name);
        }

        return names;
    }

    /// <summary>A page of a list (per_page from 1 to 100, default 30), with the Link header of GitHub.</summary>
    internal static IResult Page(HttpContext context, IReadOnlyList<JsonNode> items)
    {
        var query = context.Request.Query;
        var perPage = int.TryParse(query["per_page"], NumberStyles.None, CultureInfo.InvariantCulture, out var size) ? Math.Clamp(size, 1, 100) : 30;
        var page = int.TryParse(query["page"], NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0 ? number : 1;
        var last = Math.Max(1, (items.Count + perPage - 1) / perPage);

        if (page < last)
        {
            var url = $"{ApiBase(context.Request)}{context.Request.Path}";
            var others = string.Join('&', query.Where(pair => pair.Key is not "page" and not "per_page").Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value.ToString())}"));
            var prefix = others.Length > 0 ? $"{others}&" : "";
            context.Response.Headers.Link =
                $"<{url}?{prefix}per_page={perPage}&page={page + 1}>; rel=\"next\", <{url}?{prefix}per_page={perPage}&page={last}>; rel=\"last\"";
        }

        return Json(new JsonArray(items.Skip((page - 1) * perPage).Take(perPage).Select(item => item.DeepClone()).ToArray()));
    }

    /// <summary>Sorts by creation, newest first unless direction=asc.</summary>
    internal static IEnumerable<T> Ordered<T>(HttpContext context, IEnumerable<T> items, Func<T, DateTimeOffset> created, Func<T, long> id)
    {
        var ascending = context.Request.Query["direction"] == "asc";
        return ascending
            ? items.OrderBy(created).ThenBy(id)
            : items.OrderByDescending(created).ThenByDescending(id);
    }

    internal static JsonObject User(string login) => new() { ["login"] = login, ["type"] = "User" };

    /// <summary>The REST state of a repository for GET /_control/state. Call under the lock of the state.</summary>
    internal static JsonObject StateView(HttpContext context, RepositoryState repository) => new()
    {
        ["full_name"] = repository.FullName,
        ["next_issue_number"] = repository.NextIssueNumber,
        ["next_pull_number"] = repository.NextPullNumber,
        ["issues"] = new JsonArray(repository.Issues.Select(issue =>
        {
            var view = IssueView(context, repository, issue);
            view["comment_bodies"] = new JsonArray(issue.Comments.Select(comment => (JsonNode)JsonValue.Create(comment.Body)).ToArray());
            return (JsonNode)view;
        }).ToArray()),
        ["labels"] = new JsonArray(repository.Labels.Select(label => (JsonNode)LabelView(context, repository, label)).ToArray()),
        ["pulls"] = new JsonArray(repository.Pulls.Select(pull => (JsonNode)PullView(context, repository, pull)).ToArray()),
        ["releases"] = new JsonArray(repository.Releases.Select(release => (JsonNode)ReleaseView(context, repository, release)).ToArray()),
    };
}
