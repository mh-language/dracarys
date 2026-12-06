using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Dracarys.Fakes.GitHub;
using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F03-T06, F03-T08 (tokens, faults of REST routes, state and reset), F03-CA07 and F03-CA08:
/// the REST API of the FakeGitHub.
/// </summary>
public sealed class FakeGitHubRestTests
{
    const string Base = GitHubFake.RestBase;
    const string Drogon = "token-drogon";
    const string Raven = "token-raven";
    const string Gendry = "token-gendry";
    const string Samwell = "token-samwell";

    static readonly object FixPull = new { title = "Fix #42", head = "fix/42-extract-orders", @base = "main", body = "Closes #42" };

    [Fact]
    public async Task Issues_start_at_42_and_are_created_read_listed_by_label_and_state_and_edited()
    {
        await using var github = await GitHubFake.StartAsync();

        using var created = await github.PostAsync($"{Base}/issues", Drogon, new
        {
            title = "Extract orders fails after the table selector changed",
            body = "## Failure data",
            labels = new[] { "dracarys:fix" },
        });
        var issue = await created.JsonAsync();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(42, issue["number"]!.GetValue<int>());
        Assert.Equal("open", issue.Text("state"));
        Assert.Equal("drogon", issue["user"].Text("login"));
        Assert.Equal("https://github.example.test/fixtures/automations/issues/42", issue.Text("html_url"));
        Assert.Equal($"{github.Fake.Url}{Base}/issues/42", created.Headers.Location?.ToString());
        Assert.Equal("dracarys:fix", Assert.Single(issue["labels"]!.AsArray()).Text("name"));

        using var other = await github.PostAsync($"{Base}/issues", Drogon, new { title = "Another" });
        Assert.Equal(43, (await other.JsonAsync())["number"]!.GetValue<int>());

        using var byLabel = await github.GetAsync($"{Base}/issues?labels=dracarys:fix&state=open", Drogon);
        Assert.Equal(42, Assert.Single((await byLabel.JsonAsync()).AsArray())!["number"]!.GetValue<int>());

        using var closed = await github.SendAsync(HttpMethod.Patch, $"{Base}/issues/43", Gendry, new { state = "closed" });
        Assert.Equal("closed", (await closed.JsonAsync()).Text("state"));

        using var open = await github.GetAsync($"{Base}/issues", Gendry);
        using var all = await github.GetAsync($"{Base}/issues?state=all", Gendry);
        using var onlyClosed = await github.GetAsync($"{Base}/issues?state=closed", Gendry);
        Assert.Equal([42], (await open.JsonAsync()).AsArray().Select(item => item!["number"]!.GetValue<int>()));
        Assert.Equal([43, 42], (await all.JsonAsync()).AsArray().Select(item => item!["number"]!.GetValue<int>()));
        Assert.Equal([43], (await onlyClosed.JsonAsync()).AsArray().Select(item => item!["number"]!.GetValue<int>()));

        using var read = await github.GetAsync($"{Base}/issues/42", Gendry);
        Assert.Equal("## Failure data", (await read.JsonAsync()).Text("body"));

        using var missing = await github.GetAsync($"{Base}/issues/99", Gendry);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("Not Found", (await missing.JsonAsync()).Text("message"));
    }

    [Fact]
    public async Task Issue_labels_are_added_replaced_edited_and_removed()
    {
        await using var github = await GitHubFake.StartAsync();
        (await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue", labels = new[] { "dracarys:fix" } })).Dispose();

        using var added = await github.PostAsync($"{Base}/issues/42/labels", Gendry, new { labels = new[] { "dracarys:in-progress" } });
        Assert.Equal(["dracarys:fix", "dracarys:in-progress"], Names(await added.JsonAsync()));

        using var removed = await github.SendAsync(HttpMethod.Delete, $"{Base}/issues/42/labels/dracarys:in-progress", Gendry);
        Assert.Equal(["dracarys:fix"], Names(await removed.JsonAsync()));

        using var notThere = await github.SendAsync(HttpMethod.Delete, $"{Base}/issues/42/labels/dracarys%3Ain-review", Gendry);
        Assert.Equal(HttpStatusCode.NotFound, notThere.StatusCode);

        using var replaced = await github.SendAsync(HttpMethod.Put, $"{Base}/issues/42/labels", Gendry, new[] { "dracarys:fix", "dracarys:in-review" });
        Assert.Equal(["dracarys:fix", "dracarys:in-review"], Names(await replaced.JsonAsync()));

        using var edited = await github.SendAsync(HttpMethod.Patch, $"{Base}/issues/42", Gendry, new { labels = new[] { "dracarys:in-review" } });
        Assert.Equal(["dracarys:in-review"], Names((await edited.JsonAsync())["labels"]!));

        using var listed = await github.GetAsync($"{Base}/issues/42/labels", Gendry);
        Assert.Equal(["dracarys:in-review"], Names(await listed.JsonAsync()));
    }

    [Fact]
    public async Task Issue_comments_are_created_and_listed_in_order()
    {
        await using var github = await GitHubFake.StartAsync();
        (await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue" })).Dispose();

        using var first = await github.PostAsync($"{Base}/issues/42/comments", Gendry, new { body = "automation_id is missing" });
        using var second = await github.PostAsync($"{Base}/issues/42/comments", Gendry, new { body = "second" });
        using var empty = await github.PostAsync($"{Base}/issues/42/comments", Gendry, new { body = "" });
        using var list = await github.GetAsync($"{Base}/issues/42/comments", Gendry);
        using var issue = await github.GetAsync($"{Base}/issues/42", Gendry);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("gendry", (await first.JsonAsync())["user"].Text("login"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        Assert.Equal(["automation_id is missing", "second"], (await list.JsonAsync()).AsArray().Select(item => item.Text("body")));
        Assert.Equal(2, (await issue.JsonAsync())["comments"]!.GetValue<int>());
    }

    [Fact]
    public async Task Labels_are_created_listed_and_read_and_a_repeated_name_answers_422()
    {
        await using var github = await GitHubFake.StartAsync();

        using var created = await github.PostAsync($"{Base}/labels", Gendry, new { name = "dracarys:fix", color = "d73a4a", description = "Fix" });
        using var repeated = await github.PostAsync($"{Base}/labels", Gendry, new { name = "DRACARYS:FIX" });
        using var read = await github.GetAsync($"{Base}/labels/dracarys:fix", Drogon);
        using var list = await github.GetAsync($"{Base}/labels", Drogon);
        using var missing = await github.GetAsync($"{Base}/labels/unknown", Drogon);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, repeated.StatusCode);
        Assert.Equal("already_exists", (await repeated.JsonAsync())["errors"]![0].Text("code"));
        Assert.Equal("d73a4a", (await read.JsonAsync()).Text("color"));
        Assert.Equal(["dracarys:fix"], Names(await list.JsonAsync()));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Ca07_the_first_pull_request_is_100_and_another_for_the_same_open_head_and_base_answers_422()
    {
        await using var github = await GitHubFake.StartAsync();

        using var first = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        using var second = await github.PostAsync($"{Base}/pulls", Raven, new { title = "Again", head = "fixtures:fix/42-extract-orders", @base = "main" });
        var pull = await first.JsonAsync();
        var error = await second.JsonAsync();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(100, pull["number"]!.GetValue<int>());
        Assert.Equal("raven", pull["user"].Text("login"));
        Assert.Equal("fix/42-extract-orders", pull["head"].Text("ref"));
        Assert.Equal("main", pull["base"].Text("ref"));
        Assert.Equal("https://github.example.test/fixtures/automations/pull/100", pull.Text("html_url"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        Assert.Equal("Validation Failed", error.Text("message"));
        Assert.StartsWith("A pull request already exists", error["errors"]![0].Text("message"));
        Assert.Equal("A pull request already exists for fixtures:fix/42-extract-orders.", error["errors"]![0].Text("message"));

        // Another base is another pull request.
        using var otherBase = await github.PostAsync($"{Base}/pulls", Raven, new { title = "Other", head = "fix/42-extract-orders", @base = "release" });
        Assert.Equal(101, (await otherBase.JsonAsync())["number"]!.GetValue<int>());
    }

    [Fact]
    public async Task Ca07_of_twenty_simultaneous_requests_for_the_same_head_and_base_exactly_one_creates_the_pull_request()
    {
        await using var github = await GitHubFake.StartAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => github.PostAsync($"{Base}/pulls", Raven, FixPull)));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, answers.Count(answer => answer.StatusCode == HttpStatusCode.UnprocessableEntity));
        var state = await github.Fake.GetJsonAsync("/_control/state");
        Assert.Equal(100, Assert.Single(state["repositories"]![0]!["pulls"]!.AsArray())!["number"]!.GetValue<int>());

        foreach (var answer in answers)
        {
            answer.Dispose();
        }
    }

    [Fact]
    public async Task A_closed_pull_request_frees_the_head_and_pulls_are_listed_by_head_and_state()
    {
        await using var github = await GitHubFake.StartAsync();
        (await github.PostAsync($"{Base}/pulls", Raven, FixPull)).Dispose();
        (await github.PostAsync($"{Base}/pulls", Raven, new { title = "Other", head = "fix/43-extract-orders-audit", @base = "main" })).Dispose();

        using var byHead = await github.GetAsync($"{Base}/pulls?head=fixtures:fix/42-extract-orders", Raven);
        Assert.Equal([100], Numbers(await byHead.JsonAsync()));

        using var withoutOwner = await github.GetAsync($"{Base}/pulls?head=fix/42-extract-orders", Raven);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, withoutOwner.StatusCode);

        using var closed = await github.SendAsync(HttpMethod.Patch, $"{Base}/pulls/100", Raven, new { state = "closed" });
        Assert.Equal("closed", (await closed.JsonAsync()).Text("state"));

        using var again = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        Assert.Equal(102, (await again.JsonAsync())["number"]!.GetValue<int>());

        using var open = await github.GetAsync($"{Base}/pulls?head=fixtures:fix/42-extract-orders", Raven);
        using var all = await github.GetAsync($"{Base}/pulls?head=fixtures:fix/42-extract-orders&state=all", Raven);
        using var one = await github.GetAsync($"{Base}/pulls/100", Raven);
        Assert.Equal([102], Numbers(await open.JsonAsync()));
        Assert.Equal([102, 100], Numbers(await all.JsonAsync()));
        Assert.Equal("closed", (await one.JsonAsync()).Text("state"));
    }

    [Fact]
    public async Task Ca08_token_drogon_cannot_create_a_pull_request_and_token_raven_can()
    {
        await using var github = await GitHubFake.StartAsync();

        using var drogon = await github.PostAsync($"{Base}/pulls", Drogon, FixPull);
        using var raven = await github.PostAsync($"{Base}/pulls", Raven, FixPull);

        Assert.Equal(HttpStatusCode.Forbidden, drogon.StatusCode);
        Assert.Equal("Resource not accessible by personal access token", (await drogon.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.Created, raven.StatusCode);
        Assert.Equal(100, (await raven.JsonAsync())["number"]!.GetValue<int>());
    }

    public static TheoryData<string, string, int> Scopes => new()
    {
        { Drogon, "create-issue", 201 },
        { Gendry, "create-issue", 201 },
        { Raven, "create-issue", 403 },
        { Samwell, "create-issue", 403 },
        { Raven, "create-pull", 201 },
        { Gendry, "create-pull", 403 },
        { Samwell, "create-pull", 403 },
        { Raven, "read-ref", 200 },
        { Gendry, "read-ref", 200 },
        { Samwell, "read-ref", 200 },
        { Drogon, "read-ref", 403 },
        { Samwell, "create-release", 201 },
        { Gendry, "create-release", 403 },
        { Raven, "create-release", 403 },
        { Raven, "list-releases", 200 },
        { Samwell, "list-releases", 200 },
        { Drogon, "list-releases", 403 },
        { Drogon, "list-pulls", 403 },
        { Gendry, "edit-labels", 200 },
        { Samwell, "edit-labels", 403 },
    };

    [Theory]
    [MemberData(nameof(Scopes))]
    public async Task Each_route_checks_the_scope_of_the_token(string token, string operation, int status)
    {
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        (await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue" })).Dispose();

        using var response = operation switch
        {
            "create-issue" => await github.PostAsync($"{Base}/issues", token, new { title = "New" }),
            "create-pull" => await github.PostAsync($"{Base}/pulls", token, new { title = "Self", head = "main", @base = "main" }),
            "read-ref" => await github.GetAsync($"{Base}/git/ref/heads/main", token),
            "create-release" => await github.PostAsync($"{Base}/releases", token, new { tag_name = "v1" }),
            "list-releases" => await github.GetAsync($"{Base}/releases", token),
            "list-pulls" => await github.GetAsync($"{Base}/pulls", token),
            "edit-labels" => await github.PostAsync($"{Base}/issues/42/labels", token, new[] { "dracarys:in-progress" }),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };

        Assert.Equal(status, (int)response.StatusCode);
    }

    [Fact]
    public async Task Without_a_token_or_with_an_unknown_token_the_answer_is_401()
    {
        await using var github = await GitHubFake.StartAsync();

        using var without = await github.GetAsync($"{Base}/issues", null);
        using var unknown = await github.GetAsync($"{Base}/issues", "token-unknown");

        Assert.Equal(HttpStatusCode.Unauthorized, without.StatusCode);
        Assert.Equal("Requires authentication", (await without.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal("Bad credentials", (await unknown.JsonAsync()).Text("message"));
    }

    [Fact]
    public async Task The_ref_of_a_branch_comes_from_the_bare_repository()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();

        using var main = await github.GetAsync($"{Base}/git/ref/heads/main", Raven);
        using var missing = await github.GetAsync($"{Base}/git/ref/heads/fix/42-extract-orders", Raven);
        using var otherRepository = await github.GetAsync("/repos/fixtures/other/git/ref/heads/main", Raven);
        var body = await main.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, main.StatusCode);
        Assert.Equal("refs/heads/main", body.Text("ref"));
        Assert.Equal(sha, body["object"].Text("sha"));
        Assert.Equal("commit", body["object"].Text("type"));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherRepository.StatusCode);

        // A branch with slashes, pushed to the bare repository, is found by its full name.
        await GitCli.MustAsync(github.BarePath(), null, "update-ref", "refs/heads/fix/42-extract-orders", sha);
        using var fix = await github.GetAsync($"{Base}/git/ref/heads/fix/42-extract-orders", Raven);
        Assert.Equal("refs/heads/fix/42-extract-orders", (await fix.JsonAsync()).Text("ref"));
    }

    [Fact]
    public async Task With_the_bare_repository_a_pull_request_needs_existing_head_and_base_and_records_their_shas()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();

        using var withoutHead = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, withoutHead.StatusCode);
        Assert.Equal("head", (await withoutHead.JsonAsync())["errors"]![0].Text("field"));

        await GitCli.MustAsync(github.BarePath(), null, "update-ref", "refs/heads/fix/42-extract-orders", sha);
        using var created = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        var pull = await created.JsonAsync();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(sha, pull["head"].Text("sha"));
        Assert.Equal(sha, pull["base"].Text("sha"));
    }

    [Fact]
    public async Task Releases_are_created_with_their_tag_read_by_tag_and_listed_and_a_repeated_tag_answers_422()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();

        using var created = await github.PostAsync($"{Base}/releases", Samwell, new
        {
            tag_name = "extract-orders-legacy/net8.0/2026-12-03",
            target_commitish = "main",
            name = "Migration of extract-orders-legacy",
            body = "profile: linux-dotnet8-x64",
        });
        using var repeated = await github.PostAsync($"{Base}/releases", Samwell, new { tag_name = "extract-orders-legacy/net8.0/2026-12-03" });
        using var byTag = await github.GetAsync($"{Base}/releases/tags/extract-orders-legacy/net8.0/2026-12-03", Raven);
        using var missing = await github.GetAsync($"{Base}/releases/tags/v9", Raven);
        using var list = await github.GetAsync($"{Base}/releases", Raven);
        using var tag = await github.GetAsync($"{Base}/git/ref/tags/extract-orders-legacy/net8.0/2026-12-03", Raven);
        using var badTarget = await github.PostAsync($"{Base}/releases", Samwell, new { tag_name = "v2", target_commitish = "no-such-branch" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("samwell", (await created.JsonAsync())["author"].Text("login"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, repeated.StatusCode);
        Assert.Equal("already_exists", (await repeated.JsonAsync())["errors"]![0].Text("code"));
        Assert.Equal("profile: linux-dotnet8-x64", (await byTag.JsonAsync()).Text("body"));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Single((await list.JsonAsync()).AsArray());
        Assert.Equal(sha, (await tag.JsonAsync())["object"].Text("sha"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badTarget.StatusCode);
        Assert.Equal("target_commitish", (await badTarget.JsonAsync())["errors"]![0].Text("field"));
    }

    [Fact]
    public async Task The_numbers_come_from_the_variables_and_from_the_reset()
    {
        await using var github = await GitHubFake.StartAsync(new Dictionary<string, string?>
        {
            [GitHubOptions.FirstPullVariable] = "200",
            [GitHubOptions.NextIssueVariable] = "7",
        });

        using var issue = await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue" });
        using var pull = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        Assert.Equal(7, (await issue.JsonAsync())["number"]!.GetValue<int>());
        Assert.Equal(200, (await pull.JsonAsync())["number"]!.GetValue<int>());

        using var reset = await github.Fake.PostJsonAsync("/_control/reset", new { first_pull_number = 101, next_issue_number = 46 });
        using var issueAfter = await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue #46" });
        using var pullAfter = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal(46, (await issueAfter.JsonAsync())["number"]!.GetValue<int>());
        Assert.Equal(101, (await pullAfter.JsonAsync())["number"]!.GetValue<int>());

        using var plainReset = await github.Fake.PostAsync("/_control/reset");
        using var issueDefault = await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue" });
        Assert.Equal(7, (await issueDefault.JsonAsync())["number"]!.GetValue<int>());
    }

    [Fact]
    public async Task State_shows_issues_labels_pulls_releases_and_refs_and_reset_forgets_them()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();
        (await github.PostAsync($"{Base}/issues", Drogon, new { title = "Issue", labels = new[] { "dracarys:fix" } })).Dispose();
        (await github.PostAsync($"{Base}/issues/42/comments", Gendry, new { body = "noted" })).Dispose();
        (await github.PostAsync($"{Base}/pulls", Raven, new { title = "Self", head = "main", @base = "main" })).Dispose();
        (await github.PostAsync($"{Base}/releases", Samwell, new { tag_name = "v1" })).Dispose();

        var repository = Assert.Single((await github.Fake.GetJsonAsync("/_control/state"))["repositories"]!.AsArray())!;

        Assert.Equal("fixtures/automations", repository.Text("full_name"));
        Assert.Equal(42, Assert.Single(repository["issues"]!.AsArray())!["number"]!.GetValue<int>());
        Assert.Equal(["noted"], repository["issues"]![0]!["comment_bodies"]!.AsArray().Select(body => body!.GetValue<string>()));
        Assert.Equal(["dracarys:fix"], Names(repository["labels"]!));
        Assert.Equal(100, Assert.Single(repository["pulls"]!.AsArray())!["number"]!.GetValue<int>());
        Assert.Equal("v1", Assert.Single(repository["releases"]!.AsArray()).Text("tag_name"));
        Assert.Equal(sha, repository["refs"].Text("refs/heads/main"));
        Assert.Equal(sha, repository["refs"].Text("refs/tags/v1"));

        using var token = await github.Fake.PostJsonAsync("/_control/tokens", new { token = "token-extra", login = "extra", scopes = new[] { "issues" } });
        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "GET /repos/fixtures/automations/issues", count = 5 });
        using var reset = await github.Fake.PostAsync("/_control/reset");
        var after = await github.Fake.GetJsonAsync("/_control/state");
        var emptied = Assert.Single(after["repositories"]!.AsArray())!;

        Assert.Empty(emptied["issues"]!.AsArray());
        Assert.Empty(emptied["pulls"]!.AsArray());
        Assert.Empty(emptied["releases"]!.AsArray());
        Assert.Equal(sha, emptied["refs"].Text("refs/heads/main"));
        Assert.Empty(after["faults"]!.AsArray());
        Assert.DoesNotContain(after["tokens"]!.AsArray(), grant => grant.Text("token") == "token-extra");
        Assert.Equal(4, after["tokens"]!.AsArray().Count);
    }

    [Fact]
    public async Task Tokens_added_by_the_control_route_act_with_their_scopes()
    {
        await using var github = await GitHubFake.StartAsync();

        using var added = await github.Fake.PostJsonAsync("/_control/tokens", new { token = "token-reader", login = "reader", scopes = new[] { "issues" } });
        using var invalid = await github.Fake.PostJsonAsync("/_control/tokens", new { token = "token-x", login = "x", scopes = new[] { "admin" } });
        using var issue = await github.PostAsync($"{Base}/issues", "token-reader", new { title = "By reader" });
        using var pull = await github.PostAsync($"{Base}/pulls", "token-reader", FixPull);

        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("reader", (await issue.JsonAsync())["user"].Text("login"));
        Assert.Equal(HttpStatusCode.Forbidden, pull.StatusCode);
    }

    [Fact]
    public async Task A_fault_on_a_rest_route_answers_503_for_the_next_calls_and_then_the_route_works()
    {
        await using var github = await GitHubFake.StartAsync();

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "POST /repos/{owner}/{repo}/pulls", count = 2 });
        var faults = await github.Fake.GetJsonAsync("/_control/faults");
        using var first = await github.PostAsync($"{Base}/pulls", Raven, FixPull);
        using var second = await github.PostAsync($"{Base}/pulls", Drogon, FixPull);
        using var third = await github.PostAsync($"{Base}/pulls", Raven, FixPull);

        Assert.Equal(HttpStatusCode.Created, fault.StatusCode);
        Assert.Equal(2, Assert.Single(faults["faults"]!.AsArray())!["remaining"]!.GetValue<int>());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, first.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, second.StatusCode);
        Assert.Equal(HttpStatusCode.Created, third.StatusCode);
        Assert.Equal(100, (await third.JsonAsync())["number"]!.GetValue<int>());
        Assert.Empty((await github.Fake.GetJsonAsync("/_control/faults"))["faults"]!.AsArray());
    }

    [Fact]
    public async Task A_delay_fault_by_path_holds_the_call_and_then_answers_normally()
    {
        await using var github = await GitHubFake.StartAsync();

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "GET /repos/fixtures/automations/issues", delay_ms = 800 });
        var clock = Stopwatch.StartNew();
        using var delayed = await github.GetAsync($"{Base}/issues", Drogon);
        var elapsed = clock.ElapsedMilliseconds;
        clock.Restart();
        using var normal = await github.GetAsync($"{Base}/issues", Drogon);

        Assert.Equal(HttpStatusCode.OK, delayed.StatusCode);
        Assert.True(elapsed >= 750, $"answered after {elapsed} ms");
        Assert.Equal(HttpStatusCode.OK, normal.StatusCode);
        Assert.True(clock.ElapsedMilliseconds < 750);
    }

    [Theory]
    [InlineData("{\"count\":1}")]
    [InlineData("{\"target\":\"git-upload-pack\",\"count\":0}")]
    [InlineData("{\"target\":\"git-upload-pack\",\"status\":200}")]
    [InlineData("{\"target\":\"git-upload-pack\",\"delay_ms\":-5}")]
    public async Task An_invalid_fault_answers_400(string body)
    {
        await using var github = await GitHubFake.StartAsync();

        using var response = await github.Fake.PostAsync("/_control/faults", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await github.Fake.GetJsonAsync("/_control/faults"))["faults"]!.AsArray());
    }

    [Fact]
    public async Task Malformed_json_and_missing_fields_answer_the_github_errors()
    {
        await using var github = await GitHubFake.StartAsync();

        using var malformed = await github.PostAsync($"{Base}/issues", Drogon, new StringContent("{", Encoding.UTF8, "application/json"));
        using var noTitle = await github.PostAsync($"{Base}/issues", Drogon, new { body = "x" });
        using var noHead = await github.PostAsync($"{Base}/pulls", Raven, new { title = "x", @base = "main" });

        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal("Problems parsing JSON", (await malformed.JsonAsync()).Text("message"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noTitle.StatusCode);
        Assert.Equal("missing_field", (await noTitle.JsonAsync())["errors"]![0].Text("code"));
        Assert.Equal("head", (await noHead.JsonAsync())["errors"]![0].Text("field"));
    }

    static IEnumerable<string> Names(JsonNode labels) => labels.AsArray().Select(label => label.Text("name"));

    static IEnumerable<int> Numbers(JsonNode items) => items.AsArray().Select(item => item!["number"]!.GetValue<int>());
}
