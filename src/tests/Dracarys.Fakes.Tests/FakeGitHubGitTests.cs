using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F03-T07, F03-T08 (faults of git-upload-pack and git-receive-pack, tokens over git),
/// F03-CA05, F03-CA06 and F03-CA09: git smart HTTP of the FakeGitHub, with the real git client.
/// </summary>
public sealed partial class FakeGitHubGitTests
{
    const string Raven = "token-raven";
    const string Gendry = "token-gendry";

    [Fact]
    public async Task Ca05_the_builder_repository_served_over_http_supports_clone_fetch_and_push_of_a_dracarys_ref()
    {
        await using var github = await GitHubFake.StartAsync();
        var bare = github.BarePath();
        Directory.CreateDirectory(Path.GetDirectoryName(bare)!);

        // The repository of the builder of Phase 03 (F03-T04): commit A on main, B on fixture-b.
        var build = await Processes.RunAsync(
            "mhl",
            ["run", "src/tests/test-monorepo/build.mh", "--input", $"target={bare}", "--state-dir", github.Work("mhl-state"), "--env-file", "/dev/null"],
            Sources.RepositoryRoot,
            timeout: TimeSpan.FromMinutes(2));
        Assert.True(build.ExitCode == 0, build.Output);

        var fixture = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(bare, "fixture.json"), TestContext.Current.CancellationToken))!;
        var a = fixture["a"].Text("sha");
        var b = fixture["b"].Text("sha");
        Assert.Equal("refs/heads/main", fixture["a"].Text("ref"));
        Assert.Equal("refs/heads/fixture-b", fixture["b"].Text("ref"));
        Assert.Matches(FullSha(), a);
        Assert.Matches(FullSha(), b);
        Assert.NotEqual(a, b);

        // Clone over HTTP: main is A.
        var clones = github.Work("clones");
        await GitCli.MustAsync(clones, Gendry, "clone", "--quiet", github.GitUrl(), "first");
        var first = Path.Combine(clones, "first");
        Assert.Equal(a, await GitCli.MustAsync(first, null, "rev-parse", "HEAD"));
        Assert.Equal(FixtureDocument.SelectorsVersionA, await File.ReadAllTextAsync(Path.Combine(first, "automations", "extract-orders", "Selectors.cs"), TestContext.Current.CancellationToken));

        // Fetch of B over HTTP: B is the child of A with the fixture patch.
        await GitCli.MustAsync(first, Gendry, "fetch", "--quiet", "origin", "fixture-b");
        Assert.Equal(b, await GitCli.MustAsync(first, null, "rev-parse", "FETCH_HEAD"));
        Assert.Equal(a, await GitCli.MustAsync(first, null, "rev-parse", "FETCH_HEAD^"));
        Assert.Equal(
            FixtureDocument.SelectorsVersionA.Replace("id == \"orders\";", "id == \"orders\" || id == \"orders-v2\";"),
            await GitCli.MustAsync(first, null, "show", "FETCH_HEAD:automations/extract-orders/Selectors.cs") + "\n");

        // Push of a refs/dracarys ref over HTTP, read back by another clone.
        await GitCli.MustAsync(first, Gendry, "push", "--quiet", "origin", "HEAD:refs/dracarys/teste");
        Assert.Equal($"{a}\trefs/dracarys/teste", await GitCli.MustAsync(first, Raven, "ls-remote", "origin", "refs/dracarys/teste"));

        await GitCli.MustAsync(clones, Raven, "clone", "--quiet", "--bare", github.GitUrl(), "second.git");
        var second = Path.Combine(clones, "second.git");
        await GitCli.MustAsync(second, Raven, "fetch", "--quiet", "origin", "refs/dracarys/teste:refs/dracarys/teste");
        Assert.Equal(a, await GitCli.MustAsync(second, null, "rev-parse", "refs/dracarys/teste"));

        var state = await github.Fake.GetJsonAsync("/_control/state");
        var refs = Assert.Single(state["repositories"]!.AsArray())!["refs"]!;
        Assert.Equal(a, refs.Text("refs/dracarys/teste"));
        Assert.Equal(b, refs.Text("refs/heads/fixture-b"));

        // The token is not stored in the clone.
        Assert.DoesNotContain("token-", await File.ReadAllTextAsync(Path.Combine(first, ".git", "config"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Clone_works_with_and_without_the_git_suffix_and_an_unknown_repository_answers_404()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();
        var work = github.Work("clones");

        await GitCli.MustAsync(work, Raven, "clone", "--quiet", $"{github.Fake.Url}/fixtures/automations", "plain");
        var missing = await GitCli.RunAsync(work, Raven, "clone", "--quiet", github.GitUrl("fixtures", "other"), "other");

        Assert.Equal(sha, await GitCli.MustAsync(Path.Combine(work, "plain"), null, "rev-parse", "HEAD"));
        Assert.NotEqual(0, missing.ExitCode);
        Assert.Contains("Repository not found.", missing.Stderr);
    }

    [Fact]
    public async Task Ca06_of_two_simultaneous_pushes_creating_the_same_ref_with_an_empty_lease_exactly_one_wins()
    {
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("race");
        await GitCli.MustAsync(work, Gendry, "clone", "--quiet", github.GitUrl(), "a");
        await GitCli.MustAsync(work, Gendry, "clone", "--quiet", github.GitUrl(), "b");
        var clones = new[] { Path.Combine(work, "a"), Path.Combine(work, "b") };
        var emptyTree = await GitCli.MustAsync(clones[0], null, "mktree");

        for (var round = 0; round < 10; round++)
        {
            var reference = $"refs/dracarys/reservations/issue-{round}";
            var commits = await Task.WhenAll(clones.Select((clone, index) =>
                GitCli.MustAsync(clone, null, "commit-tree", emptyTree, "-m", $"{{\"instance\":\"fixer-{index}\",\"round\":{round}}}")));

            var pushes = await Task.WhenAll(clones.Select((clone, index) =>
                GitCli.RunAsync(clone, Gendry, "push", "--porcelain", $"--force-with-lease={reference}:", "origin", $"{commits[index]}:{reference}")));

            var winners = pushes.Select((push, index) => (push, index)).Where(pair => pair.push.ExitCode == 0).ToList();
            Assert.True(winners.Count == 1, $"round {round}: {string.Join("\n---\n", pushes.Select(push => push.Output))}");

            var remote = await GitCli.MustAsync(clones[0], Gendry, "ls-remote", "origin", reference);
            Assert.Equal($"{commits[winners[0].index]}\t{reference}", remote);

            var loser = pushes[1 - winners[0].index];
            Assert.Matches("reference already exists|stale info|failed to lock|fetch first", loser.Stdout + loser.Stderr);
        }
    }

    [Fact]
    public async Task Ca06_a_later_push_with_an_empty_lease_is_rejected_as_stale_and_the_first_reservation_stays()
    {
        // In the race above, the server's ref lock already refuses the second creation, with or
        // without the lease. Here the second push starts after the first one: only the lease protects.
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("lease");
        await GitCli.MustAsync(work, Gendry, "clone", "--quiet", github.GitUrl(), "a");
        await GitCli.MustAsync(work, Gendry, "clone", "--quiet", github.GitUrl(), "b");
        var first = Path.Combine(work, "a");
        var second = Path.Combine(work, "b");
        var emptyTree = await GitCli.MustAsync(first, null, "mktree");
        const string reference = "refs/dracarys/reservations/issue-42";
        var firstCommit = await GitCli.MustAsync(first, null, "commit-tree", emptyTree, "-m", "{\"instance\":\"fixer-0\"}");
        var secondCommit = await GitCli.MustAsync(second, null, "commit-tree", emptyTree, "-m", "{\"instance\":\"fixer-1\"}");

        await GitCli.MustAsync(first, Gendry, "push", "--porcelain", $"--force-with-lease={reference}:", "origin", $"{firstCommit}:{reference}");
        var late = await GitCli.RunAsync(second, Gendry, "push", "--porcelain", $"--force-with-lease={reference}:", "origin", $"{secondCommit}:{reference}");

        Assert.NotEqual(0, late.ExitCode);
        Assert.Contains("stale info", late.Stdout + late.Stderr);
        Assert.Equal($"{firstCommit}\t{reference}", await GitCli.MustAsync(first, Gendry, "ls-remote", "origin", reference));
    }

    [Fact]
    public async Task A_fault_with_skip_lets_the_first_fetch_through_and_fails_the_next_two()
    {
        // pull-failure (MO-04): the fetch finds B, and the pulls after it fail.
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("skip");
        await GitCli.MustAsync(work, Raven, "clone", "--quiet", github.GitUrl(), "local");
        var local = Path.Combine(work, "local");

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "git-upload-pack", count = 2, skip = 1 });
        Assert.Equal(HttpStatusCode.Created, fault.StatusCode);
        Assert.Equal(1, (await fault.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!["skip"]!.GetValue<int>());

        var outcomes = new List<int>();

        for (var call = 0; call < 4; call++)
        {
            outcomes.Add((await GitCli.RunAsync(local, Raven, "fetch", "origin")).ExitCode);
        }

        Assert.Equal(0, outcomes[0]);
        Assert.NotEqual(0, outcomes[1]);
        Assert.NotEqual(0, outcomes[2]);
        Assert.Equal(0, outcomes[3]);
        Assert.Empty((await github.Fake.GetJsonAsync("/_control/faults"))["faults"]!.AsArray());
    }

    [Fact]
    public async Task Ca09_with_a_fault_for_the_next_two_upload_packs_two_fetches_fail_and_the_third_completes()
    {
        await using var github = await GitHubFake.StartAsync();
        var sha = await github.CreateRepositoryAsync();
        var work = github.Work("fetch");
        await GitCli.MustAsync(work, Raven, "clone", "--quiet", github.GitUrl(), "local");
        var local = Path.Combine(work, "local");

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "git-upload-pack", count = 2, status = 503 });
        Assert.Equal(HttpStatusCode.Created, fault.StatusCode);

        var first = await GitCli.RunAsync(local, Raven, "fetch", "origin");
        var second = await GitCli.RunAsync(local, Raven, "fetch", "origin");
        var third = await GitCli.RunAsync(local, Raven, "fetch", "origin");

        Assert.NotEqual(0, first.ExitCode);
        Assert.Contains("503", first.Stderr);
        Assert.NotEqual(0, second.ExitCode);
        Assert.Contains("503", second.Stderr);
        Assert.True(third.ExitCode == 0, third.Output);
        Assert.Equal(sha, await GitCli.MustAsync(local, null, "rev-parse", "origin/main"));
        Assert.Empty((await github.Fake.GetJsonAsync("/_control/faults"))["faults"]!.AsArray());
    }

    [Fact]
    public async Task A_fault_of_receive_pack_fails_the_next_push_and_leaves_fetch_alone()
    {
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("push");
        await GitCli.MustAsync(work, Gendry, "clone", "--quiet", github.GitUrl(), "local");
        var local = Path.Combine(work, "local");

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "git-receive-pack", count = 1 });

        var fetch = await GitCli.RunAsync(local, Gendry, "fetch", "origin");
        var failed = await GitCli.RunAsync(local, Gendry, "push", "origin", "HEAD:refs/heads/fix/42-extract-orders");
        var pushed = await GitCli.RunAsync(local, Gendry, "push", "origin", "HEAD:refs/heads/fix/42-extract-orders");

        Assert.True(fetch.ExitCode == 0, fetch.Output);
        Assert.NotEqual(0, failed.ExitCode);
        Assert.Contains("503", failed.Stderr);
        Assert.True(pushed.ExitCode == 0, pushed.Output);
    }

    [Fact]
    public async Task A_delay_fault_of_upload_pack_slows_the_fetch_down_and_the_fetch_completes()
    {
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("delay");
        await GitCli.MustAsync(work, Raven, "clone", "--quiet", github.GitUrl(), "local");

        using var fault = await github.Fake.PostJsonAsync("/_control/faults", new { target = "git-upload-pack", delay_ms = 1000 });
        var clock = Stopwatch.StartNew();
        var fetch = await GitCli.RunAsync(Path.Combine(work, "local"), Raven, "fetch", "origin");

        Assert.True(fetch.ExitCode == 0, fetch.Output);
        Assert.True(clock.ElapsedMilliseconds >= 950, $"fetch took {clock.ElapsedMilliseconds} ms");
    }

    [Fact]
    public async Task Git_checks_the_token_contents_read_to_fetch_and_contents_write_to_push()
    {
        await using var github = await GitHubFake.StartAsync();
        await github.CreateRepositoryAsync();
        var work = github.Work("scopes");

        var drogon = await GitCli.RunAsync(work, "token-drogon", "clone", "--quiet", github.GitUrl(), "drogon");
        var wrong = await GitCli.RunAsync(work, "token-wrong", "ls-remote", github.GitUrl());
        var anonymous = await GitCli.RunAsync(work, null, "ls-remote", github.GitUrl());
        await GitCli.MustAsync(work, Raven, "clone", "--quiet", github.GitUrl(), "raven");
        var raven = Path.Combine(work, "raven");
        var ravenPush = await GitCli.RunAsync(raven, Raven, "push", "origin", "HEAD:refs/dracarys/available");
        var samwellPush = await GitCli.RunAsync(raven, "token-samwell", "push", "origin", "HEAD:refs/dracarys/migration/2026-12-03");
        var gendryPush = await GitCli.RunAsync(raven, Gendry, "push", "origin", "HEAD:refs/dracarys/reservations/issue-42");

        Assert.NotEqual(0, drogon.ExitCode);
        Assert.Contains("403", drogon.Stderr);
        Assert.Equal(128, wrong.ExitCode);
        Assert.Contains("Authentication failed", wrong.Stderr);
        Assert.NotEqual(0, anonymous.ExitCode);
        Assert.NotEqual(0, ravenPush.ExitCode);
        Assert.Contains("403", ravenPush.Stderr);
        Assert.True(samwellPush.ExitCode == 0, samwellPush.Output);
        Assert.True(gendryPush.ExitCode == 0, gendryPush.Output);
    }

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex FullSha();
}
