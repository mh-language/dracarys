using System.Globalization;

namespace Dracarys.Fakes.GitHub;

/// <summary>
/// Configuration of the fake, read from the environment at startup:
/// <list type="bullet">
/// <item>FAKE_GITHUB_REPOS_DIR (required): root of the bare repositories, laid out as &lt;owner&gt;/&lt;repo&gt;.git;</item>
/// <item>FAKE_GITHUB_HTML_URL: base of the html_url fields, default https://github.example.test (the fixture);</item>
/// <item>FAKE_GITHUB_FIRST_PULL_NUMBER: number of the first pull request of a repository, default 100;</item>
/// <item>FAKE_GITHUB_NEXT_ISSUE_NUMBER: number of the next issue of a repository, default 42;</item>
/// <item>FAKE_GITHUB_GIT: the git executable, default git.</item>
/// </list>
/// </summary>
public sealed record GitHubOptions(string ReposDirectory, string HtmlUrl, int FirstPullNumber, int NextIssueNumber, string GitExecutable)
{
    public const string ReposVariable = "FAKE_GITHUB_REPOS_DIR";
    public const string HtmlUrlVariable = "FAKE_GITHUB_HTML_URL";
    public const string FirstPullVariable = "FAKE_GITHUB_FIRST_PULL_NUMBER";
    public const string NextIssueVariable = "FAKE_GITHUB_NEXT_ISSUE_NUMBER";
    public const string GitVariable = "FAKE_GITHUB_GIT";

    public const string DefaultHtmlUrl = "https://github.example.test";
    public const int DefaultFirstPullNumber = 100;
    public const int DefaultNextIssueNumber = 42;

    public static GitHubOptions From(IConfiguration configuration)
    {
        var repos = configuration[ReposVariable];

        if (string.IsNullOrWhiteSpace(repos) || !Path.IsPathFullyQualified(repos))
        {
            throw new InvalidOperationException($"{ReposVariable}: expected an absolute directory path.");
        }

        var html = configuration[HtmlUrlVariable];

        if (string.IsNullOrWhiteSpace(html))
        {
            html = DefaultHtmlUrl;
        }
        else if (!Uri.TryCreate(html, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException($"{HtmlUrlVariable}: expected an absolute URL.");
        }

        var git = configuration[GitVariable];

        return new GitHubOptions(
            Path.GetFullPath(repos),
            html.TrimEnd('/'),
            Number(configuration, FirstPullVariable, DefaultFirstPullNumber),
            Number(configuration, NextIssueVariable, DefaultNextIssueNumber),
            string.IsNullOrWhiteSpace(git) ? "git" : git);
    }

    static int Number(IConfiguration configuration, string name, int fallback)
    {
        var value = configuration[name];

        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : throw new InvalidOperationException($"{name}: expected a positive whole number.");
    }
}
