using System.Net;
using System.Text;
using System.Text.Json;
using Dracarys.Api.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dracarys.Api.Tests.Support;

/// <summary>A clock that the test moves by hand.</summary>
public sealed class ManualClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

    public void Advance(TimeSpan span) => Now += span;
}

/// <summary>
/// One API per test, through <c>WebApplicationFactory</c>, over its own SQLite file and its own
/// data directory, with a manual clock. The configuration is passed as the variables would be.
/// </summary>
public sealed class ApiHost : IDisposable
{
    public static readonly DateTimeOffset Start = new(2026, 12, 3, 13, 0, 0, TimeSpan.Zero);

    readonly ApiFactory factory;
    HttpClient? client;

    /// <param name="createDatabase">Without it, the database file does not exist.</param>
    /// <param name="settings">Variables that replace the defaults of the test.</param>
    public ApiHost(bool createDatabase = true, IReadOnlyDictionary<string, string>? settings = null)
    {
        Root = Path.Combine(Path.GetTempPath(), "dracarys-api-tests", Guid.NewGuid().ToString("N"));
        DataDirectory = Path.Combine(Root, "data");
        Directory.CreateDirectory(Path.Combine(DataDirectory, "candidates"));
        DatabasePath = Path.Combine(Root, "drogon.db");
        Db = createDatabase ? DrogonDb.Create(DatabasePath) : new DrogonDb(DatabasePath);

        var variables = new Dictionary<string, string>
        {
            [ApiConfiguration.DatabaseVariable] = DatabasePath,
            [ApiConfiguration.DataDirectoryVariable] = DataDirectory,
            [ApiConfiguration.UrlsVariable] = "http://127.0.0.1:0",
        };

        foreach (var (name, value) in settings ?? new Dictionary<string, string>())
        {
            variables[name] = value;
        }

        factory = new ApiFactory(builder =>
        {
            builder.UseEnvironment("Production");

            foreach (var (name, value) in variables)
            {
                builder.UseSetting(name, value);
            }

            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
        });
    }

    public string Root { get; }

    public string DataDirectory { get; }

    public string DatabasePath { get; }

    public DrogonDb Db { get; }

    public ManualClock Clock { get; } = new(Start);

    public HttpClient Client => client ??= factory.CreateClient();

    public IServiceProvider Services => factory.Services;

    /// <summary>Registers a candidate as Gendry would: <c>candidates/&lt;id&gt;.tar</c>.</summary>
    public void AddCandidate(string id) =>
        File.WriteAllBytes(Path.Combine(DataDirectory, "candidates", id + ".tar"), [0]);

    public Task<HttpResponseMessage> Post(string path, string body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

        if (idempotencyKey is not null)
        {
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        }

        return Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> Get(string path) => Client.GetAsync(path, TestContext.Current.CancellationToken);

    /// <summary>Posts and returns the id of the accepted command.</summary>
    public async Task<string> PostAccepted(string path, string body, string? idempotencyKey = null)
    {
        using var response = await Post(path, body, idempotencyKey);

        return await Responses.AssertAccepted(response);
    }

    public void Dispose()
    {
        client?.Dispose();
        factory.Dispose();
        SqliteConnection.ClearAllPools();

        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A file still open on some host; the temporary directory is cleaned by the system.
        }
    }

    sealed class ApiFactory(Action<IWebHostBuilder> configure) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => configure(builder);
    }
}

/// <summary>Assertions on the responses, each one checked against <c>doc/openapi.yaml</c>.</summary>
public static class Responses
{
    static readonly string[] ProblemFields = ["type", "title", "status", "code", "detail"];

    /// <summary>202 with <c>Location: /v1/executions/{id}</c> and the body <c>{id}</c> (ExecutionAccepted).</summary>
    public static async Task<string> AssertAccepted(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, $"expected 202, got {(int)response.StatusCode}: {text}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(text);
        OpenApiContract.AssertValid("ExecutionAccepted", body.RootElement);

        var id = body.RootElement.GetProperty("id").GetString()!;
        Assert.True(Guid.TryParseExact(id, "D", out _), $"id is not a UUID: {id}");
        Assert.Equal(id.ToLowerInvariant(), id);
        Assert.Equal($"/v1/executions/{id}", response.Headers.Location?.OriginalString);

        return id;
    }

    /// <summary>
    /// A Problem (RFC 9457) with the status and the code, in <c>application/problem+json</c>, with the
    /// <c>urn:dracarys:problem:</c> type and no field beyond the contract ones.
    /// </summary>
    public static async Task<JsonElement> AssertProblem(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == status, $"expected {(int)status}, got {(int)response.StatusCode}: {text}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(text);
        var problem = body.RootElement;
        OpenApiContract.AssertValid("Problem", problem);

        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.Equal("urn:dracarys:problem:" + code.ToLowerInvariant().Replace('_', '-'), problem.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.All(problem.EnumerateObject(), field => Assert.Contains(field.Name, ProblemFields));

        return problem.Clone();
    }

    /// <summary>200 with an Execution valid against the schema, conditional rules included.</summary>
    public static async Task<JsonElement> AssertExecution(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"expected 200, got {(int)response.StatusCode}: {text}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var body = JsonDocument.Parse(text);
        OpenApiContract.AssertValid("Execution", body.RootElement);

        return body.RootElement.Clone();
    }
}
