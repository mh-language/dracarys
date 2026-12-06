using System.Text.Json;
using Dracarys.Api.Configuration;
using Dracarys.Api.Requests;

namespace Dracarys.Api.Tests;

/// <summary>
/// F02-T11 (F02-E04): the section "API" of <c>src/agents/VARIABLES.md</c> documents the variables
/// that <see cref="ApiConfiguration"/> declares, like the F01-CA09 comparison does for the agents.
/// </summary>
public sealed class VariablesDocumentationTests
{
    static string Text() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contracts", "VARIABLES.md"));

    // The table rows ("| `NAME` | ...") of the "## <title>" section, up to the next level-2 section.
    static List<(string Name, bool Required, string Default)> Rows(string title)
    {
        var parts = Text().Split($"\n## {title}\n");
        Assert.True(parts.Length == 2, $"section missing or repeated in VARIABLES.md: {title}");

        return parts[1].Split("\n## ")[0].Split('\n')
            .Where(line => line.StartsWith("| `", StringComparison.Ordinal))
            .Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray())
            .Select(cells => (cells[1].Replace("`", ""), cells[2] == "yes", cells[5] == "—" ? "" : cells[5].Replace("`", "")))
            .ToList();
    }

    [Fact]
    public void The_api_section_documents_the_declaration_in_order()
    {
        Assert.Equal(
            ApiConfiguration.Declaration.Select(variable => (variable.Name, variable.Required, variable.Default)),
            Rows("API"));
    }

    [Fact]
    public void The_api_section_stays_out_of_the_section_compared_with_no_declaration()
    {
        // F01-CA09 reads everything after "Outside the validate.mh declarations" as that section.
        var text = Text();

        Assert.True(text.IndexOf("\n## API\n", StringComparison.Ordinal) < text.IndexOf("\n## Outside the `validate.mh` declarations\n", StringComparison.Ordinal));
    }
}

/// <summary>F02-T05: the canonicalization of RFC 8785 behind the content hash.</summary>
public sealed class JsonCanonicalizerTests
{
    static string Canonical(string json)
    {
        using var document = JsonDocument.Parse(json);

        return JsonCanonicalizer.Canonicalize(document.RootElement);
    }

    [Fact]
    public void The_example_of_rfc_8785_is_canonicalized()
    {
        const string input = """
            {
              "numbers": [333333333.33333329, 1E30, 4.50, 2e-3, 0.000000000000000000000000001],
              "string": "\u20ac$\u000F\u000aA'\u0042\u0022\u005c\\\"\/",
              "literals": [null, true, false]
            }
            """;

        Assert.Equal(
            """{"literals":[null,true,false],"numbers":[333333333.3333333,1e+30,4.5,0.002,1e-27],"string":"€$\u000f\nA'B\"\\\\\"/"}""",
            Canonical(input));
    }

    [Theory]
    [InlineData(0.0, "0")]
    [InlineData(1.0, "1")]
    [InlineData(-1.5, "-1.5")]
    [InlineData(100.0, "100")]
    [InlineData(123.45, "123.45")]
    [InlineData(1e20, "100000000000000000000")]
    [InlineData(1e21, "1e+21")]
    [InlineData(1e23, "1e+23")]
    [InlineData(0.000001, "0.000001")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(9.999999999999997e-7, "9.999999999999997e-7")]
    [InlineData(9007199254740992.0, "9007199254740992")]
    [InlineData(5e-324, "5e-324")]
    [InlineData(1.7976931348623157e308, "1.7976931348623157e+308")]
    public void Numbers_are_written_as_ecmascript_does(double number, string expected)
    {
        Assert.Equal(expected, JsonCanonicalizer.FormatNumber(number));
    }

    [Fact]
    public void Negative_zero_is_written_as_zero()
    {
        Assert.Equal("0", JsonCanonicalizer.FormatNumber(-0.0));
        Assert.Equal("[0,0]", Canonical("[-0, -0.0e5]"));
    }

    [Fact]
    public void Property_order_spacing_and_escapes_do_not_change_the_hash()
    {
        using var first = JsonDocument.Parse("""{"b":[1,{"y":2,"x":"é"}],"a":true}""");
        using var second = JsonDocument.Parse("""  { "a" : true , "b" : [ 1.0 , { "x" : "\u00e9" , "y" : 2e0 } ] }  """);

        Assert.Equal(JsonCanonicalizer.Hash(first.RootElement), JsonCanonicalizer.Hash(second.RootElement));
        Assert.Matches("^[0-9a-f]{64}$", JsonCanonicalizer.Hash(first.RootElement));
    }

    [Fact]
    public void Properties_are_sorted_by_utf16_code_units()
    {
        Assert.Equal("""{"A":1,"a":2,"é":3,"😀":4}""", Canonical("""{"😀":4,"é":3,"a":2,"A":1}"""));
    }
}
