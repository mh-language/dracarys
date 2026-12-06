using System.Diagnostics;
using System.Text.Json.Nodes;
using Dracarys.Fakes.Tests.Support;
using Dracarys.Fakes.TargetApp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F03-T02, F03-CA01, F03-CA02 and F03-CA03: the reference automations against the fake target
/// application, built from a clean copy of their folders (version B with the fixture patch).
/// </summary>
public sealed class ExtractOrdersTests
{
    static Task<RunningFake> StartAppAsync() => RunningFake.StartAsync(TargetApplication.Create);

    static async Task SetAsync(RunningFake app, string path, object body)
    {
        using var response = await app.PostJsonAsync(path, body);
        response.EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("extract-orders")]
    [InlineData("extract-orders-audit")]
    [InlineData("extract-orders-winforms")]
    public void Selectors_of_version_A_is_identical_to_the_fixture(string automation)
    {
        var file = File.ReadAllText(Path.Combine(Sources.Automations, automation, "Selectors.cs")).Replace("\r\n", "\n");

        Assert.Equal(FixtureDocument.SelectorsVersionA, file);
    }

    [Fact]
    public async Task Version_B_is_version_A_with_the_fixture_patch()
    {
        var b = await Automations.ExtractOrdersB();
        var selectors = File.ReadAllText(Path.Combine(b.Source, "Selectors.cs"));

        Assert.Contains("internal static bool IsOrdersGrid(string id) => id == \"orders\" || id == \"orders-v2\";", selectors);
        Assert.Equal(
            FixtureDocument.SelectorsVersionA.Replace("id == \"orders\";", "id == \"orders\" || id == \"orders-v2\";"),
            selectors);
    }

    [Fact]
    public async Task The_console_automations_build_with_warnings_as_errors()
    {
        var builds = await Task.WhenAll(Automations.ExtractOrdersA(), Automations.ExtractOrdersB(), Automations.Audit());

        Assert.All(builds, build =>
        {
            Assert.Equal(0, build.Build.ExitCode);
            Assert.True(File.Exists(build.Dll), build.Dll);
            Assert.EndsWith(".dll", build.Dll);
        });
    }

    [Theory]
    [InlineData("2026-12-03", new[] { "P-1001", "P-1002" }, 2, 20000)]
    [InlineData("2026-12-02", new[] { "P-1003" }, 1, 4000)]
    public async Task Ca01_version_A_in_the_original_layout_extracts_the_orders_of_the_date(string date, string[] ids, int total, long amount)
    {
        await using var app = await StartAppAsync();

        var run = await Automations.RunAsync(await Automations.ExtractOrdersA(), app.Url, Automations.Date(date));

        Assert.True(run.ExitCode == 0, run.Process.Output);
        AssertData(run, ids, total, amount);
        Assert.Null(run.Result!["failure"]);
        Assert.Equal($"Extracted {total} {(total == 1 ? "order" : "orders")} for {date}.", run.Result.Text("summary"));
    }

    [Fact]
    public async Task Ca02_version_A_in_the_changed_layout_exits_with_2_and_element_not_found()
    {
        await using var app = await StartAppAsync();
        await SetAsync(app, "/_control/layout", new { layout = "changed" });

        var run = await Automations.RunAsync(await Automations.ExtractOrdersA(), app.Url, Automations.Date("2026-12-03"));

        Assert.Equal(2, run.ExitCode);
        Assert.Equal("ELEMENT_NOT_FOUND", run.FailureCode);

        // The texts of the execution of issue #42 in doc/fixtures-de-teste.md.
        Assert.Equal("The orders table was not found.", run.Result.Text("summary"));
        Assert.Equal("The orders selector does not exist in the current layout.", run.Result!["failure"].Text("message"));
        Assert.Null(run.Data);
    }

    [Theory]
    [InlineData("original", "2026-12-03", new[] { "P-1001", "P-1002" }, 2, 20000)]
    [InlineData("changed", "2026-12-03", new[] { "P-1001", "P-1002" }, 2, 20000)]
    [InlineData("original", "2026-12-02", new[] { "P-1003" }, 1, 4000)]
    [InlineData("changed", "2026-12-02", new[] { "P-1003" }, 1, 4000)]
    public async Task Ca02_version_B_extracts_the_orders_in_both_layouts(string layout, string date, string[] ids, int total, long amount)
    {
        await using var app = await StartAppAsync();
        await SetAsync(app, "/_control/layout", new { layout });

        var run = await Automations.RunAsync(await Automations.ExtractOrdersB(), app.Url, Automations.Date(date));

        Assert.True(run.ExitCode == 0, run.Process.Output);
        AssertData(run, ids, total, amount);
    }

    [Fact]
    public async Task Ca03_version_A_with_the_application_unavailable_fails_with_application_unavailable()
    {
        await using var app = await StartAppAsync();
        await SetAsync(app, "/_control/mode", new { mode = "unavailable" });

        var run = await Automations.RunAsync(await Automations.ExtractOrdersA(), app.Url, Automations.Date("2026-12-03"));

        Assert.Equal(3, run.ExitCode);
        Assert.Equal("APPLICATION_UNAVAILABLE", run.FailureCode);
        Assert.Equal("The application answered HTTP 503.", run.Result!["failure"].Text("message"));
    }

    [Fact]
    public async Task An_application_that_cannot_be_reached_is_unavailable()
    {
        string url;

        await using (var app = await StartAppAsync())
        {
            url = app.Url;
        }

        var run = await Automations.RunAsync(await Automations.ExtractOrdersA(), url, Automations.Date("2026-12-03"));

        Assert.Equal(3, run.ExitCode);
        Assert.Equal("APPLICATION_UNAVAILABLE", run.FailureCode);
    }

    [Fact]
    public async Task An_application_that_holds_the_answer_longer_than_the_automation_waits_is_a_target_timeout()
    {
        await using var app = await StartAppAsync();
        await SetAsync(app, "/_control/mode", new { mode = "persistent-timeout", hold_ms = 30_000 });

        var clock = Stopwatch.StartNew();
        var run = await Automations.RunAsync(
            await Automations.ExtractOrdersA(),
            app.Url,
            Automations.Date("2026-12-03"),
            new Dictionary<string, string?> { ["DRACARYS_TARGET_TIMEOUT_SECONDS"] = "1" });

        Assert.Equal(4, run.ExitCode);
        Assert.Equal("TARGET_TIMEOUT", run.FailureCode);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), $"took {clock.Elapsed}");
    }

    [Fact]
    public async Task A_run_held_by_controlled_slow_ends_after_the_release_of_the_barrier()
    {
        await using var app = await StartAppAsync();
        await SetAsync(app, "/_control/mode", new { mode = "controlled-slow" });

        var run = Automations.RunAsync(await Automations.ExtractOrdersA(), app.Url, Automations.Date("2026-12-03"));
        await FakeTargetAppTests.WaitUntilAsync(
            async () => (await app.GetJsonAsync("/_control/barrier"))["received_first"]!.GetValue<bool>(),
            timeoutMs: 30_000);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(run.IsCompleted);

        using var release = await app.PostAsync("/_control/barrier/release");
        var finished = await run.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.True(finished.ExitCode == 0, finished.Process.Output);
        AssertData(finished, ["P-1001", "P-1002"], 2, 20000);
    }

    [Theory]
    [InlineData("{}", "reference_date: missing.")]
    [InlineData("{\"reference_date\":\"03/12/2026\"}", "reference_date: expected format: YYYY-MM-DD.")]
    [InlineData("{\"reference_date\":\"2026-02-30\"}", "reference_date: expected format: YYYY-MM-DD.")]
    [InlineData("{\"reference_date\":20261203}", "reference_date: missing.")]
    public async Task Invalid_parameters_fail_with_invalid_parameters_and_exit_1(string parameters, string message)
    {
        await using var app = await StartAppAsync();

        var run = await Automations.RunAsync(await Automations.ExtractOrdersA(), app.Url, (JsonObject)JsonNode.Parse(parameters)!);

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("INVALID_PARAMETERS", run.FailureCode);
        Assert.Equal(message, run.Result!["failure"].Text("message"));
        Assert.Equal(0, (await app.GetJsonAsync("/_control/state"))["requests"]!.GetValue<int>());
    }

    [Theory]
    [InlineData(null, null, "DRACARYS_TARGET_URL: missing.")]
    [InlineData("ftp://127.0.0.1/", null, "DRACARYS_TARGET_URL: expected format: absolute http or https URL.")]
    [InlineData("http://127.0.0.1:9/", "abc", "DRACARYS_TARGET_TIMEOUT_SECONDS: expected format: positive integer (seconds).")]
    [InlineData("http://127.0.0.1:9/", "0", "DRACARYS_TARGET_TIMEOUT_SECONDS: expected format: positive integer (seconds).")]
    public async Task Invalid_configuration_fails_with_invalid_configuration_and_exit_1(string? url, string? timeout, string message)
    {
        var run = await Automations.RunAsync(
            await Automations.ExtractOrdersA(),
            url,
            Automations.Date("2026-12-03"),
            new Dictionary<string, string?> { ["DRACARYS_TARGET_TIMEOUT_SECONDS"] = timeout });

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("INVALID_CONFIGURATION", run.FailureCode);
        Assert.Equal(message, run.Result!["failure"].Text("message"));
    }

    [Fact]
    public async Task Without_the_result_option_the_automation_exits_with_1_and_explains_on_stderr()
    {
        var automation = await Automations.ExtractOrdersA();

        var outcome = await Processes.RunAsync(
            Processes.Dotnet,
            [automation.Dll, "--dracarys-parameters", "parameters.json"],
            Path.GetTempPath(),
            new Dictionary<string, string?> { ["DOTNET_ROLL_FORWARD"] = "Major" },
            TimeSpan.FromSeconds(60),
            Processes.CleanDotnetEnvironment);

        Assert.Equal(1, outcome.ExitCode);
        Assert.Contains("--dracarys-result: missing.", outcome.Stderr);
    }

    [Fact]
    public async Task The_audit_automation_extracts_the_same_orders_and_stays_at_version_A()
    {
        await using var app = await StartAppAsync();
        var audit = await Automations.Audit();

        var original = await Automations.RunAsync(audit, app.Url, Automations.Date("2026-12-03"));
        await SetAsync(app, "/_control/layout", new { layout = "changed" });
        var changed = await Automations.RunAsync(audit, app.Url, Automations.Date("2026-12-03"));

        Assert.True(original.ExitCode == 0, original.Process.Output);
        AssertData(original, ["P-1001", "P-1002"], 2, 20000);
        Assert.Equal(2, changed.ExitCode);
        Assert.Equal("ELEMENT_NOT_FOUND", changed.FailureCode);
    }

    [Fact]
    public async Task The_winforms_automation_compiles_for_net48_x86_with_warnings_as_errors()
    {
        // It runs only on Windows (Phase 11); here the build checks the C# 7.3 code and the
        // references of the .NET Framework, with the reference assemblies package of the SDK.
        var build = await Automations.WinForms();

        Assert.Equal(0, build.Build.ExitCode);
        Assert.EndsWith("extract-orders-winforms.exe", build.Dll);
        Assert.True(File.Exists(build.Dll), build.Dll);
    }

    [Theory]
    [InlineData("extract-orders")]
    [InlineData("extract-orders-audit")]
    public async Task The_automation_selects_only_the_orders_of_the_reference_date_when_the_page_lists_every_date(string name)
    {
        // The fake target application filters by ?date=; this page lists every order whatever the
        // date asks, so only the automation's own filter can select the orders of the date.
        await using var page = await RunningFake.StartAsync(EveryOrderPage);
        var automation = name == "extract-orders" ? await Automations.ExtractOrdersA() : await Automations.Audit();

        var december3 = await Automations.RunAsync(automation, page.Url, Automations.Date("2026-12-03"));
        var december2 = await Automations.RunAsync(automation, page.Url, Automations.Date("2026-12-02"));

        Assert.True(december3.ExitCode == 0, december3.Process.Output);
        AssertData(december3, ["P-1001", "P-1002"], 2, 20000);
        Assert.True(december2.ExitCode == 0, december2.Process.Output);
        AssertData(december2, ["P-1003"], 1, 4000);
    }

    static WebApplication EveryOrderPage(string[] args, Action<WebApplicationBuilder> configure)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure(builder);

        var app = builder.Build();
        app.MapGet("/orders", () => Results.Content(OrdersPage.Render(Layout.Original, date: null), "text/html; charset=utf-8"));
        return app;
    }

    static void AssertData(AutomationRun run, string[] ids, int total, long amount)
    {
        var data = run.Data;
        Assert.NotNull(data);
        Assert.Equal(ids, data["order_ids"]!.AsArray().Select(id => id!.GetValue<string>()));
        Assert.Equal(total, data["total_orders"]!.GetValue<int>());
        Assert.Equal(amount, data["total_amount_cents"]!.GetValue<long>());
        Assert.Equal(3, data.AsObject().Count);
    }
}
