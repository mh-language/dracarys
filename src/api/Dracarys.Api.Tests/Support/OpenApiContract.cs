using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Json.Schema;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Dracarys.Api.Tests.Support;

/// <summary>
/// The schemas of <c>doc/openapi.yaml</c> (copied as content of this project) as JSON Schema
/// 2020-12, the dialect of OpenAPI 3.1, checked by JsonSchema.Net with format validation on
/// (<c>uuid</c>, <c>date-time</c>, <c>uri</c>, <c>uri-reference</c>) (F02-T09).
/// </summary>
public static partial class OpenApiContract
{
    static readonly Lazy<JsonObject> Document = new(Load);
    // Lazy: JsonSchema.FromText registers the schema globally by its base URI, and a second
    // build of the same name throws "Overwriting registered schemas is not permitted".
    // GetOrAdd may run its factory twice under contention; only the stored Lazy is built.
    static readonly ConcurrentDictionary<string, Lazy<JsonSchema>> Schemas = new();
    static readonly Lock Gate = new();

    static readonly EvaluationOptions Options = new()
    {
        OutputFormat = OutputFormat.List,
        RequireFormatValidation = true,
    };

    /// <summary>The whole OpenAPI document as JSON.</summary>
    public static JsonObject Root => Document.Value;

    /// <summary>A node of the document by its path, such as <c>components/schemas/Execution</c>.</summary>
    public static JsonNode Node(params string[] path)
    {
        JsonNode node = Root;

        foreach (var segment in path)
        {
            node = node[segment] ?? throw new InvalidOperationException("missing in openapi.yaml: " + string.Join("/", path));
        }

        return node;
    }

    /// <summary>The validation errors of the instance against <c>components/schemas/&lt;name&gt;</c>.</summary>
    public static IReadOnlyList<string> Errors(string schemaName, JsonElement instance)
    {
        var schema = Schemas.GetOrAdd(schemaName, name => new Lazy<JsonSchema>(() => Build(name))).Value;

        EvaluationResults results;

        lock (Gate)
        {
            results = schema.Evaluate(instance, Options);
        }

        if (results.IsValid)
        {
            return [];
        }

        var errors = (results.Details ?? [])
            .Where(detail => detail.Errors is { Count: > 0 })
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation} {error.Key}: {error.Value}"))
            .ToList();

        return errors.Count > 0 ? errors : ["invalid"];
    }

    public static IReadOnlyList<string> Errors(string schemaName, JsonNode instance)
    {
        using var document = JsonDocument.Parse(instance.ToJsonString());

        return Errors(schemaName, document.RootElement);
    }

    public static void AssertValid(string schemaName, JsonElement instance)
    {
        var errors = Errors(schemaName, instance);
        Assert.True(errors.Count == 0, $"{schemaName} invalid: {string.Join("; ", errors)}\n{instance.GetRawText()}");
    }

    static JsonSchema Build(string name)
    {
        // One self-contained document per schema: every component under $defs, the references
        // rewritten from #/components/schemas/X to #/$defs/X, and the root pointing to the schema.
        var definitions = Node("components", "schemas").DeepClone();
        RewriteReferences(definitions);

        var document = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["$defs"] = definitions,
            ["$ref"] = "#/$defs/" + name,
        };

        return JsonSchema.FromText(document.ToJsonString(), new BuildOptions(), new Uri($"https://dracarys.test/openapi/{name}"));
    }

    static void RewriteReferences(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject members:
                foreach (var (key, value) in members.ToList())
                {
                    if (key == "$ref" && value is JsonValue reference && reference.TryGetValue<string>(out var target))
                    {
                        members[key] = target.Replace("#/components/schemas/", "#/$defs/", StringComparison.Ordinal);
                    }
                    else
                    {
                        RewriteReferences(value);
                    }
                }

                break;

            case JsonArray items:
                foreach (var item in items)
                {
                    RewriteReferences(item);
                }

                break;
        }
    }

    static JsonObject Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Contracts", "openapi.yaml");
        var stream = new YamlStream();

        using (var reader = new StreamReader(path))
        {
            stream.Load(reader);
        }

        return (JsonObject)ToJson(stream.Documents[0].RootNode)!;
    }

    // YAML 1.2 core schema: quoted and block scalars are strings; plain ones may be null,
    // booleans, integers or floats.
    static JsonNode? ToJson(YamlNode node) => node switch
    {
        YamlMappingNode mapping => new JsonObject(mapping.Children.Select(entry =>
            KeyValuePair.Create(((YamlScalarNode)entry.Key).Value!, ToJson(entry.Value)))),
        YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(ToJson)]),
        YamlScalarNode scalar => Scalar(scalar),
        _ => throw new InvalidOperationException("unexpected YAML node: " + node.NodeType),
    };

    static JsonNode? Scalar(YamlScalarNode scalar)
    {
        var text = scalar.Value ?? "";

        if (scalar.Style is ScalarStyle.SingleQuoted or ScalarStyle.DoubleQuoted or ScalarStyle.Literal or ScalarStyle.Folded)
        {
            return JsonValue.Create(text);
        }

        if (text is "" or "~" or "null" or "Null" or "NULL")
        {
            return null;
        }

        if (text is "true" or "True" or "TRUE")
        {
            return JsonValue.Create(true);
        }

        if (text is "false" or "False" or "FALSE")
        {
            return JsonValue.Create(false);
        }

        if (IntegerPattern().IsMatch(text) && long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
        {
            return JsonValue.Create(integer);
        }

        if (FloatPattern().IsMatch(text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return JsonValue.Create(number);
        }

        return JsonValue.Create(text);
    }

    [GeneratedRegex(@"\A[-+]?[0-9]+\z")]
    private static partial Regex IntegerPattern();

    [GeneratedRegex(@"\A[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?\z")]
    private static partial Regex FloatPattern();
}

/// <summary>
/// The JSON blocks of <c>doc/fixtures-de-teste.md</c> (copied as content of this project). The
/// headings are the document's own, in Portuguese.
/// </summary>
public static class FixtureDocument
{
    public const string RequestExecution = "Solicitar execução sob demanda";
    public const string ExecutionOfIssue42 = "Consultar uma execução que gerou a issue #42";
    public const string RequestValidation = "Solicitar validação da versão candidata";

    static readonly Lazy<string[]> Lines = new(() =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Contracts", "test-fixtures.md")));

    /// <summary>The n-th <c>```json</c> block under the level-3 heading, before the next heading.</summary>
    public static string JsonBlock(string heading, int index = 0)
    {
        var lines = Lines.Value;
        var start = Array.IndexOf(lines, "### " + heading);

        if (start < 0)
        {
            throw new InvalidOperationException("heading not found in fixtures-de-teste.md: " + heading);
        }

        var found = 0;

        for (var i = start + 1; i < lines.Length && !lines[i].StartsWith("## ", StringComparison.Ordinal) && !lines[i].StartsWith("### ", StringComparison.Ordinal); i++)
        {
            if (lines[i] != "```json")
            {
                continue;
            }

            var end = Array.IndexOf(lines, "```", i + 1);
            var block = string.Join("\n", lines[(i + 1)..end]);

            if (found++ == index)
            {
                return block;
            }

            i = end;
        }

        throw new InvalidOperationException($"JSON block {index} not found under: {heading}");
    }

    public static JsonObject JsonObject(string heading, int index = 0) =>
        (JsonObject)JsonNode.Parse(JsonBlock(heading, index))!;
}
