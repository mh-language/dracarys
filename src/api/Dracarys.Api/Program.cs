using Dracarys.Api;
using Dracarys.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDracarysApi();

var app = builder.Build();

// F02-T02: with an invalid configuration the API does not start. A single message on stderr
// cites each variable and its problem, never the value, and the process exits with 1.
var problems = ApiConfiguration.Problems(name => app.Configuration[name]);

if (problems.Count > 0)
{
    await Console.Error.WriteLineAsync(ApiConfiguration.StartupMessage(problems));
    return 1;
}

app.UseDracarysApi();
await app.RunAsync();

return 0;
