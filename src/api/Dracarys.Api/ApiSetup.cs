using System.Text.Encodings.Web;
using Dracarys.Api.Configuration;
using Dracarys.Api.Data;
using Dracarys.Api.Endpoints;
using Dracarys.Api.Problems;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dracarys.Api;

/// <summary>Services and pipeline of the API.</summary>
internal static class ApiSetup
{
    public static IServiceCollection AddDracarysApi(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();

            return ApiConfiguration.Load(name => configuration[name]);
        });
        services.AddSingleton<DrogonDatabase>();
        services.AddSingleton<CommandStore>();
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

        return services;
    }

    public static WebApplication UseDracarysApi(this WebApplication app)
    {
        app.UseMiddleware<ProblemExceptionMiddleware>();
        app.MapDracarysEndpoints();

        return app;
    }
}
