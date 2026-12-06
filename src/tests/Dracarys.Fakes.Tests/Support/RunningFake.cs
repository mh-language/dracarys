using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dracarys.Fakes.Tests.Support;

/// <summary>
/// A fake started on a free port of 127.0.0.1 with Kestrel: the automations and git are real
/// processes, so they need a real address. The settings are passed as the variables would be.
/// </summary>
public sealed class RunningFake : IAsyncDisposable
{
    readonly WebApplication app;

    RunningFake(WebApplication app, Uri address)
    {
        this.app = app;
        Address = address;
        Client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(60) };
    }

    /// <summary>The base address, with a final slash.</summary>
    public Uri Address { get; }

    /// <summary>The address without the final slash, as an environment variable would carry it.</summary>
    public string Url => Address.ToString().TrimEnd('/');

    public HttpClient Client { get; }

    public static async Task<RunningFake> StartAsync(
        Func<string[], Action<WebApplicationBuilder>, WebApplication> create,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var app = create([], builder =>
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Configuration.AddInMemoryCollection(settings ?? new Dictionary<string, string?>());
            builder.Logging.ClearProviders();
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.Single();
        return new RunningFake(app, new Uri(address.TrimEnd('/') + "/"));
    }

    public T Service<T>()
        where T : notnull => app.Services.GetRequiredService<T>();

    static CancellationToken Token => TestContext.Current.CancellationToken;

    public async Task<JsonObject> GetJsonAsync(string path)
    {
        using var response = await Client.GetAsync(path, Token);
        response.EnsureSuccessStatusCode();
        return (JsonObject)(await JsonNode.ParseAsync(await response.Content.ReadAsStreamAsync(Token), cancellationToken: Token))!;
    }

    public Task<HttpResponseMessage> PostJsonAsync(string path, object body) => Client.PostAsJsonAsync(path, body, Token);

    public Task<HttpResponseMessage> PostAsync(string path) => Client.PostAsync(path, null, Token);

    public Task<HttpResponseMessage> PostAsync(string path, HttpContent content) => Client.PostAsync(path, content, Token);

    public Task<HttpResponseMessage> GetAsync(string path) => Client.GetAsync(path, Token);

    public Task<string> GetStringAsync(string path) => Client.GetStringAsync(path, Token);

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request) => Client.SendAsync(request, Token);

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
    }
}

/// <summary>Reading JSON answers in the tests.</summary>
public static class Http
{
    public static async Task<JsonNode> JsonAsync(this HttpResponseMessage response) =>
        (await JsonNode.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            cancellationToken: TestContext.Current.CancellationToken))
        ?? throw new InvalidOperationException("empty JSON body");

    public static Task<string> TextAsync(this HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    public static string Text(this JsonNode? node, string name) =>
        node?[name]?.GetValue<string>() ?? throw new InvalidOperationException($"{name} missing in {node?.ToJsonString()}");
}
