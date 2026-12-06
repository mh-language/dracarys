using System.Net.Http.Headers;
using System.Net.Http.Json;
using Dracarys.Fakes.GitHub;

namespace Dracarys.Fakes.Tests.Support;

/// <summary>A FakeGitHub over its own folder of bare repositories, for one test.</summary>
public sealed class GitHubFake : IAsyncDisposable
{
    public const string Owner = "fixtures";
    public const string Repo = "automations";
    public const string RestBase = $"/repos/{Owner}/{Repo}";

    readonly TempDirectory folder;

    GitHubFake(TempDirectory folder, RunningFake fake)
    {
        this.folder = folder;
        Fake = fake;
    }

    public RunningFake Fake { get; }

    /// <summary>FAKE_GITHUB_REPOS_DIR: the repositories are &lt;owner&gt;/&lt;repo&gt;.git under it.</summary>
    public string ReposDirectory => folder.Combine("repos");

    /// <summary>A scratch folder of the test, outside the repositories.</summary>
    public string Work(string name)
    {
        var path = folder.Combine("work", name);
        Directory.CreateDirectory(path);
        return path;
    }

    public string BarePath(string owner = Owner, string repo = Repo) => Path.Combine(ReposDirectory, owner, $"{repo}.git");

    public string GitUrl(string owner = Owner, string repo = Repo) => $"{Fake.Url}/{owner}/{repo}.git";

    public static async Task<GitHubFake> StartAsync(IReadOnlyDictionary<string, string?>? settings = null)
    {
        var folder = new TempDirectory();
        var repos = folder.Combine("repos");
        Directory.CreateDirectory(repos);

        var variables = new Dictionary<string, string?> { [GitHubOptions.ReposVariable] = repos };

        foreach (var (name, value) in settings ?? new Dictionary<string, string?>())
        {
            variables[name] = value;
        }

        return new GitHubFake(folder, await RunningFake.StartAsync(GitHubApplication.Create, variables));
    }

    /// <summary>A bare repository fixtures/automations with one commit on main; returns its SHA.</summary>
    public Task<string> CreateRepositoryAsync(string owner = Owner, string repo = Repo) =>
        GitCli.CreateBareAsync(ReposDirectory, owner, repo);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        if (body is not null)
        {
            request.Content = body as HttpContent ?? JsonContent.Create(body);
        }

        return await Fake.SendAsync(request);
    }

    public Task<HttpResponseMessage> PostAsync(string path, string? token, object body) => SendAsync(HttpMethod.Post, path, token, body);

    public Task<HttpResponseMessage> GetAsync(string path, string? token) => SendAsync(HttpMethod.Get, path, token);

    public async ValueTask DisposeAsync()
    {
        await Fake.DisposeAsync();
        folder.Dispose();
    }
}
