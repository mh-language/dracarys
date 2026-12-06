using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

/// <summary>
/// The extraction: reference_date, the page of the target application, the table chosen by
/// <see cref="Selectors.IsOrdersGrid"/>, the orders of that date sorted by order_id and their sum.
/// </summary>
internal static partial class Orders
{
    const string UrlVariable = "DRACARYS_TARGET_URL";
    const string TimeoutVariable = "DRACARYS_TARGET_TIMEOUT_SECONDS";
    const int DefaultTimeoutSeconds = 100;

    internal static async Task<AutomationOutcome> ExtractAsync(JsonObject parameters)
    {
        var referenceDate = ReferenceDate(parameters);
        var target = TargetUrl();
        var timeoutSeconds = TimeoutSeconds();

        var html = await FetchAsync(new Uri($"{target.TrimEnd('/')}/orders?date={referenceDate}"), timeoutSeconds);
        var table = HtmlTables.Parse(html).FirstOrDefault(candidate => candidate.Id is not null && Selectors.IsOrdersGrid(candidate.Id))
            ?? throw new AutomationFailure(
                "ELEMENT_NOT_FOUND",
                2,
                "The orders table was not found.",
                "The orders selector does not exist in the current layout.");

        var orderId = Column(table, "order_id");
        var date = Column(table, "date");
        var amount = Column(table, "amount_cents");

        var orders = new List<(string Id, long AmountCents)>();

        foreach (var row in table.Rows)
        {
            if (row.Count != table.Header.Count)
            {
                throw new InvalidDataException($"a row of the orders table has {row.Count} cells instead of {table.Header.Count}.");
            }

            if (row[date] != referenceDate)
            {
                continue;
            }

            if (!long.TryParse(row[amount], NumberStyles.None, CultureInfo.InvariantCulture, out var amountCents))
            {
                throw new InvalidDataException($"order {row[orderId]}: amount_cents is not a whole number.");
            }

            orders.Add((row[orderId], amountCents));
        }

        orders.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var data = new JsonObject
        {
            ["order_ids"] = new JsonArray(orders.Select(order => JsonValue.Create(order.Id)).ToArray<JsonNode?>()),
            ["total_orders"] = orders.Count,
            ["total_amount_cents"] = orders.Sum(order => order.AmountCents),
        };

        var noun = orders.Count == 1 ? "order" : "orders";
        return new AutomationOutcome($"Extracted {orders.Count} {noun} for {referenceDate}.", data);
    }

    static string ReferenceDate(JsonObject parameters)
    {
        var value = parameters["reference_date"] is JsonValue node && node.TryGetValue<string>(out var text) ? text : null;

        if (value is null || !DatePattern().IsMatch(value)
            || !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            throw AutomationFailure.InvalidParameters(
                value is null ? "reference_date: missing." : "reference_date: expected format: YYYY-MM-DD.");
        }

        return value;
    }

    static string TargetUrl()
    {
        var value = Environment.GetEnvironmentVariable(UrlVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw AutomationFailure.InvalidConfiguration($"{UrlVariable}: missing.");
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw AutomationFailure.InvalidConfiguration($"{UrlVariable}: expected format: absolute http or https URL.");
        }

        return value;
    }

    static int TimeoutSeconds()
    {
        var value = Environment.GetEnvironmentVariable(TimeoutVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultTimeoutSeconds;
        }

        if (!PositiveIntegerPattern().IsMatch(value))
        {
            throw AutomationFailure.InvalidConfiguration($"{TimeoutVariable}: expected format: positive integer (seconds).");
        }

        return int.Parse(value, CultureInfo.InvariantCulture);
    }

    static async Task<string> FetchAsync(Uri url, int timeoutSeconds)
    {
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            using var response = await client.GetAsync(url, deadline.Token);

            if (!response.IsSuccessStatusCode)
            {
                throw Unavailable($"The application answered HTTP {(int)response.StatusCode}.");
            }

            return await response.Content.ReadAsStringAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            throw new AutomationFailure(
                "TARGET_TIMEOUT",
                4,
                "The application did not answer in time.",
                $"No answer from the application within {timeoutSeconds} seconds.");
        }
        catch (HttpRequestException error)
        {
            throw Unavailable($"The application could not be reached: {error.Message}");
        }
    }

    static AutomationFailure Unavailable(string message) =>
        new("APPLICATION_UNAVAILABLE", 3, "The application is unavailable.", message);

    static int Column(HtmlTable table, string name)
    {
        var index = table.Header.ToList().IndexOf(name);
        return index >= 0 ? index : throw new InvalidDataException($"the orders table has no column {name}.");
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex DatePattern();

    [GeneratedRegex(@"^[1-9]\d{0,5}$")]
    private static partial Regex PositiveIntegerPattern();
}
