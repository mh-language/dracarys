using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Dracarys.Fakes.Tests.Support;
using Dracarys.Fakes.TargetApp;

namespace Dracarys.Fakes.Tests;

/// <summary>F03-T05 and F03-CA04: the fake target application and its control routes.</summary>
public sealed class FakeTargetAppTests
{
    static Task<RunningFake> StartAsync(int? holdMs = null) => RunningFake.StartAsync(
        TargetApplication.Create,
        holdMs is null ? null : new Dictionary<string, string?> { [TargetApplication.HoldVariable] = holdMs.ToString() });

    [Fact]
    public async Task The_original_layout_answers_the_orders_table_with_id_orders_and_the_fixture_data()
    {
        await using var app = await StartAsync();

        using var response = await app.GetAsync("/orders?date=2026-12-03");
        var html = await response.TextAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<table id=\"orders\">", html);
        Assert.DoesNotContain("orders-v2", html);
        Assert.Contains("<tr><td>P-1002</td><td>2026-12-03</td><td>7500</td></tr>", html);
        Assert.Contains("<tr><td>P-1001</td><td>2026-12-03</td><td>12500</td></tr>", html);
        Assert.DoesNotContain("P-1003", html);

        // In the order of the fixture: the automation sorts.
        Assert.True(html.IndexOf("P-1002", StringComparison.Ordinal) < html.IndexOf("P-1001", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_date_the_page_has_every_order_of_the_fixture()
    {
        await using var app = await StartAsync();

        var html = await app.GetStringAsync("/orders");

        Assert.Contains("<tr><td>P-1003</td><td>2026-12-02</td><td>4000</td></tr>", html);
        Assert.Equal(3, OrdersPage.Orders.Count);
        Assert.All(OrdersPage.Orders, order => Assert.Contains($"<td>{order.OrderId}</td>", html));
    }

    [Fact]
    public async Task The_changed_layout_has_the_same_data_with_id_orders_v2()
    {
        await using var app = await StartAsync();
        var original = await app.GetStringAsync("/orders?date=2026-12-03");

        using var set = await app.PostJsonAsync("/_control/layout", new { layout = "changed" });
        var changed = await app.GetStringAsync("/orders?date=2026-12-03");

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.Contains("<table id=\"orders-v2\">", changed);
        Assert.DoesNotContain("<table id=\"orders\">", changed);
        Assert.Equal(original.Replace("id=\"orders\"", "id=\"orders-v2\""), changed);
    }

    [Fact]
    public async Task The_unavailable_mode_answers_503_to_every_request()
    {
        await using var app = await StartAsync();
        using var set = await app.PostJsonAsync("/_control/mode", new { mode = "unavailable" });

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await app.GetAsync("/orders?date=2026-12-03");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        Assert.Equal(3, (await app.GetJsonAsync("/_control/state"))["requests"]!.GetValue<int>());
    }

    [Fact]
    public async Task Ca04_in_controlled_slow_the_first_request_is_reported_and_answered_only_after_the_release()
    {
        await using var app = await StartAsync();
        using var set = await app.PostJsonAsync("/_control/mode", new { mode = "controlled-slow" });
        Assert.False((await app.GetJsonAsync("/_control/barrier"))["received_first"]!.GetValue<bool>());

        var request = app.GetAsync("/orders?date=2026-12-03");
        await WaitUntilAsync(async () => (await app.GetJsonAsync("/_control/barrier"))["received_first"]!.GetValue<bool>());

        var barrier = await app.GetJsonAsync("/_control/barrier");
        Assert.True(barrier["received_first"]!.GetValue<bool>());
        Assert.Equal(1, barrier["waiting"]!.GetValue<int>());

        // The answer does not leave while the barrier holds.
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.False(request.IsCompleted);

        using var release = await app.PostAsync("/_control/barrier/release");
        using var response = await request.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, release.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<table id=\"orders\">", await response.TextAsync());

        // Once released, the barrier stays open until the mode is set again.
        using var next = await app.GetAsync("/orders?date=2026-12-02").WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        Assert.Equal(0, (await app.GetJsonAsync("/_control/barrier"))["waiting"]!.GetValue<int>());
    }

    [Fact]
    public async Task Ca04_two_requests_wait_at_the_barrier_and_both_are_answered_after_the_release()
    {
        await using var app = await StartAsync();
        using var set = await app.PostJsonAsync("/_control/mode", new { mode = "controlled-slow" });

        var first = app.GetAsync("/orders?date=2026-12-03");
        var second = app.GetAsync("/orders?date=2026-12-02");
        await WaitUntilAsync(async () => (await app.GetJsonAsync("/_control/barrier"))["waiting"]!.GetValue<int>() == 2);

        Assert.False(first.IsCompleted);
        Assert.False(second.IsCompleted);

        using var release = await app.PostAsync("/_control/barrier/release");
        var answers = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        Assert.Contains("P-1003", await answers[1].TextAsync());
    }

    [Fact]
    public async Task Persistent_timeout_holds_each_answer_for_the_configured_time()
    {
        await using var app = await StartAsync(holdMs: 1500);
        using var set = await app.PostJsonAsync("/_control/mode", new { mode = "persistent-timeout" });
        Assert.Equal(1500, (await set.JsonAsync())["hold_ms"]!.GetValue<int>());

        // A client that waits less than the hold gives up.
        using var impatient = new HttpClient { BaseAddress = app.Address, Timeout = TimeSpan.FromMilliseconds(400) };
        await Assert.ThrowsAsync<TaskCanceledException>(() => impatient.GetAsync("/orders?date=2026-12-03", TestContext.Current.CancellationToken));

        var clock = Stopwatch.StartNew();
        using var response = await app.GetAsync("/orders?date=2026-12-03");

        Assert.True(clock.ElapsedMilliseconds >= 1400, $"answered after {clock.ElapsedMilliseconds} ms");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_hold_comes_from_the_variable_and_can_be_set_with_the_mode()
    {
        await using var app = await StartAsync(holdMs: 2500);
        Assert.Equal(2500, (await app.GetJsonAsync("/_control/state"))["hold_ms"]!.GetValue<int>());

        using var set = await app.PostJsonAsync("/_control/mode", new { mode = "persistent-timeout", hold_ms = 100 });
        var clock = Stopwatch.StartNew();
        using var response = await app.GetAsync("/orders?date=2026-12-03");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.InRange(clock.ElapsedMilliseconds, 90, 2000);

        await using var standard = await StartAsync();
        Assert.Equal(TargetApplication.DefaultHoldMs, (await standard.GetJsonAsync("/_control/state"))["hold_ms"]!.GetValue<int>());
    }

    [Fact]
    public async Task Reset_returns_to_the_original_layout_the_normal_mode_and_a_closed_barrier()
    {
        await using var app = await StartAsync(holdMs: 1000);
        (await app.PostJsonAsync("/_control/layout", new { layout = "changed" })).Dispose();
        (await app.PostJsonAsync("/_control/mode", new { mode = "controlled-slow", hold_ms = 5 })).Dispose();
        var held = app.GetAsync("/orders");
        await WaitUntilAsync(async () => (await app.GetJsonAsync("/_control/barrier"))["received_first"]!.GetValue<bool>());

        using var reset = await app.PostAsync("/_control/reset");
        using var released = await held.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        var state = await app.GetJsonAsync("/_control/state");

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, released.StatusCode);
        Assert.Equal("original", state.Text("layout"));
        Assert.Equal("normal", state.Text("mode"));
        Assert.Equal(1000, state["hold_ms"]!.GetValue<int>());
        Assert.False(state["received_first"]!.GetValue<bool>());
        Assert.Equal(0, state["requests"]!.GetValue<int>());
        Assert.Contains("<table id=\"orders\">", await app.GetStringAsync("/orders"));
    }

    [Theory]
    [InlineData("/_control/layout", "{\"layout\":\"orders-v2\"}")]
    [InlineData("/_control/layout", "{}")]
    [InlineData("/_control/mode", "{\"mode\":\"slow\"}")]
    [InlineData("/_control/mode", "{\"mode\":\"persistent-timeout\",\"hold_ms\":-1}")]
    [InlineData("/_control/mode", "not json")]
    public async Task An_invalid_control_value_answers_400_and_changes_nothing(string path, string body)
    {
        await using var app = await StartAsync();

        using var response = await app.PostAsync(path, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
        var state = await app.GetJsonAsync("/_control/state");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("original", state.Text("layout"));
        Assert.Equal("normal", state.Text("mode"));
    }

    [Fact]
    public async Task A_malformed_date_answers_400()
    {
        await using var app = await StartAsync();

        using var response = await app.GetAsync("/orders?date=03/12/2026");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    internal static async Task WaitUntilAsync(Func<Task<bool>> condition, int timeoutMs = 10_000)
    {
        var clock = Stopwatch.StartNew();

        while (!await condition())
        {
            Assert.True(clock.ElapsedMilliseconds < timeoutMs, "condition not met in time");
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
    }
}
