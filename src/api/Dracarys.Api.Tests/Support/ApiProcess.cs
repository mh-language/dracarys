using System.Diagnostics;

namespace Dracarys.Api.Tests.Support;

/// <summary>
/// The API as a real process (<c>dotnet Dracarys.Api.dll</c>), with a controlled environment:
/// the startup path that <c>WebApplicationFactory</c> does not cover.
/// </summary>
public static class ApiProcess
{
    /// <summary>The API built next to the tests, with its runtimeconfig.</summary>
    public static string Assembly
    {
        get
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Dracarys.Api.dll");

            Assert.True(File.Exists(Path.ChangeExtension(path, ".runtimeconfig.json")), "Dracarys.Api.runtimeconfig.json missing next to the tests");

            return path;
        }
    }

    /// <summary>
    /// A start info with the environment of the test process, without any DRACARYS_ or ASPNETCORE_
    /// variable, plus <paramref name="variables"/>.
    /// </summary>
    public static ProcessStartInfo StartInfo(IReadOnlyDictionary<string, string> variables, string workingDirectory)
    {
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        };
        info.ArgumentList.Add(Assembly);

        foreach (var name in info.Environment.Keys.ToList())
        {
            if (name.StartsWith("DRACARYS_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase))
            {
                info.Environment.Remove(name);
            }
        }

        foreach (var (name, value) in variables)
        {
            info.Environment[name] = value;
        }

        return info;
    }

    /// <summary>Runs the API until it exits, within the timeout.</summary>
    public static async Task<(int ExitCode, string Output, string Error)> RunToExit(IReadOnlyDictionary<string, string> variables, string workingDirectory)
    {
        using var process = Process.Start(StartInfo(variables, workingDirectory))!;
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));

        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, await output, await error);
    }
}
