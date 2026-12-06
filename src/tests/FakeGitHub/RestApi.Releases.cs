using System.Text.Json.Nodes;

namespace Dracarys.Fakes.GitHub;

public static partial class RestApi
{
    static void MapReleases(RouteGroupBuilder repository)
    {
        repository.MapPost("/releases", CreateReleaseAsync).Requires(Permission.ReleasesWrite);
        repository.MapGet("/releases", ListReleases).Requires(Permission.ReleasesRead);
        repository.MapGet("/releases/tags/{**tag}", GetReleaseByTag).Requires(Permission.ReleasesRead);
    }

    // A second release with the same tag answers 422 already_exists. When the bare repository
    // exists and the release is not a draft, a missing tag is created on target_commitish, as GitHub
    // does; a target that does not resolve answers 422.
    static async Task<IResult> CreateReleaseAsync(HttpContext context, string owner, string repo, GitHubState state, GitRepositories repositories, TimeProvider clock)
    {
        var (body, problem) = await ReadBodyAsync(context.Request);

        if (problem is not null)
        {
            return problem;
        }

        var tag = Text(body, "tag_name");

        if (string.IsNullOrWhiteSpace(tag))
        {
            return ValidationFailed("Release", "missing_field", "tag_name");
        }

        var target = Text(body, "target_commitish") is { Length: > 0 } commitish ? commitish : "main";
        var draft = Flag(body, "draft") ?? false;
        ReleaseRecord release;
        RepositoryState repository;

        lock (state.Gate)
        {
            repository = state.Repository(owner, repo);

            if (repository.Releases.Any(existing => existing.TagName == tag))
            {
                return ValidationFailed("Release", "already_exists", "tag_name");
            }

            release = new ReleaseRecord(state.NewId(), tag, Login(context), clock.GetUtcNow())
            {
                TargetCommitish = target,
                Name = Text(body, "name"),
                Body = Text(body, "body"),
                Draft = draft,
                Prerelease = Flag(body, "prerelease") ?? false,
            };
            repository.Releases.Add(release);
        }

        if (!draft && repositories.Exists(owner, repo) && await repositories.RefAsync(owner, repo, $"refs/tags/{tag}") is null)
        {
            var sha = await repositories.ResolveCommitAsync(owner, repo, target);

            if (sha is null || !await repositories.CreateRefAsync(owner, repo, $"refs/tags/{tag}", sha))
            {
                lock (state.Gate)
                {
                    repository.Releases.Remove(release);
                }

                return ValidationFailed("Release", "invalid", sha is null ? "target_commitish" : "tag_name");
            }
        }

        lock (state.Gate)
        {
            var view = ReleaseView(context, repository, release);
            context.Response.Headers.Location = view["url"]!.GetValue<string>();
            return Json(view, StatusCodes.Status201Created);
        }
    }

    static IResult ListReleases(HttpContext context, string owner, string repo, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            return Page(context, Ordered(context, repository.Releases, release => release.CreatedAt, release => release.Id)
                .Select(release => (JsonNode)ReleaseView(context, repository, release)).ToList());
        }
    }

    static IResult GetReleaseByTag(HttpContext context, string owner, string repo, string tag, GitHubState state)
    {
        lock (state.Gate)
        {
            var repository = state.Repository(owner, repo);
            var release = repository.Releases.FirstOrDefault(candidate => candidate.TagName == tag && !candidate.Draft);
            return release is null ? NotFound() : Json(ReleaseView(context, repository, release));
        }
    }

    static JsonObject ReleaseView(HttpContext context, RepositoryState repository, ReleaseRecord release)
    {
        var api = $"{ApiBase(context.Request)}/repos/{repository.FullName}";
        var html = context.RequestServices.GetRequiredService<GitHubOptions>().HtmlUrl;

        return new JsonObject
        {
            ["id"] = release.Id,
            ["node_id"] = NodeId("RE", release.Id),
            ["tag_name"] = release.TagName,
            ["target_commitish"] = release.TargetCommitish,
            ["name"] = release.Name,
            ["body"] = release.Body,
            ["draft"] = release.Draft,
            ["prerelease"] = release.Prerelease,
            ["author"] = User(release.User),
            ["assets"] = new JsonArray(),
            ["url"] = $"{api}/releases/{release.Id}",
            ["html_url"] = $"{html}/{repository.FullName}/releases/tag/{release.TagName}",
            ["created_at"] = Timestamp(release.CreatedAt),
            ["published_at"] = release.Draft ? null : Timestamp(release.CreatedAt),
        };
    }
}
