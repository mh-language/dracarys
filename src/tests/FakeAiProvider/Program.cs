// Fake AI provider of the Dracarys tests (F03-E03). The address comes from ASPNETCORE_URLS or
// ASPNETCORE_HTTP_PORTS (8080 in the container image).
using Dracarys.Fakes.AiProvider;

await AiProviderApplication.Create(args).RunAsync();
