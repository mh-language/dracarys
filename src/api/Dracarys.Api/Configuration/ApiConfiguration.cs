using System.Text.RegularExpressions;

namespace Dracarys.Api.Configuration;

/// <summary>How the value of a variable is validated.</summary>
public enum VariableFormat
{
    /// <summary>Starts with <c>/</c> or with a drive letter followed by <c>\</c> or <c>/</c>.</summary>
    AbsolutePath,

    /// <summary><c>&lt;n&gt;ms</c>, <c>&lt;n&gt;s</c>, <c>&lt;n&gt;m</c> or <c>&lt;n&gt;h</c>, with n an integer greater than zero.</summary>
    Duration,

    /// <summary>One or more <c>http://</c> or <c>https://</c> URLs separated by <c>;</c>.</summary>
    ListenUrls,
}

/// <summary>An environment variable that the API reads at startup. An empty default means no default.</summary>
public sealed record ApiVariable(string Name, bool Required, string Default, VariableFormat Format);

/// <summary>
/// The API configuration (F02-T02), documented in <c>src/agents/VARIABLES.md</c>, section "API".
/// The rule is the agents' one (<c>common/config.mh</c>): an empty value, or one with only spaces,
/// counts as missing; the spaces at the ends are ignored; the message cites each variable with a
/// problem and never its value.
/// </summary>
public static partial class ApiConfiguration
{
    public const string DatabaseVariable = "DRACARYS_API_DB";
    public const string DataDirectoryVariable = "DRACARYS_DATA_DIR";
    public const string IdempotencyRetentionVariable = "DRACARYS_API_IDEMPOTENCY_RETENTION";
    public const string UrlsVariable = "ASPNETCORE_URLS";

    /// <summary>The variables, in the order of the documentation.</summary>
    public static IReadOnlyList<ApiVariable> Declaration { get; } =
    [
        new(DatabaseVariable, Required: true, Default: "", VariableFormat.AbsolutePath),
        new(DataDirectoryVariable, Required: true, Default: "", VariableFormat.AbsolutePath),
        new(IdempotencyRetentionVariable, Required: false, Default: "24h", VariableFormat.Duration),
        new(UrlsVariable, Required: true, Default: "", VariableFormat.ListenUrls),
    ];

    /// <summary>"NAME: problem" for each variable with a problem, in declaration order.</summary>
    public static IReadOnlyList<string> Problems(Func<string, string?> read)
    {
        var problems = new List<string>();

        foreach (var variable in Declaration)
        {
            var problem = Problem(variable, read(variable.Name));

            if (problem is not null)
            {
                problems.Add($"{variable.Name}: {problem}");
            }
        }

        return problems;
    }

    /// <summary>The single startup message, in the format of the agents' message.</summary>
    public static string StartupMessage(IReadOnlyList<string> problems) =>
        "invalid configuration at startup: " + string.Join("; ", problems);

    /// <summary>The validated settings. Throws, without citing values, when a variable has a problem.</summary>
    public static ApiSettings Load(Func<string, string?> read)
    {
        var problems = Problems(read);

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(StartupMessage(problems));
        }

        return new ApiSettings(
            DatabasePath: Value(DatabaseVariable, read),
            DataDirectory: Value(DataDirectoryVariable, read),
            IdempotencyRetention: ParseDuration(Value(IdempotencyRetentionVariable, read)));
    }

    /// <summary>
    /// The span of a valid duration. A span beyond <see cref="TimeSpan.MaxValue"/> saturates: the
    /// key expiry is clamped to the last representable date anyway.
    /// </summary>
    public static TimeSpan ParseDuration(string text)
    {
        var match = DurationPattern().Match(text.Trim());

        if (!match.Success)
        {
            throw new FormatException("expected format: " + Expected(VariableFormat.Duration));
        }

        var amount = long.Parse(match.Groups["amount"].Value, System.Globalization.CultureInfo.InvariantCulture);
        var unitTicks = match.Groups["unit"].Value switch
        {
            "ms" => TimeSpan.TicksPerMillisecond,
            "s" => TimeSpan.TicksPerSecond,
            "m" => TimeSpan.TicksPerMinute,
            _ => TimeSpan.TicksPerHour,
        };

        return amount > TimeSpan.MaxValue.Ticks / unitTicks ? TimeSpan.MaxValue : TimeSpan.FromTicks(amount * unitTicks);
    }

    static string? Problem(ApiVariable variable, string? raw)
    {
        var value = raw?.Trim() ?? "";

        if (value.Length == 0)
        {
            if (variable.Required)
            {
                return "missing";
            }

            value = variable.Default;
        }

        return IsValid(variable.Format, value) ? null : "expected format: " + Expected(variable.Format);
    }

    static string Value(string name, Func<string, string?> read)
    {
        var value = read(name)?.Trim() ?? "";

        return value.Length > 0 ? value : Declaration.Single(variable => variable.Name == name).Default;
    }

    static bool IsValid(VariableFormat format, string value) => format switch
    {
        VariableFormat.AbsolutePath => AbsolutePathPattern().IsMatch(value),
        VariableFormat.Duration => DurationPattern().IsMatch(value),
        VariableFormat.ListenUrls => value.Split(';').All(url => ListenUrlPattern().IsMatch(url.Trim())),
        _ => false,
    };

    static string Expected(VariableFormat format) => format switch
    {
        VariableFormat.AbsolutePath => @"absolute path (for example, /var/lib/dracarys or C:\Dracarys)",
        VariableFormat.Duration => "<n>ms, <n>s, <n>m or <n>h, with n an integer greater than zero (for example, 30s)",
        _ => "one or more http:// or https:// URLs separated by ; (for example, http://+:8080)",
    };

    // The same expressions as common/variables.mh (absolute_path) and common/config.mh (is_valid_duration).
    [GeneratedRegex(@"\A(/|[A-Za-z]:[\\/]).*\z", RegexOptions.Singleline)]
    private static partial Regex AbsolutePathPattern();

    [GeneratedRegex(@"\A(?<amount>[1-9][0-9]{0,8})(?<unit>ms|s|m|h)\z")]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"\Ahttps?://[^\s/?#]+([/?#]\S*)?\z")]
    private static partial Regex ListenUrlPattern();
}

/// <summary>The validated configuration of the API.</summary>
/// <param name="DatabasePath">Absolute path of Drogon's SQLite (<c>DRACARYS_API_DB</c>).</param>
/// <param name="DataDirectory">Instance data directory (<c>DRACARYS_DATA_DIR</c>), with <c>candidates/&lt;id&gt;.tar</c>.</param>
/// <param name="IdempotencyRetention">Retention window of the idempotency keys.</param>
public sealed record ApiSettings(string DatabasePath, string DataDirectory, TimeSpan IdempotencyRetention);
