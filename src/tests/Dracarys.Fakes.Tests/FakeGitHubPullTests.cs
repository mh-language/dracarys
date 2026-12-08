using System.Net;
using System.Text.Json.Nodes;
using Dracarys.Fakes.GitHub;
using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F09-T01: the pull requests of the migration in the FakeGitHub. The list filters by state, head
/// and base and shows merged and merged_at; the control routes merge a pull request, moving the base
/// branch of the bare repository that git smart HTTP serves, or close it without merging (MI-02,
/// MI-09).
/// </summary>
public sealed class FakeGitHubPullTests
{
    const string Base = GitHubFake.RestBase;
    const string Raven = "token-raven";
    const string Samwell = "token-samwell";

    [Fact]
    public async Task Pulls_are_listed_by_state_head_and_base_and_show_merged_merged_at_and_closed_at()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        var c1 = await work.CommitAsync("migration/extract-orders/c1", a, "automations/extract-orders/Program.cs", "// net10.0\n");
        await work.CommitAsync("migration/audit/c2", a, "automations/audit/Program.cs", "// net10.0\n");
        await work.CommitAsync("fix/42-extract-orders", a, "automations/extract-orders/Selectors.cs", "// fix\n");
        await GitCli.MustAsync(github.BarePath(), null, "update-ref", "refs/heads/release", a);

        await OpenAsync(github, "migration/extract-orders/c1", "main");
        await OpenAsync(github, "migration/audit/c2", "main");
        await OpenAsync(github, "fix/42-extract-orders", "main");
        await OpenAsync(github, "fix/42-extract-orders", "release");

        using var merge = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        using var close = await github.Fake.PostAsync($"/_control{Base}/pulls/101/close");
        Assert.Equal(HttpStatusCode.OK, merge.StatusCode);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);

        Assert.Equal([103, 102], await NumbersAsync(github, "?"));
        Assert.Equal([103, 102], await NumbersAsync(github, "?state=open"));
        Assert.Equal([101, 100], await NumbersAsync(github, "?state=closed"));
        Assert.Equal([103, 102, 101, 100], await NumbersAsync(github, "?state=all"));
        Assert.Equal([100, 101, 102, 103], await NumbersAsync(github, "?state=all&direction=asc"));
        Assert.Empty(await NumbersAsync(github, "?head=fixtures:migration/extract-orders/c1"));
        Assert.Equal([100], await NumbersAsync(github, "?head=fixtures:migration/extract-orders/c1&state=all"));
        Assert.Equal([101], await NumbersAsync(github, "?head=fixtures:migration/audit/c2&state=closed"));
        Assert.Empty(await NumbersAsync(github, "?head=other:migration/audit/c2&state=all"));
        Assert.Equal([103, 102], await NumbersAsync(github, "?head=fixtures:fix/42-extract-orders&state=all"));
        Assert.Equal([103], await NumbersAsync(github, "?head=fixtures:fix/42-extract-orders&base=release"));
        Assert.Equal([102], await NumbersAsync(github, "?state=open&base=main"));

        using var invalid = await github.GetAsync($"{Base}/pulls?state=merged", Samwell);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.Equal("state", (await invalid.JsonAsync())["errors"]![0].Text("field"));

        // The list and GET show the same fields: merged with merged_at, closed without merge, open.
        using var listed = await github.GetAsync($"{Base}/pulls?state=all&direction=asc", Samwell);
        var pulls = (await listed.JsonAsync()).AsArray();
        var merged = await PullAsync(github, 100);
        var closed = await PullAsync(github, 101);
        var open = await PullAsync(github, 102);

        Assert.Equal(merged.ToJsonString(), pulls[0]!.ToJsonString());
        Assert.Equal(closed.ToJsonString(), pulls[1]!.ToJsonString());
        Assert.Equal(open.ToJsonString(), pulls[2]!.ToJsonString());

        Assert.Equal("closed", merged.Text("state"));
        Assert.True(merged["merged"]!.GetValue<bool>());
        Assert.Equal(merged.Text("closed_at"), merged.Text("merged_at"));
        Assert.Equal(c1, merged.Text("merge_commit_sha"));

        Assert.Equal("closed", closed.Text("state"));
        Assert.False(closed["merged"]!.GetValue<bool>());
        Assert.Null(closed["merged_at"]);
        Assert.Null(closed["merge_commit_sha"]);
        Assert.NotNull(closed["closed_at"]);

        Assert.Equal("open", open.Text("state"));
        Assert.False(open["merged"]!.GetValue<bool>());
        Assert.Null(open["merged_at"]);
        Assert.Null(open["closed_at"]);
    }

    [Fact]
    public async Task Merge_fast_forwards_the_base_when_it_is_an_ancestor_of_the_head_and_a_fetch_over_http_sees_the_head()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        const string branch = "migration/extract-orders-winforms/c1";
        var head = await work.CommitAsync(branch, a, "automations/extract-orders-winforms/dracarys.json", "{\"kind\":\"console\"}\n");

        // The Raven's copy, cloned before the merge.
        var copies = github.Work("raven");
        await GitCli.MustAsync(copies, Raven, "clone", "--quiet", github.GitUrl(), "monorepo");
        var raven = Path.Combine(copies, "monorepo");

        await OpenAsync(github, branch, "main");
        using var response = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        var pull = await response.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(pull["merged"]!.GetValue<bool>());
        Assert.Equal("closed", pull.Text("state"));
        Assert.Equal(head, pull.Text("merge_commit_sha"));
        Assert.Equal(head, pull["head"].Text("sha"));
        Assert.Equal(head, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));
        Assert.Equal(head, (await RefsAsync(github)).Text("refs/heads/main"));

        await GitCli.MustAsync(raven, Raven, "fetch", "--quiet", "origin");
        Assert.Equal(head, await GitCli.MustAsync(raven, null, "rev-parse", "origin/main"));
        Assert.Equal("{\"kind\":\"console\"}", await GitCli.MustAsync(raven, null, "show", "origin/main:automations/extract-orders-winforms/dracarys.json"));
        await AssertStillBareAsync(github);
    }

    [Fact]
    public async Task Merge_creates_a_merge_commit_when_the_base_moved_on_without_conflicts()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        const string branch = "migration/extract-orders-legacy/c1";
        var head = await work.CommitAsync(branch, a, "automations/extract-orders-legacy/Program.cs", "// migrated\n");
        await OpenAsync(github, branch, "main", "Migrate extract-orders-legacy to net10.0");
        var moved = await work.CommitAsync("main", a, "automations/other/Program.cs", "// other change\n");

        using var response = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        var pull = await response.JsonAsync();
        var bare = github.BarePath();
        var main = await GitCli.MustAsync(bare, null, "rev-parse", "refs/heads/main");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(pull["merged"]!.GetValue<bool>());
        Assert.Equal(main, pull.Text("merge_commit_sha"));
        Assert.NotEqual(moved, main);
        Assert.NotEqual(head, main);
        Assert.Equal($"{main} {moved} {head}", await GitCli.MustAsync(bare, null, "rev-list", "--parents", "-n", "1", main));
        Assert.Equal(
            $"Merge pull request #100 from fixtures/{branch}\n\nMigrate extract-orders-legacy to net10.0",
            await GitCli.MustAsync(bare, null, "log", "-1", "--format=%B", main));
        Assert.Equal(
            $"{GitRepositories.MergeAuthorName} <{GitRepositories.MergeAuthorEmail}>",
            await GitCli.MustAsync(bare, null, "log", "-1", "--format=%an <%ae>", main));

        var copies = github.Work("raven");
        await GitCli.MustAsync(copies, Raven, "clone", "--quiet", github.GitUrl(), "monorepo");
        var raven = Path.Combine(copies, "monorepo");
        Assert.Equal(main, await GitCli.MustAsync(raven, null, "rev-parse", "HEAD"));
        Assert.Equal("// migrated\n", await File.ReadAllTextAsync(Path.Combine(raven, "automations", "extract-orders-legacy", "Program.cs"), TestContext.Current.CancellationToken));
        Assert.True(File.Exists(Path.Combine(raven, "automations", "other", "Program.cs")));
        await AssertStillBareAsync(github);
    }

    [Fact]
    public async Task A_conflicting_merge_answers_409_with_the_paths_and_changes_nothing_and_the_pull_can_still_be_closed()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        const string branch = "migration/extract-orders/c1";
        await work.CommitAsync(branch, a, "README.md", "migrated repository\n");
        await OpenAsync(github, branch, "main");
        var main = await work.CommitAsync("main", a, "README.md", "changed on main\n");

        var objects = Objects(github);
        var refs = (await RefsAsync(github)).ToJsonString();

        using var response = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        var body = await response.JsonAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.StartsWith("Merge conflict between migration/extract-orders/c1 and main", body.Text("message"));
        Assert.Equal(["README.md"], body["conflicts"]!.AsArray().Select(path => path!.GetValue<string>()));
        Assert.Equal(main, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));
        Assert.Equal(refs, (await RefsAsync(github)).ToJsonString());
        Assert.Equal(objects, Objects(github));

        var pull = await PullAsync(github, 100);
        Assert.Equal("open", pull.Text("state"));
        Assert.False(pull["merged"]!.GetValue<bool>());

        using var close = await github.Fake.PostAsync($"/_control{Base}/pulls/100/close");
        var closed = await close.JsonAsync();
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        Assert.Equal("closed", closed.Text("state"));
        Assert.False(closed["merged"]!.GetValue<bool>());
        Assert.Equal(main, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));
    }

    [Fact]
    public async Task Closing_without_merge_frees_the_head_for_another_pull_request_and_closing_again_changes_nothing()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        const string branch = "migration/audit/c2";
        await work.CommitAsync(branch, a, "automations/audit/Program.cs", "// net10.0\n");
        await OpenAsync(github, branch, "main");

        using var first = await github.Fake.PostAsync($"/_control{Base}/pulls/100/close");
        var closed = await first.JsonAsync();
        using var second = await github.Fake.PostAsync($"/_control{Base}/pulls/100/close");
        var again = await second.JsonAsync();
        using var reopened = await github.PostAsync($"{Base}/pulls", Raven, new { title = "Again", head = branch, @base = "main" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(closed.Text("closed_at"), again.Text("closed_at"));
        Assert.False(again["merged"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.Created, reopened.StatusCode);
        Assert.Equal(101, (await reopened.JsonAsync())["number"]!.GetValue<int>());
        Assert.Equal(a, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));
    }

    [Fact]
    public async Task A_head_already_in_the_base_is_merged_without_moving_the_base()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        await GitCli.MustAsync(github.BarePath(), null, "update-ref", "refs/heads/migration/old/c0", a);
        var main = await work.CommitAsync("main", a, "automations/other/Program.cs", "// newer\n");
        await OpenAsync(github, "migration/old/c0", "main");

        using var response = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        var pull = await response.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(pull["merged"]!.GetValue<bool>());
        Assert.Equal(main, pull.Text("merge_commit_sha"));
        Assert.Equal(main, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));
    }

    [Fact]
    public async Task Merge_and_close_refuse_unknown_closed_and_merged_pulls_missing_branches_and_repositories_without_git()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        await work.CommitAsync("migration/a/c1", a, "a.txt", "a\n");
        await work.CommitAsync("migration/b/c1", a, "b.txt", "b\n");
        await work.CommitAsync("migration/c/c1", a, "c.txt", "c\n");
        await OpenAsync(github, "migration/a/c1", "main");
        await OpenAsync(github, "migration/b/c1", "main");
        await OpenAsync(github, "migration/c/c1", "main");

        // Unknown pull request or repository name.
        using var unknownMerge = await github.Fake.PostAsync($"/_control{Base}/pulls/999/merge");
        using var unknownClose = await github.Fake.PostAsync($"/_control{Base}/pulls/999/close");
        using var invalidName = await github.Fake.PostAsync("/_control/repos/fixtures/..git/pulls/100/merge");
        Assert.Equal(HttpStatusCode.NotFound, unknownMerge.StatusCode);
        Assert.Equal("Pull request #999 not found in fixtures/automations.", (await unknownMerge.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.NotFound, unknownClose.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, invalidName.StatusCode);

        // A merged pull request: merged once, then refused by merge, close and PATCH state=open.
        using var merged = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        using var mergedAgain = await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge");
        using var closeMerged = await github.Fake.PostAsync($"/_control{Base}/pulls/100/close");
        using var reopenMerged = await github.SendAsync(HttpMethod.Patch, $"{Base}/pulls/100", Raven, new { state = "open" });
        Assert.Equal(HttpStatusCode.OK, merged.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mergedAgain.StatusCode);
        Assert.Equal("Pull request #100 is already merged.", (await mergedAgain.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, closeMerged.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reopenMerged.StatusCode);
        Assert.True((await PullAsync(github, 100))["merged"]!.GetValue<bool>());

        // A pull request closed by PATCH, as a person would close it, is not merged.
        (await github.SendAsync(HttpMethod.Patch, $"{Base}/pulls/101", Raven, new { state = "closed" })).Dispose();
        var main = await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main");
        using var mergeClosed = await github.Fake.PostAsync($"/_control{Base}/pulls/101/merge");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mergeClosed.StatusCode);
        Assert.Equal("Pull request #101 is closed.", (await mergeClosed.JsonAsync()).Text("message"));
        Assert.False((await PullAsync(github, 101))["merged"]!.GetValue<bool>());

        // The head branch deleted after the pull request was opened.
        await GitCli.MustAsync(github.BarePath(), null, "update-ref", "-d", "refs/heads/migration/c/c1");
        using var missingHead = await github.Fake.PostAsync($"/_control{Base}/pulls/102/merge");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingHead.StatusCode);
        Assert.Equal("The branch migration/c/c1 does not exist.", (await missingHead.JsonAsync()).Text("message"));
        Assert.Equal("open", (await PullAsync(github, 102)).Text("state"));
        Assert.Equal(main, await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "refs/heads/main"));

        // A repository with REST state only: closing works; merging needs the bare repository.
        using var created = await github.PostAsync("/repos/fixtures/rest-only/pulls", Raven, new { title = "REST only", head = "migration/x/c1", @base = "main" });
        using var mergeRestOnly = await github.Fake.PostAsync("/_control/repos/fixtures/rest-only/pulls/100/merge");
        using var closeRestOnly = await github.Fake.PostAsync("/_control/repos/fixtures/rest-only/pulls/100/close");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mergeRestOnly.StatusCode);
        Assert.Contains("no bare repository", (await mergeRestOnly.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.OK, closeRestOnly.StatusCode);
        Assert.False((await closeRestOnly.JsonAsync())["merged"]!.GetValue<bool>());
    }

    [Fact]
    public async Task The_state_shows_the_merge_of_a_pull_request_and_the_reset_forgets_it_but_keeps_the_merged_base()
    {
        await using var github = await GitHubFake.StartAsync();
        var a = await github.CreateRepositoryAsync();
        var work = await Workspace.CloneAsync(github, "branches");
        var head = await work.CommitAsync("migration/extract-orders/c1", a, "x.txt", "x\n");
        await OpenAsync(github, "migration/extract-orders/c1", "main");
        (await github.Fake.PostAsync($"/_control{Base}/pulls/100/merge")).Dispose();

        var repository = Assert.Single((await github.Fake.GetJsonAsync("/_control/state"))["repositories"]!.AsArray())!;
        var pull = Assert.Single(repository["pulls"]!.AsArray())!;
        Assert.True(pull["merged"]!.GetValue<bool>());
        Assert.Equal(head, pull.Text("merge_commit_sha"));
        Assert.Equal(head, repository["refs"].Text("refs/heads/main"));

        using var reset = await github.Fake.PostAsync("/_control/reset");
        var after = Assert.Single((await github.Fake.GetJsonAsync("/_control/state"))["repositories"]!.AsArray())!;
        Assert.Empty(after["pulls"]!.AsArray());
        Assert.Equal(head, after["refs"].Text("refs/heads/main"));
    }

    static async Task OpenAsync(GitHubFake github, string head, string baseRef, string? title = null)
    {
        using var response = await github.PostAsync($"{Base}/pulls", Raven, new { title = title ?? $"Migrate {head}", head, @base = baseRef });
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.TextAsync());
    }

    static async Task<JsonNode> PullAsync(GitHubFake github, int number)
    {
        using var response = await github.GetAsync($"{Base}/pulls/{number}", Samwell);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    static async Task<List<int>> NumbersAsync(GitHubFake github, string query)
    {
        using var response = await github.GetAsync($"{Base}/pulls{query}", Samwell);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.TextAsync());
        return (await response.JsonAsync()).AsArray().Select(item => item!["number"]!.GetValue<int>()).ToList();
    }

    static async Task<JsonNode> RefsAsync(GitHubFake github) =>
        Assert.Single((await github.Fake.GetJsonAsync("/_control/state"))["repositories"]!.AsArray())!["refs"]!;

    // Every file of the object database of the bare repository, with its size.
    static List<string> Objects(GitHubFake github)
    {
        var objects = Path.Combine(github.BarePath(), "objects");
        return Directory.EnumerateFiles(objects, "*", SearchOption.AllDirectories)
            .Select(file => $"{Path.GetRelativePath(objects, file)} {new FileInfo(file).Length}")
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    // The merge runs without a working tree: the repository stays bare, with no index.
    static async Task AssertStillBareAsync(GitHubFake github)
    {
        Assert.Equal("true", await GitCli.MustAsync(github.BarePath(), null, "rev-parse", "--is-bare-repository"));
        Assert.False(File.Exists(Path.Combine(github.BarePath(), "index")));
    }

    /// <summary>A local clone of the bare repository, to push branches to it.</summary>
    sealed class Workspace(string path)
    {
        public static async Task<Workspace> CloneAsync(GitHubFake github, string name)
        {
            var work = github.Work(name);
            await GitCli.MustAsync(work, null, "clone", "--quiet", github.BarePath(), "clone");
            return new Workspace(Path.Combine(work, "clone"));
        }

        /// <summary>A commit on <paramref name="parent"/> that writes one file, pushed as the branch; returns its SHA.</summary>
        public async Task<string> CommitAsync(string branch, string parent, string file, string content)
        {
            await GitCli.MustAsync(path, null, "checkout", "--quiet", "--detach", parent);
            var target = Path.Combine(path, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await File.WriteAllTextAsync(target, content, TestContext.Current.CancellationToken);
            await GitCli.MustAsync(path, null, "add", "--", file);
            await GitCli.MustAsync(path, null, "commit", "--quiet", "-m", $"{branch}: {file}");
            await GitCli.MustAsync(path, null, "push", "--quiet", "--force", "origin", $"HEAD:refs/heads/{branch}");
            return await GitCli.MustAsync(path, null, "rev-parse", "HEAD");
        }

    }
}
