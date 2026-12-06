using System.Net;
using System.Text.RegularExpressions;

/// <summary>An HTML table: its id attribute, its header cells and its data rows.</summary>
internal sealed record HtmlTable(string? Id, IReadOnlyList<string> Header, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>
/// A minimal reader of the tables of an HTML page, without third-party packages. It handles the
/// pages of the target application: tables that are not nested, cells with text.
/// </summary>
internal static partial class HtmlTables
{
    internal static IReadOnlyList<HtmlTable> Parse(string html)
    {
        var tables = new List<HtmlTable>();

        foreach (Match table in TablePattern().Matches(html))
        {
            var id = IdPattern().Match(table.Groups["attributes"].Value);
            var header = new List<string>();
            var rows = new List<IReadOnlyList<string>>();

            foreach (Match row in RowPattern().Matches(table.Groups["body"].Value))
            {
                var cells = CellPattern().Matches(row.Groups["body"].Value);

                if (cells.Count == 0)
                {
                    continue;
                }

                if (header.Count == 0 && cells.All(cell => cell.Groups["tag"].Value.Equals("th", StringComparison.OrdinalIgnoreCase)))
                {
                    header.AddRange(cells.Select(cell => Text(cell.Groups["body"].Value)));
                }
                else
                {
                    rows.Add(cells.Select(cell => Text(cell.Groups["body"].Value)).ToList());
                }
            }

            tables.Add(new HtmlTable(id.Success ? WebUtility.HtmlDecode(id.Groups["value"].Value) : null, header, rows));
        }

        return tables;
    }

    static string Text(string html) => WebUtility.HtmlDecode(TagPattern().Replace(html, string.Empty)).Trim();

    [GeneratedRegex(@"<table\b(?<attributes>[^>]*)>(?<body>.*?)</table\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TablePattern();

    [GeneratedRegex(@"(?:^|\s)id\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s""'>]+))", RegexOptions.IgnoreCase)]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"<tr\b[^>]*>(?<body>.*?)</tr\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex RowPattern();

    [GeneratedRegex(@"<(?<tag>t[hd])\b[^>]*>(?<body>.*?)</\k<tag>\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex CellPattern();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex TagPattern();
}
