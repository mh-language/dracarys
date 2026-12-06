using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>
/// A failure the automation reports in the result file, with its exit code
/// (AUTOMATION-CONTRACT.md, "Failure codes and exit codes").
/// </summary>
internal sealed class AutomationFailure(string code, int exitCode, string summary, string message)
    : Exception(message)
{
    internal string Code { get; } = code;

    internal int ExitCode { get; } = exitCode;

    internal string Summary { get; } = summary;

    internal static AutomationFailure InvalidParameters(string message) =>
        new("INVALID_PARAMETERS", 1, "The parameters are invalid.", message);

    internal static AutomationFailure InvalidConfiguration(string message) =>
        new("INVALID_CONFIGURATION", 1, "The configuration is invalid.", message);
}

/// <summary>What a successful run reports: the summary and the structured data.</summary>
internal sealed record AutomationOutcome(string Summary, JsonObject Data);

/// <summary>
/// The Dracarys side of the automation: arguments, parameters file, result file and exit code.
/// </summary>
internal static class Contract
{
    const string ParametersOption = "--dracarys-parameters";
    const string ResultOption = "--dracarys-result";

    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    internal static async Task<int> RunAsync(string[] args, Func<JsonObject, Task<AutomationOutcome>> work)
    {
        string? parametersPath = null;
        string? resultPath = null;
        string? usageProblem = null;

        for (var i = 0; i < args.Length; i++)
        {
            var name = args[i];

            if ((name == ParametersOption || name == ResultOption) && i + 1 < args.Length)
            {
                if (name == ParametersOption)
                {
                    parametersPath = args[++i];
                }
                else
                {
                    resultPath = args[++i];
                }
            }
            else
            {
                usageProblem ??= name is ParametersOption or ResultOption
                    ? $"{name}: missing value."
                    : $"unknown argument: {name}.";
            }
        }

        if (string.IsNullOrEmpty(resultPath))
        {
            await Console.Error.WriteLineAsync(
                $"usage: {ParametersOption} <file.json> {ResultOption} <file.json> ({usageProblem ?? $"{ResultOption}: missing."})");
            return 1;
        }

        JsonObject result;
        int exitCode;

        try
        {
            if (usageProblem is not null)
            {
                throw AutomationFailure.InvalidParameters(usageProblem);
            }

            var outcome = await work(ReadParameters(parametersPath));
            result = new JsonObject { ["summary"] = outcome.Summary, ["data"] = outcome.Data };
            exitCode = 0;
            Console.WriteLine(outcome.Summary);
        }
        catch (AutomationFailure failure)
        {
            result = Failure(failure.Summary, failure.Code, failure.Message);
            exitCode = failure.ExitCode;
            await Console.Error.WriteLineAsync($"{failure.Code}: {failure.Message}");
        }
        catch (Exception error)
        {
            var message = $"{error.GetType().Name}: {error.Message}";
            result = Failure("The automation failed unexpectedly.", "UNEXPECTED_ERROR", message);
            exitCode = 1;
            await Console.Error.WriteLineAsync($"UNEXPECTED_ERROR: {message}");
        }

        try
        {
            await File.WriteAllTextAsync(resultPath, result.ToJsonString(Indented) + "\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync($"{ResultOption}: cannot write the result file: {error.Message}");
            return 1;
        }

        return exitCode;
    }

    static JsonObject ReadParameters(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw AutomationFailure.InvalidParameters($"{ParametersOption}: missing.");
        }

        string text;

        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw AutomationFailure.InvalidParameters($"{ParametersOption}: cannot read the file: {error.Message}");
        }

        try
        {
            return JsonNode.Parse(text) as JsonObject
                ?? throw AutomationFailure.InvalidParameters("the parameters file is not a JSON object.");
        }
        catch (JsonException)
        {
            throw AutomationFailure.InvalidParameters("the parameters file is not valid JSON.");
        }
    }

    static JsonObject Failure(string summary, string code, string message) => new()
    {
        ["summary"] = summary,
        ["failure"] = new JsonObject { ["code"] = code, ["message"] = message },
    };
}
