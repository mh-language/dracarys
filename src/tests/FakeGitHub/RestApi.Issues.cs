using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Dracarys.Fakes.GitHub;

public static partial class RestApi
{
    static void MapIssues(RouteGroupBuilder repository)
    {
        repository.MapPost("/issues", CreateIssueAsync).Requires(Permission.Issues);
        repository.MapGet("/issues", ListIssues).Requires(Permission.Issues);
        repository.MapGet("/issues/{number:int}", GetIssue).Requires(Permission.Issues);
        repository.MapPatch("/issues/{number:int}", UpdateIssueAsync).Requires(Permission.Issues);

        repository.MapGet("/issues/{number:int}/labels", (HttpContext context, string owner, string repo, int number, GitHubState state) =>
            ChangeIssueLabels(context, owner, repo, number, state, _ => null)).Requires(Permission.Issues);
        repository.MapPost("/issues/{number:int}/labels", async (HttpContext context, string owner, string repo, int number, GitHubState state) =>
            await EditIssueLabelsAsync(context, owner, repo, number, state, replace: false)).Requires(Permission.Issues);
        repository.MapPut("/issues/{number:int}/labels", async (HttpContext context, string owner, string repo, int number, GitHubState state) =>
            await EditIssueLabelsAsync(context, owner, repo, number, state, replace: true)).Requires(Permission.Issues);
        repository.MapDelete("/issues/{number:int}/labels/{name}", (HttpContext context, string owner, string repo, int number, string name, GitHubState state) =>
            ChangeIssueLabels(context, owner, repo, number, state, issue =>
                issue.Labels.RemoveAll(label => label.Equals(name, StringComparison.OrdinalIgnoreCase)) > 0 ? null : NotFound("Label does not exist")))
            .Requires(Permission.Issues);

        repository.MapPost("/issues/{number:int}/comments", CreateCommentAsync).Requires(Permission.Issues);
        repository.MapGet("/issues/{number:int}/comments", ListComments).Requires(Permission.Issues);

        repository.MapGet("/labels", ListLabels).Requires(Permission.Issues);
        repository.MapPost("/labels", CreateLabelAsync).Requires(Permission.Issues);
        repository.MapGet("/labels/{name}", GetLabel).Requires(Permission.Issues);
    }

    static async Task<IResult> CreateIssueAsync(HttpContext context, string owner, string repo, GitHubState state, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var title = Text(body, "title");

        if (string.IsNullOrWhiteSpace(title))
        {
            return ValidationFailed("Issue", "missing_field", "title");
        }

        var labels = Has(body, "labels") ? LabelNames(body!["labels"]) : [];

        if (labels is null)
        {
            return ValidationFailed("Issue", "invalid", "labels");
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = new IssueRecord(state.NewId(), repository.NextIssueNumber++, Login(context), clock.GetUtcNow())
            {
                Title = title,
                Body = Text(body, "body"),
            };

            AddLabels(state, repository, issue, labels);
            repository.Issues.Add(issue);

            var view = IssueView(context, repository, issue);
            context.Response.Headers.Location = view["url"]!.GetValue<string>();
            return Json(view, StatusCodes.Status201Created);
        }
    }

    static IResult ListIssues(HttpContext context, string owner, string repo, GitHubState state)
    {
        var query = context.Request.Query;
        var wanted = query["state"].ToString() is { Length: > 0 } value ? value : "open";

        if (wanted is not ("open" or "closed" or "all"))
        {
            return ValidationFailed("Issue", "invalid", "state");
        }

        var labels = query["labels"].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issues = repository.Issues
                .Where(issue => wanted == "all" || issue.State == wanted)
                .Where(issue => labels.All(label => issue.Labels.Contains(label, StringComparer.OrdinalIgnoreCase)));

            return Page(context, Ordered(context, issues, issue => issue.CreatedAt, issue => issue.Id)
                .Select(issue => (JsonNode)IssueView(context, repository, issue)).ToList());
        }
    }

    static IResult GetIssue(HttpContext context, string owner, string repo, int number, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = repository.Issues.FirstOrDefault(candidate => candidate.Number == number);
            return issue is null ? NotFound() : Json(IssueView(context, repository, issue));
        }
    }

    static async Task<IResult> UpdateIssueAsync(HttpContext context, string owner, string repo, int number, GitHubState state, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        if (Has(body, "title") && string.IsNullOrWhiteSpace(Text(body, "title")))
        {
            return ValidationFailed("Issue", "invalid", "title");
        }

        var newState = Text(body, "state");

        if (Has(body, "state") && newState is not ("open" or "closed"))
        {
            return ValidationFailed("Issue", "invalid", "state");
        }

        var labels = Has(body, "labels") ? LabelNames(body!["labels"]) : null;

        if (Has(body, "labels") && labels is null)
        {
            return ValidationFailed("Issue", "invalid", "labels");
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = repository.Issues.FirstOrDefault(candidate => candidate.Number == number);

            if (issue is null)
            {
                return NotFound();
            }

            var now = clock.GetUtcNow();

            if (Text(body, "title") is { } title)
            {
                issue.Title = title;
            }

            if (Has(body, "body"))
            {
                issue.Body = Text(body, "body");
            }

            if (newState is not null && newState != issue.State)
            {
                issue.State = newState;
                issue.ClosedAt = newState == "closed" ? now : null;
                issue.StateReason = newState == "closed" ? Text(body, "state_reason") ?? "completed" : "reopened";
            }

            if (labels is not null)
            {
                issue.Labels.Clear();
                AddLabels(state, repository, issue, labels);
            }

            issue.UpdatedAt = now;
            return Json(IssueView(context, repository, issue));
        }
    }

    // POST adds the labels; PUT replaces them. The body is a list or {"labels": [...]}.
    static async Task<IResult> EditIssueLabelsAsync(HttpContext context, string owner, string repo, int number, GitHubState state, bool replace)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var labels = LabelNames(body is JsonObject json ? json["labels"] : body);

        if (labels is null)
        {
            return ValidationFailed("Label", "invalid", "labels");
        }

        return ChangeIssueLabels(context, owner, repo, number, state, issue =>
        {
            if (replace)
            {
                issue.Labels.Clear();
            }

            AddLabels(state, state.Repository(owner, repo), issue, labels);
            return null;
        });
    }

    // Runs a change of the labels of an issue and answers with its labels.
    static IResult ChangeIssueLabels(HttpContext context, string owner, string repo, int number, GitHubState state, Func<IssueRecord, IResult?> change)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = repository.Issues.FirstOrDefault(candidate => candidate.Number == number);

            if (issue is null)
            {
                return NotFound();
            }

            var problem = change(issue);

            if (problem is not null)
            {
                return problem;
            }

            return Json(new JsonArray(issue.Labels.Select(name => (JsonNode)LabelView(context, repository, Label(repository, name)!)).ToArray()));
        }
    }

    static async Task<IResult> CreateCommentAsync(HttpContext context, string owner, string repo, int number, GitHubState state, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var text = Text(body, "body");

        if (string.IsNullOrEmpty(text))
        {
            return ValidationFailed("IssueComment", "missing_field", "body");
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = repository.Issues.FirstOrDefault(candidate => candidate.Number == number);

            if (issue is null)
            {
                return NotFound();
            }

            var comment = new CommentRecord(state.NewId(), text, Login(context), clock.GetUtcNow());
            issue.Comments.Add(comment);
            issue.UpdatedAt = comment.CreatedAt;

            var view = CommentView(context, repository, issue, comment);
            context.Response.Headers.Location = view["url"]!.GetValue<string>();
            return Json(view, StatusCodes.Status201Created);
        }
    }

    static IResult ListComments(HttpContext context, string owner, string repo, int number, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var issue = repository.Issues.FirstOrDefault(candidate => candidate.Number == number);

            return issue is null
                ? NotFound()
                : Page(context, issue.Comments.Select(comment => (JsonNode)CommentView(context, repository, issue, comment)).ToList());
        }
    }

    static IResult ListLabels(HttpContext context, string owner, string repo, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            return Page(context, repository.Labels
                .OrderBy(label => label.Name, StringComparer.OrdinalIgnoreCase)
                .Select(label => (JsonNode)LabelView(context, repository, label)).ToList());
        }
    }

    static async Task<IResult> CreateLabelAsync(HttpContext context, string owner, string repo, GitHubState state)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var name = Text(body, "name");

        if (string.IsNullOrWhiteSpace(name))
        {
            return ValidationFailed("Label", "missing_field", "name");
        }

        var color = (Text(body, "color") ?? "ededed").TrimStart('#');

        if (!ColorPattern().IsMatch(color))
        {
            return ValidationFailed("Label", "invalid", "color");
        }

        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);

            if (Label(repository, name) is not null)
            {
                return ValidationFailed("Label", "already_exists", "name");
            }

            var label = new LabelRecord(state.NewId(), name, color.ToLowerInvariant(), Text(body, "description"));
            repository.Labels.Add(label);

            var view = LabelView(context, repository, label);
            context.Response.Headers.Location = view["url"]!.GetValue<string>();
            return Json(view, StatusCodes.Status201Created);
        }
    }

    static IResult GetLabel(HttpContext context, string owner, string repo, string name, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var label = Label(repository, name);
            return label is null ? NotFound() : Json(LabelView(context, repository, label));
        }
    }

    static LabelRecord? Label(RepositoryState repository, string name) =>
        repository.Labels.FirstOrDefault(label => label.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    // Adds labels to an issue, creating the missing labels in the repository, as GitHub does.
    static void AddLabels(GitHubState state, RepositoryState repository, IssueRecord issue, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var label = Label(repository, name);

            if (label is null)
            {
                label = new LabelRecord(state.NewId(), name, "ededed", null);
                repository.Labels.Add(label);
            }

            if (!issue.Labels.Contains(label.Name, StringComparer.OrdinalIgnoreCase))
            {
                issue.Labels.Add(label.Name);
            }
        }
    }

    static JsonObject IssueView(HttpContext context, RepositoryState repository, IssueRecord issue)
    {
        var api = $"{ApiBase(context.Request)}/repos/{repository.FullName}";
        var html = context.RequestServices.GetRequiredService<GitHubOptions>().HtmlUrl;

        return new JsonObject
        {
            ["id"] = issue.Id,
            ["node_id"] = NodeId("I", issue.Id),
            ["number"] = issue.Number,
            ["title"] = issue.Title,
            ["body"] = issue.Body,
            ["state"] = issue.State,
            ["state_reason"] = issue.StateReason,
            ["labels"] = new JsonArray(issue.Labels.Select(name => (JsonNode)LabelView(context, repository, Label(repository, name)!)).ToArray()),
            ["comments"] = issue.Comments.Count,
            ["user"] = User(issue.User),
            ["url"] = $"{api}/issues/{issue.Number}",
            ["labels_url"] = $"{api}/issues/{issue.Number}/labels{{/name}}",
            ["comments_url"] = $"{api}/issues/{issue.Number}/comments",
            ["html_url"] = $"{html}/{repository.FullName}/issues/{issue.Number}",
            ["created_at"] = Timestamp(issue.CreatedAt),
            ["updated_at"] = Timestamp(issue.UpdatedAt),
            ["closed_at"] = issue.ClosedAt is { } closed ? Timestamp(closed) : null,
        };
    }

    static JsonObject CommentView(HttpContext context, RepositoryState repository, IssueRecord issue, CommentRecord comment)
    {
        var html = context.RequestServices.GetRequiredService<GitHubOptions>().HtmlUrl;

        return new JsonObject
        {
            ["id"] = comment.Id,
            ["node_id"] = NodeId("IC", comment.Id),
            ["body"] = comment.Body,
            ["user"] = User(comment.User),
            ["url"] = $"{ApiBase(context.Request)}/repos/{repository.FullName}/issues/comments/{comment.Id}",
            ["html_url"] = $"{html}/{repository.FullName}/issues/{issue.Number}#issuecomment-{comment.Id}",
            ["issue_url"] = $"{ApiBase(context.Request)}/repos/{repository.FullName}/issues/{issue.Number}",
            ["created_at"] = Timestamp(comment.CreatedAt),
            ["updated_at"] = Timestamp(comment.CreatedAt),
        };
    }

    static JsonObject LabelView(HttpContext context, RepositoryState repository, LabelRecord label) => new()
    {
        ["id"] = label.Id,
        ["node_id"] = NodeId("L", label.Id),
        ["url"] = $"{ApiBase(context.Request)}/repos/{repository.FullName}/labels/{Uri.EscapeDataString(label.Name)}",
        ["name"] = label.Name,
        ["color"] = label.Color,
        ["default"] = false,
        ["description"] = label.Description,
    };

    [GeneratedRegex("^[0-9a-fA-F]{6}$")]
    private static partial Regex ColorPattern();
}
