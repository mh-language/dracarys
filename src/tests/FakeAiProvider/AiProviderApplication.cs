using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.Json;

namespace Dracarys.Fakes.AiProvider;

/// <summary>Mode of the fake provider: 200 with the patch, 401 or 503.</summary>
public enum ProviderMode
{
    ApiSuccess,
    InvalidKey,
    Unavailable,
}

/// <summary>A snapshot of the state, as GET /_control/state returns it.</summary>
public sealed record ProviderSnapshot(string Mode, ProviderCalls Calls);

/// <summary>Calls received by each endpoint, whatever their answer.</summary>
public sealed record ProviderCalls(int Messages, int Responses, int Total);

/// <summary>Mode and call counters, shared by the requests.</summary>
public sealed class ProviderState
{
    readonly Lock gate = new();
    ProviderMode mode = ProviderMode.ApiSuccess;
    int messages;
    int responses;

    public static string Name(ProviderMode value) => value switch
    {
        ProviderMode.InvalidKey => "invalid-key",
        ProviderMode.Unavailable => "unavailable",
        _ => "api-success",
    };

    public static ProviderMode? Parse(string? value) => value switch
    {
        "api-success" => ProviderMode.ApiSuccess,
        "invalid-key" => ProviderMode.InvalidKey,
        "unavailable" => ProviderMode.Unavailable,
        _ => null,
    };

    public ProviderSnapshot Snapshot()
    {
        lock (gate)
        {
            return new ProviderSnapshot(Name(mode), new ProviderCalls(messages, responses, messages + responses));
        }
    }

    public void SetMode(ProviderMode value)
    {
        lock (gate)
        {
            mode = value;
        }
    }

    public void Reset()
    {
        lock (gate)
        {
            mode = ProviderMode.ApiSuccess;
            messages = 0;
            responses = 0;
        }
    }

    /// <summary>Counts a call and returns the mode that answers it.</summary>
    public ProviderMode Count(bool isMessages)
    {
        lock (gate)
        {
            if (isMessages)
            {
                messages++;
            }
            else
            {
                responses++;
            }

            return mode;
        }
    }
}

/// <summary>
/// The fake AI provider (F03-T09):
/// <list type="bullet">
/// <item>POST /v1/messages, in the format of the Anthropic Messages API (key in x-api-key);</item>
/// <item>POST /v1/responses, in the format of the OpenAI Responses API (key in Authorization: Bearer).</item>
/// </list>
/// In api-success, a call with a key answers 200; the text of the model is the JSON object
/// {"summary": "Accept both selectors", "patch": "&lt;diff&gt;"}, the output of the Dracarys adapter
/// in the fixture. A call without a key answers 401 in every mode. invalid-key answers 401 and
/// unavailable answers 503, each in the error format of the provider. Control routes, without
/// authentication: GET /_control/state, GET and POST /_control/mode {"mode": ...} and
/// POST /_control/reset.
/// </summary>
public static class AiProviderApplication
{
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        builder.Services.Configure<JsonOptions>(options =>
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
        builder.Services.AddSingleton<ProviderState>();

        var app = builder.Build();

        app.MapPost("/v1/messages", (HttpContext context, ProviderState state) => AnswerAsync(context, state, anthropic: true));
        app.MapPost("/v1/responses", (HttpContext context, ProviderState state) => AnswerAsync(context, state, anthropic: false));

        var control = app.MapGroup("/_control");
        control.MapGet("/state", (ProviderState state) => Results.Ok(state.Snapshot()));
        control.MapGet("/mode", (ProviderState state) => Results.Ok(new { state.Snapshot().Mode }));
        control.MapPost("/mode", async (HttpRequest request, ProviderState state) =>
        {
            var mode = ProviderState.Parse(await ModeOfAsync(request));

            if (mode is null)
            {
                return Results.BadRequest(new { Message = "mode: expected api-success, invalid-key or unavailable." });
            }

            state.SetMode(mode.Value);
            return Results.Ok(new { state.Snapshot().Mode });
        });
        control.MapPost("/reset", (ProviderState state) =>
        {
            state.Reset();
            return Results.Ok(state.Snapshot());
        });

        return app;
    }

    /// <summary>The text of the model in api-success: the adapter output of the fixture.</summary>
    public static string ModelText() =>
        new JsonObject { ["summary"] = FixturePatch.Summary, ["patch"] = FixturePatch.Diff }.ToJsonString();

    static async Task<IResult> AnswerAsync(HttpContext context, ProviderState state, bool anthropic)
    {
        var mode = state.Count(anthropic);
        var requestId = Guid.NewGuid().ToString("N");
        context.Response.Headers[anthropic ? "request-id" : "x-request-id"] = $"req_{requestId}";

        if (mode == ProviderMode.Unavailable)
        {
            return Error(anthropic, StatusCodes.Status503ServiceUnavailable);
        }

        if (mode == ProviderMode.InvalidKey || !HasKey(context.Request, anthropic))
        {
            return Error(anthropic, StatusCodes.Status401Unauthorized);
        }

        JsonObject? body;

        try
        {
            body = await JsonNode.ParseAsync(context.Request.Body) as JsonObject;
        }
        catch (JsonException)
        {
            body = null;
        }

        if (body is null)
        {
            return Error(anthropic, StatusCodes.Status400BadRequest);
        }

        var model = body["model"] is JsonValue value && value.TryGetValue<string>(out var name) ? name : "fake-model";
        return Results.Json(anthropic ? Message(requestId, model) : Response(requestId, model), (JsonSerializerOptions?)null);
    }

    static bool HasKey(HttpRequest request, bool anthropic)
    {
        if (anthropic)
        {
            return !string.IsNullOrWhiteSpace(request.Headers["x-api-key"]);
        }

        var authorization = request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            && authorization["Bearer ".Length..].Trim().Length > 0;
    }

    // Anthropic Messages API: the message object.
    static JsonObject Message(string requestId, string model) => new()
    {
        ["id"] = $"msg_{requestId}",
        ["type"] = "message",
        ["role"] = "assistant",
        ["model"] = model,
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = ModelText() }),
        ["stop_reason"] = "end_turn",
        ["stop_sequence"] = null,
        ["usage"] = new JsonObject { ["input_tokens"] = 0, ["output_tokens"] = 0 },
    };

    // OpenAI Responses API: the response object.
    static JsonObject Response(string requestId, string model) => new()
    {
        ["id"] = $"resp_{requestId}",
        ["object"] = "response",
        ["created_at"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        ["status"] = "completed",
        ["model"] = model,
        ["output"] = new JsonArray(new JsonObject
        {
            ["type"] = "message",
            ["id"] = $"msg_{requestId}",
            ["status"] = "completed",
            ["role"] = "assistant",
            ["content"] = new JsonArray(new JsonObject
            {
                ["type"] = "output_text",
                ["text"] = ModelText(),
                ["annotations"] = new JsonArray(),
            }),
        }),
        ["usage"] = new JsonObject { ["input_tokens"] = 0, ["output_tokens"] = 0, ["total_tokens"] = 0 },
    };

    static IResult Error(bool anthropic, int status)
    {
        var (anthropicType, openAiType, openAiCode, message) = status switch
        {
            StatusCodes.Status401Unauthorized => ("authentication_error", "invalid_request_error", "invalid_api_key", "Invalid API key."),
            StatusCodes.Status503ServiceUnavailable => ("api_error", "server_error", null, "The service is unavailable."),
            _ => ("invalid_request_error", "invalid_request_error", null, "The request body is not a JSON object."),
        };

        JsonObject error = anthropic
            ? new JsonObject
            {
                ["type"] = "error",
                ["error"] = new JsonObject { ["type"] = anthropicType, ["message"] = message },
            }
            : new JsonObject
            {
                ["error"] = new JsonObject
                {
                    ["message"] = message,
                    ["type"] = openAiType,
                    ["param"] = null,
                    ["code"] = openAiCode,
                },
            };

        return Results.Json(error, (JsonSerializerOptions?)null, statusCode: status);
    }

    static async Task<string?> ModeOfAsync(HttpRequest request)
    {
        try
        {
            return await JsonNode.ParseAsync(request.Body) is JsonObject body
                && body["mode"] is JsonValue value
                && value.TryGetValue<string>(out var mode)
                ? mode
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
