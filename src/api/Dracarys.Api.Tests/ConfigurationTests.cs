using System.Net;
using System.Net.Sockets;
using Dracarys.Api.Configuration;
using Dracarys.Api.Data;
using Dracarys.Api.Tests.Support;

namespace Dracarys.Api.Tests;

/// <summary>F02-T02: configuration validated at startup; F02-CA10.</summary>
public sealed class ConfigurationTests
{
    const string Db = ApiConfiguration.DatabaseVariable;
    const string Data = ApiConfiguration.DataDirectoryVariable;
    const string Retention = ApiConfiguration.IdempotencyRetentionVariable;
    const string Urls = ApiConfiguration.UrlsVariable;

    static Dictionary<string, string?> Valid() => new()
    {
        [Db] = "/var/lib/dracarys/drogon.db",
        [Data] = "/var/lib/dracarys",
        [Urls] = "http://+:8080",
    };

    static IReadOnlyList<string> Problems(Dictionary<string, string?> values) =>
        ApiConfiguration.Problems(name => values.GetValueOrDefault(name));

    [Fact]
    public void Valid_configuration_has_no_problems_and_the_retention_defaults_to_24h()
    {
        var values = Valid();

        Assert.Empty(Problems(values));

        var settings = ApiConfiguration.Load(name => values.GetValueOrDefault(name));
        Assert.Equal("/var/lib/dracarys/drogon.db", settings.DatabasePath);
        Assert.Equal("/var/lib/dracarys", settings.DataDirectory);
        Assert.Equal(TimeSpan.FromHours(24), settings.IdempotencyRetention);
    }

    [Fact]
    public void Missing_required_variables_are_cited_by_name_in_declaration_order()
    {
        Assert.Equal(
            ["DRACARYS_API_DB: missing", "DRACARYS_DATA_DIR: missing", "ASPNETCORE_URLS: missing"],
            Problems([]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_value_counts_as_missing(string blank)
    {
        var values = Valid();
        values[Db] = blank;

        Assert.Equal(["DRACARYS_API_DB: missing"], Problems(values));
    }

    [Theory]
    [InlineData(Db, "data/drogon.db")]
    [InlineData(Db, "C:drogon.db")]
    [InlineData(Data, "~/dracarys")]
    [InlineData(Retention, "1d")]
    [InlineData(Retention, "0s")]
    [InlineData(Retention, "01h")]
    [InlineData(Retention, "1h30m")]
    [InlineData(Retention, "-5m")]
    [InlineData(Retention, "30")]
    [InlineData(Retention, "1234567890h")]
    [InlineData(Urls, "localhost:8080")]
    [InlineData(Urls, "ftp://host:21")]
    [InlineData(Urls, "http://")]
    [InlineData(Urls, "http://+:8080;")]
    [InlineData(Urls, "http://a b:8080")]
    public void An_invalid_value_is_cited_with_its_format_and_without_the_value(string name, string value)
    {
        var values = Valid();
        values[name] = value;

        // The message is fixed for each format: it cannot carry the value.
        var expected = name switch
        {
            Db or Data => @"absolute path (for example, /var/lib/dracarys or C:\Dracarys)",
            Retention => "<n>ms, <n>s, <n>m or <n>h, with n an integer greater than zero (for example, 30s)",
            _ => "one or more http:// or https:// URLs separated by ; (for example, http://+:8080)",
        };

        Assert.Equal([$"{name}: expected format: {expected}"], Problems(values));
    }

    [Theory]
    [InlineData("500ms", 500)]
    [InlineData("30s", 30_000)]
    [InlineData("15m", 900_000)]
    [InlineData("24h", 86_400_000)]
    [InlineData(" 2h ", 7_200_000)]
    public void Durations_follow_the_agents_format(string text, long milliseconds)
    {
        var values = Valid();
        values[Retention] = text;

        Assert.Empty(Problems(values));
        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), ApiConfiguration.Load(name => values.GetValueOrDefault(name)).IdempotencyRetention);
    }

    [Fact]
    public void A_duration_beyond_the_time_span_range_saturates_and_the_expiry_is_clamped()
    {
        Assert.Equal(TimeSpan.MaxValue, ApiConfiguration.ParseDuration("999999999h"));
        Assert.Equal("9999-12-31T23:59:59Z", UtcText.After(ApiHost.Start, TimeSpan.MaxValue));
    }

    [Theory]
    [InlineData("/var/lib/dracarys/drogon.db")]
    [InlineData(@"C:\Dracarys\data\drogon.db")]
    [InlineData("D:/dracarys/drogon.db")]
    public void Absolute_paths_of_linux_macos_and_windows_are_accepted(string path)
    {
        var values = Valid();
        values[Db] = path;
        values[Data] = path;

        Assert.Empty(Problems(values));
    }

    [Theory]
    [InlineData("http://+:8080")]
    [InlineData("http://127.0.0.1:5000;https://*:8443")]
    [InlineData("http://[::]:8080")]
    [InlineData("http://localhost:5000/")]
    public void Listen_urls_accept_kestrel_forms(string urls)
    {
        var values = Valid();
        values[Urls] = urls;

        Assert.Empty(Problems(values));
    }

    [Fact]
    public void Load_refuses_an_invalid_configuration_without_citing_values()
    {
        var values = Valid();
        values[Data] = "relative-secret-value";

        var exception = Assert.Throws<InvalidOperationException>(() => ApiConfiguration.Load(name => values.GetValueOrDefault(name)));

        Assert.StartsWith("invalid configuration at startup: DRACARYS_DATA_DIR: expected format: absolute path", exception.Message);
        Assert.DoesNotContain("relative-secret-value", exception.Message);
    }
}

/// <summary>F02-T02 and F02-CA10 on the real process: <c>dotnet Dracarys.Api.dll</c>.</summary>
public sealed class StartupProcessTests : IDisposable
{
    readonly string directory = Directory.CreateTempSubdirectory("dracarys-api-process-").FullName;

    [Fact]
    public async Task Ca10_without_the_database_variable_the_api_exits_with_an_error_that_cites_it()
    {
        var (exitCode, _, error) = await ApiProcess.RunToExit(new Dictionary<string, string>
        {
            [ApiConfiguration.DataDirectoryVariable] = directory,
            [ApiConfiguration.UrlsVariable] = "http://127.0.0.1:0",
        }, directory);

        Assert.Equal(1, exitCode);
        Assert.Equal("invalid configuration at startup: DRACARYS_API_DB: missing", error.Trim());
    }

    [Fact]
    public async Task Every_invalid_variable_is_cited_in_one_message_without_its_value()
    {
        var (exitCode, _, error) = await ApiProcess.RunToExit(new Dictionary<string, string>
        {
            [ApiConfiguration.DatabaseVariable] = "relative-secret-db",
            [ApiConfiguration.DataDirectoryVariable] = directory,
            [ApiConfiguration.IdempotencyRetentionVariable] = "forever-secret",
            [ApiConfiguration.UrlsVariable] = "tcp://secret-host:1",
        }, directory);

        Assert.Equal(1, exitCode);
        Assert.Single(error.Trim().Split('\n'));
        Assert.StartsWith("invalid configuration at startup: DRACARYS_API_DB: expected format: absolute path", error);
        Assert.Contains("; DRACARYS_API_IDEMPOTENCY_RETENTION: expected format: ", error);
        Assert.Contains("; ASPNETCORE_URLS: expected format: ", error);
        Assert.DoesNotContain("secret", error);
    }

    [Fact]
    public async Task With_a_valid_configuration_the_api_starts_and_answers_on_aspnetcore_urls()
    {
        var database = DrogonDb.Create(Path.Combine(directory, "drogon.db")).WithFixtureCatalog();
        var port = FreePort();

        using var process = System.Diagnostics.Process.Start(ApiProcess.StartInfo(new Dictionary<string, string>
        {
            [ApiConfiguration.DatabaseVariable] = database.FilePath,
            [ApiConfiguration.DataDirectoryVariable] = directory,
            [ApiConfiguration.UrlsVariable] = $"http://127.0.0.1:{port}",
        }, directory))!;

        try
        {
            using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            var response = await Eventually(() => client.GetAsync($"/v1/executions/{Guid.NewGuid()}", TestContext.Current.CancellationToken));

            await Responses.AssertProblem(response, HttpStatusCode.NotFound, "EXECUTION_NOT_FOUND");
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    static async Task<HttpResponseMessage> Eventually(Func<Task<HttpResponseMessage>> request)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (true)
        {
            try
            {
                return await request();
            }
            catch (HttpRequestException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(200, TestContext.Current.CancellationToken);
            }
        }
    }
}
