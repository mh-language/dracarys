using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Automation;

/// <summary>
/// The extraction through UI Automation: the top-level window titled "Orders" (the Windows
/// Forms test screen), its grid chosen by <see cref="Selectors.IsOrdersGrid"/> (the AutomationId
/// of a Windows Forms control is its Name), the orders of reference_date sorted by order_id and
/// their sum.
/// </summary>
internal static class OrdersGrid
{
    const string ScreenTitle = "Orders";

    // A DataGridView cell is named "<column header> Row <index>" and exposes its value.
    static readonly Regex CellName = new Regex(@"^(?<column>.+) Row \d+", RegexOptions.CultureInvariant);
    static readonly Regex DatePattern = new Regex(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);

    internal static AutomationOutcome Extract(IDictionary<string, object> parameters)
    {
        var referenceDate = ReferenceDate(parameters);
        var grid = FindGrid(FindScreen());
        var orders = new List<KeyValuePair<string, long>>();

        foreach (var row in Rows(grid))
        {
            var orderId = Cell(row, "order_id");

            if (Cell(row, "date") != referenceDate)
            {
                continue;
            }

            long amountCents;

            if (!long.TryParse(Cell(row, "amount_cents"), NumberStyles.None, CultureInfo.InvariantCulture, out amountCents))
            {
                throw new InvalidDataException("order " + orderId + ": amount_cents is not a whole number.");
            }

            orders.Add(new KeyValuePair<string, long>(orderId, amountCents));
        }

        orders.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));

        var data = new Dictionary<string, object>
        {
            ["order_ids"] = orders.Select(order => order.Key).ToList(),
            ["total_orders"] = orders.Count,
            ["total_amount_cents"] = orders.Sum(order => order.Value),
        };

        var noun = orders.Count == 1 ? "order" : "orders";
        return new AutomationOutcome("Extracted " + orders.Count + " " + noun + " for " + referenceDate + ".", data);
    }

    static string ReferenceDate(IDictionary<string, object> parameters)
    {
        object value;
        var text = parameters.TryGetValue("reference_date", out value) ? value as string : null;
        DateTime date;

        if (text == null || !DatePattern.IsMatch(text)
            || !DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            throw AutomationFailure.InvalidParameters(
                text == null ? "reference_date: missing." : "reference_date: expected format: YYYY-MM-DD.");
        }

        return text;
    }

    static AutomationElement FindScreen()
    {
        var condition = new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
            new PropertyCondition(AutomationElement.NameProperty, ScreenTitle));
        var screen = AutomationElement.RootElement.FindFirst(TreeScope.Children, condition);

        if (screen == null)
        {
            throw new AutomationFailure(
                "APPLICATION_UNAVAILABLE",
                3,
                "The application is unavailable.",
                "The " + ScreenTitle + " screen is not open in the desktop session.");
        }

        return screen;
    }

    static AutomationElement FindGrid(AutomationElement screen)
    {
        var grids = new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Table),
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataGrid));

        foreach (AutomationElement candidate in screen.FindAll(TreeScope.Descendants, grids))
        {
            if (Selectors.IsOrdersGrid(candidate.Current.AutomationId))
            {
                return candidate;
            }
        }

        throw new AutomationFailure(
            "ELEMENT_NOT_FOUND",
            2,
            "The orders table was not found.",
            "The orders selector does not exist in the current layout.");
    }

    // The data rows of the grid, each as column header → value. The header row has no named cells.
    static IEnumerable<Dictionary<string, string>> Rows(AutomationElement grid)
    {
        foreach (AutomationElement row in grid.FindAll(TreeScope.Children, Condition.TrueCondition))
        {
            var cells = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (AutomationElement cell in row.FindAll(TreeScope.Children, Condition.TrueCondition))
            {
                var name = CellName.Match(cell.Current.Name ?? string.Empty);
                object pattern;

                if (name.Success && cell.TryGetCurrentPattern(ValuePattern.Pattern, out pattern))
                {
                    cells[name.Groups["column"].Value] = (((ValuePattern)pattern).Current.Value ?? string.Empty).Trim();
                }
            }

            if (cells.Count > 0)
            {
                yield return cells;
            }
        }
    }

    static string Cell(Dictionary<string, string> row, string column)
    {
        string value;

        if (!row.TryGetValue(column, out value))
        {
            throw new InvalidDataException("the orders grid has no column " + column + ".");
        }

        return value;
    }
}
