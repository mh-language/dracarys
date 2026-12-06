using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;

namespace Dracarys.Fakes.GitHub;

/// <summary>
/// The fake GitHub (F03-E01): REST under /repos/{owner}/{repo} (<see cref="RestApi"/>), git smart
/// HTTP under /{owner}/{repo}.git (<see cref="GitHttpBackend"/>), scoped tokens
/// (<see cref="TokenRegistry"/>), injected faults (<see cref="FaultRegistry"/>) and the control
/// routes (<see cref="ControlApi"/>).
/// </summary>
public static class GitHubApplication
{
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        var options = GitHubOptions.From(builder.Configuration);
        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton<GitHubState>();
        builder.Services.AddSingleton<GitRepositories>();
        builder.Services.AddSingleton<TokenRegistry>();
        builder.Services.AddSingleton<FaultRegistry>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.Configure<JsonOptions>(json =>
            json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

        var app = builder.Build();

        // Faults come after routing, which gives the route of a REST call, and before the routes,
        // which check the token.
        app.UseRouting();
        app.Use(FaultRegistry.ApplyAsync);

        RestApi.Map(app);
        GitHttpBackend.Map(app);
        ControlApi.Map(app);

        return app;
    }
}
