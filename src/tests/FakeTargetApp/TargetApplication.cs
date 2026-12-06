using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Json;

namespace Dracarys.Fakes.TargetApp;

/// <summary>
/// The fake target application (F03-T05). Application route: GET /orders?date=YYYY-MM-DD.
/// Control routes, without authentication, for the tests:
/// <list type="bullet">
/// <item>GET /_control/state;</item>
/// <item>POST /_control/layout {"layout": "original" | "changed"};</item>
/// <item>POST /_control/mode {"mode": "normal" | "unavailable" | "controlled-slow" | "persistent-timeout", "hold_ms"?: n};</item>
/// <item>GET /_control/barrier ({"received_first": bool, "waiting": n}) and POST /_control/barrier/release;</item>
/// <item>POST /_control/reset.</item>
/// </list>
/// persistent-timeout holds each answer for hold_ms (variable FAKE_TARGET_APP_HOLD_MS, default
/// 60000), longer than the attempt timeout of the test, and then answers as normal.
/// </summary>
public static partial class TargetApplication
{
    public const string HoldVariable = "FAKE_TARGET_APP_HOLD_MS";
    public const int DefaultHoldMs = 60_000;

    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        builder.Services.Configure<JsonOptions>(options =>
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

        var defaultHoldMs = HoldMs(builder.Configuration[HoldVariable]);
        builder.Services.AddSingleton(new TargetState(defaultHoldMs));

        var app = builder.Build();
        Map(app, defaultHoldMs);
        return app;
    }

    static int HoldMs(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultHoldMs;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var hold) && hold >= 0
            ? hold
            : throw new InvalidOperationException($"{HoldVariable}: expected format: whole number of milliseconds.");
    }

    static void Map(WebApplication app, int defaultHoldMs)
    {
        app.MapGet("/orders", OrdersAsync);

        var control = app.MapGroup("/_control");
        control.MapGet("/state", (TargetState state) => Results.Ok(state.Snapshot()));

        control.MapPost("/layout", async (HttpRequest request, TargetState state) =>
        {
            var body = await ReadObjectAsync(request);
            var layout = TargetState.ParseLayout(Text(body, "layout"));

            if (layout is null)
            {
                return BadRequest("layout: expected original or changed.");
            }

            state.SetLayout(layout.Value);
            return Results.Ok(state.Snapshot());
        });

        control.MapPost("/mode", async (HttpRequest request, TargetState state) =>
        {
            var body = await ReadObjectAsync(request);
            var mode = TargetState.ParseMode(Text(body, "mode"));

            if (mode is null)
            {
                return BadRequest("mode: expected normal, unavailable, controlled-slow or persistent-timeout.");
            }

            int? holdMs = null;

            if (body?["hold_ms"] is JsonNode hold)
            {
                if (hold is not JsonValue value || !value.TryGetValue<int>(out var parsed) || parsed < 0)
                {
                    return BadRequest("hold_ms: expected a whole number of milliseconds.");
                }

                holdMs = parsed;
            }

            state.SetMode(mode.Value, holdMs);
            return Results.Ok(state.Snapshot());
        });

        control.MapGet("/barrier", (TargetState state) => Results.Ok(Barrier(state.Snapshot())));

        control.MapPost("/barrier/release", (TargetState state) =>
        {
            state.ReleaseBarrier();
            return Results.Ok(Barrier(state.Snapshot()));
        });

        control.MapPost("/reset", (TargetState state) =>
        {
            state.Reset(defaultHoldMs);
            return Results.Ok(state.Snapshot());
        });
    }

    static async Task<IResult> OrdersAsync(HttpContext context, TargetState state, string? date)
    {
        if (date is not null && !DatePattern().IsMatch(date))
        {
            return Results.Text("date: expected format: YYYY-MM-DD.\n", "text/plain", statusCode: StatusCodes.Status400BadRequest);
        }

        var (mode, barrier, holdMs) = state.Arrive();
        var aborted = context.RequestAborted;

        switch (mode)
        {
            case Mode.Unavailable:
                return Results.Text(
                    "<!DOCTYPE html>\n<html lang=\"en\"><head><title>Service Unavailable</title></head><body><h1>Service Unavailable</h1></body></html>\n",
                    "text/html; charset=utf-8",
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            case Mode.ControlledSlow:
                await state.WaitAsync(barrier, aborted);
                break;

            case Mode.PersistentTimeout:
                await Task.Delay(holdMs, aborted);
                break;
        }

        return Results.Text(OrdersPage.Render(state.CurrentLayout(), date), "text/html; charset=utf-8");
    }

    static object Barrier(TargetSnapshot snapshot) => new { snapshot.ReceivedFirst, snapshot.Waiting };

    static IResult BadRequest(string message) => Results.BadRequest(new { Message = message });

    static async Task<JsonObject?> ReadObjectAsync(HttpRequest request)
    {
        try
        {
            return await JsonNode.ParseAsync(request.Body) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static string? Text(JsonObject? body, string name) =>
        body?[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex DatePattern();
}
