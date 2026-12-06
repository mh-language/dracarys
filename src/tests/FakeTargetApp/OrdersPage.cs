using System.Net;
using System.Text;

namespace Dracarys.Fakes.TargetApp;

/// <summary>An order of the fixture data set.</summary>
public sealed record Order(string OrderId, string Date, long AmountCents);

/// <summary>
/// The data set and the HTML page of the orders table (doc/fixtures-de-teste.md, "Automação de
/// referência"). The two layouts differ only in the id of the table.
/// </summary>
public static class OrdersPage
{
    /// <summary>The fixture data, in the order of the fixture (not sorted by order_id).</summary>
    public static IReadOnlyList<Order> Orders { get; } =
    [
        new("P-1002", "2026-12-03", 7500),
        new("P-1003", "2026-12-02", 4000),
        new("P-1001", "2026-12-03", 12500),
    ];

    /// <summary>The id of the table in each layout: orders (original) or orders-v2 (changed).</summary>
    public static string TableId(Layout layout) => layout == Layout.Changed ? "orders-v2" : "orders";

    /// <summary>The page with the orders of <paramref name="date"/>, or all orders without a date.</summary>
    public static string Render(Layout layout, string? date)
    {
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n<title>Orders</title>\n</head>\n<body>\n");
        html.Append("<h1>Orders</h1>\n");
        html.Append($"<table id=\"{TableId(layout)}\">\n");
        html.Append("<thead>\n<tr><th>order_id</th><th>date</th><th>amount_cents</th></tr>\n</thead>\n<tbody>\n");

        foreach (var order in Orders.Where(order => date is null || order.Date == date))
        {
            html.Append($"<tr><td>{WebUtility.HtmlEncode(order.OrderId)}</td><td>{order.Date}</td><td>{order.AmountCents}</td></tr>\n");
        }

        html.Append("</tbody>\n</table>\n</body>\n</html>\n");
        return html.ToString();
    }
}
