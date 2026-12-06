using System.Text.RegularExpressions;

namespace Dracarys.Fakes.Tests.Support;

/// <summary>The paths of the repository that the tests read: the test monorepo and the fixtures.</summary>
public static class Sources
{
    /// <summary>The root of the Dracarys repository, the folder that holds src/Dracarys.slnx.</summary>
    public static string RepositoryRoot { get; } = FindRoot();

    public static string TestMonorepo { get; } = Path.Combine(RepositoryRoot, "src", "tests", "test-monorepo");

    public static string Automations { get; } = Path.Combine(TestMonorepo, "automations");

    public static string Profiles { get; } = Path.Combine(TestMonorepo, "profiles");

    public static string Tests { get; } = Path.Combine(RepositoryRoot, "src", "tests");

    static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "src", "Dracarys.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"src/Dracarys.slnx not found above {AppContext.BaseDirectory}.");
    }
}

/// <summary>
/// The parts of doc/fixtures-de-teste.md (copied to the output as Contracts/test-fixtures.md) that
/// the tests compare against: Selectors.cs of version A and the patch of version B.
/// </summary>
public static partial class FixtureDocument
{
    public static string Text { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contracts", "test-fixtures.md"));

    /// <summary>The C# block of Selectors.cs of version A, with a final newline.</summary>
    public static string SelectorsVersionA { get; } = Block("csharp", "Selectors");

    /// <summary>The diff of Selectors.cs from A to B, with a final newline.</summary>
    public static string Patch { get; } = Block("diff", "automations/extract-orders/Selectors.cs");

    static string Block(string language, string mustContain)
    {
        foreach (Match block in BlockPattern().Matches(Text.Replace("\r\n", "\n")))
        {
            if (block.Groups["language"].Value == language && block.Groups["body"].Value.Contains(mustContain, StringComparison.Ordinal))
            {
                return block.Groups["body"].Value;
            }
        }

        throw new InvalidOperationException($"no {language} block with {mustContain} in the fixtures.");
    }

    [GeneratedRegex(@"^```(?<language>[a-z]+)\n(?<body>.*?\n)```$", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex BlockPattern();
}
