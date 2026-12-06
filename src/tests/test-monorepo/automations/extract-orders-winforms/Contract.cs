using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

/// <summary>
/// A failure the automation reports in the result file, with its exit code
/// (AUTOMATION-CONTRACT.md, "Failure codes and exit codes").
/// </summary>
internal sealed class AutomationFailure : Exception
{
    internal AutomationFailure(string code, int exitCode, string summary, string message)
        : base(message)
    {
        Code = code;
        ExitCode = exitCode;
        Summary = summary;
    }

    internal string Code { get; }

    internal int ExitCode { get; }

    internal string Summary { get; }

    internal static AutomationFailure InvalidParameters(string message) =>
        new AutomationFailure("INVALID_PARAMETERS", 1, "The parameters are invalid.", message);
}

/// <summary>What a successful run reports: the summary and the structured data.</summary>
internal sealed class AutomationOutcome
{
    internal AutomationOutcome(string summary, IDictionary<string, object> data)
    {
        Summary = summary;
        Data = data;
    }

    internal string Summary { get; }

    internal IDictionary<string, object> Data { get; }
}

/// <summary>
/// The Dracarys side of the automation: arguments, parameters file, result file and exit code.
/// </summary>
internal static class Contract
{
    const string ParametersOption = "--dracarys-parameters";
    const string ResultOption = "--dracarys-result";

    internal static int Run(string[] args, Func<IDictionary<string, object>, AutomationOutcome> work)
    {
        string parametersPath = null;
        string resultPath = null;
        string usageProblem = null;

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
            else if (usageProblem == null)
            {
                usageProblem = name == ParametersOption || name == ResultOption
                    ? name + ": missing value."
                    : "unknown argument: " + name + ".";
            }
        }

        if (string.IsNullOrEmpty(resultPath))
        {
            Console.Error.WriteLine(
                "usage: " + ParametersOption + " <file.json> " + ResultOption + " <file.json> ("
                + (usageProblem ?? ResultOption + ": missing.") + ")");
            return 1;
        }

        var serializer = new JavaScriptSerializer();
        var result = new Dictionary<string, object>();
        int exitCode;

        try
        {
            if (usageProblem != null)
            {
                throw AutomationFailure.InvalidParameters(usageProblem);
            }

            var outcome = work(ReadParameters(serializer, parametersPath));
            result["summary"] = outcome.Summary;
            result["data"] = outcome.Data;
            exitCode = 0;
            Console.WriteLine(outcome.Summary);
        }
        catch (AutomationFailure failure)
        {
            result = Failure(failure.Summary, failure.Code, failure.Message);
            exitCode = failure.ExitCode;
            Console.Error.WriteLine(failure.Code + ": " + failure.Message);
        }
        catch (Exception error)
        {
            var message = error.GetType().Name + ": " + error.Message;
            result = Failure("The automation failed unexpectedly.", "UNEXPECTED_ERROR", message);
            exitCode = 1;
            Console.Error.WriteLine("UNEXPECTED_ERROR: " + message);
        }

        try
        {
            File.WriteAllText(resultPath, serializer.Serialize(result) + "\n", new UTF8Encoding(false));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ResultOption + ": cannot write the result file: " + error.Message);
            return 1;
        }

        return exitCode;
    }

    static IDictionary<string, object> ReadParameters(JavaScriptSerializer serializer, string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw AutomationFailure.InvalidParameters(ParametersOption + ": missing.");
        }

        string text;

        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            throw AutomationFailure.InvalidParameters(ParametersOption + ": cannot read the file: " + error.Message);
        }

        object parameters;

        try
        {
            parameters = serializer.DeserializeObject(text);
        }
        catch (ArgumentException)
        {
            throw AutomationFailure.InvalidParameters("the parameters file is not valid JSON.");
        }

        var dictionary = parameters as IDictionary<string, object>;

        if (dictionary == null)
        {
            throw AutomationFailure.InvalidParameters("the parameters file is not a JSON object.");
        }

        return dictionary;
    }

    static Dictionary<string, object> Failure(string summary, string code, string message) =>
        new Dictionary<string, object>
        {
            ["summary"] = summary,
            ["failure"] = new Dictionary<string, object> { ["code"] = code, ["message"] = message },
        };
}
