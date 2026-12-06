using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Dracarys.Api.Requests;

/// <summary>
/// Reading of the request: the JSON body (400 when malformed), the <c>Idempotency-Key</c> header
/// and the schema rules of <c>doc/openapi.yaml</c> (422 when broken). Each rule adds a sentence
/// to <c>problems</c>, which goes into the <c>detail</c> of the Problem.
/// </summary>
internal static class RequestRules
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";
    public const int IdempotencyKeyMaxLength = 128;

    static readonly JsonDocumentOptions BodyOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 64,
        // A repeated property would make the content ambiguous for the hash.
        AllowDuplicateProperties = false,
    };

    static readonly JsonWriterOptions StoredJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The empty object, the default of <c>parameters</c>.</summary>
    public static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();

    /// <summary>The parsed body, or null when it is not a single valid JSON value.</summary>
    public static async Task<JsonDocument?> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await JsonDocument.ParseAsync(request.Body, BodyOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The idempotency key, or null when the header was not sent.</summary>
    public static string? IdempotencyKey(HttpRequest request, List<string> problems)
    {
        var values = request.Headers[IdempotencyKeyHeader];

        if (values.Count == 0)
        {
            return null;
        }

        if (values.Count > 1)
        {
            problems.Add($"{IdempotencyKeyHeader} must be sent once.");
            return null;
        }

        var key = values[0] ?? "";

        if (key.Length is < 1 or > IdempotencyKeyMaxLength)
        {
            problems.Add($"{IdempotencyKeyHeader} must have 1 to {IdempotencyKeyMaxLength} characters.");
            return null;
        }

        return key;
    }

    /// <summary>The body is an object without properties outside <paramref name="allowed"/>.</summary>
    public static bool IsObject(JsonElement body, IReadOnlyCollection<string> allowed, List<string> problems)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            problems.Add("The body must be a JSON object.");
            return false;
        }

        foreach (var property in body.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
            {
                problems.Add($"Unexpected property: {Shorten(property.Name)}.");
            }
        }

        return true;
    }

    /// <summary>A required string with at least one character.</summary>
    public static string? RequiredText(JsonElement body, string name, List<string> problems)
    {
        if (!body.TryGetProperty(name, out var value))
        {
            problems.Add($"{name} is required.");
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            problems.Add($"{name} must be a string.");
            return null;
        }

        var text = value.GetString()!;

        if (text.Length == 0)
        {
            problems.Add($"{name} must not be empty.");
            return null;
        }

        return text;
    }

    /// <summary>A required integer of at least <paramref name="minimum"/> (JSON Schema integer: 42.0 is one).</summary>
    public static long? RequiredInteger(JsonElement body, string name, long minimum, List<string> problems)
    {
        if (!body.TryGetProperty(name, out var value))
        {
            problems.Add($"{name} is required.");
            return null;
        }

        long? number = null;

        if (value.ValueKind == JsonValueKind.Number)
        {
            if (value.TryGetInt64(out var integer))
            {
                number = integer;
            }
            else if (value.TryGetDecimal(out var exact) && exact == decimal.Truncate(exact) && exact >= long.MinValue && exact <= long.MaxValue)
            {
                number = (long)exact;
            }
        }

        if (number is null)
        {
            problems.Add($"{name} must be an integer.");
            return null;
        }

        if (number < minimum)
        {
            problems.Add($"{name} must be greater than or equal to {minimum}.");
            return null;
        }

        return number;
    }

    /// <summary>An optional object; <see cref="EmptyObject"/> when missing.</summary>
    public static JsonElement OptionalObject(JsonElement body, string name, List<string> problems)
    {
        if (!body.TryGetProperty(name, out var value))
        {
            return EmptyObject;
        }

        if (value.ValueKind != JsonValueKind.Object)
        {
            problems.Add($"{name} must be a JSON object.");
            return EmptyObject;
        }

        return value;
    }

    /// <summary>Compact JSON text for a column of type JSON; the numbers keep their text.</summary>
    public static string StoredText(JsonElement value)
    {
        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(stream, StoredJson))
        {
            value.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    // The property name comes from the client; the detail keeps it short.
    static string Shorten(string name) => name.Length <= 64 ? name : name[..64] + "…";
}
