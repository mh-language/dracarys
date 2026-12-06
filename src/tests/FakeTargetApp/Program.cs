// Fake target application of the Dracarys tests (F03-E02). The address comes from ASPNETCORE_URLS
// or ASPNETCORE_HTTP_PORTS (8080 in the container image).
using Dracarys.Fakes.TargetApp;

await TargetApplication.Create(args).RunAsync();
