// Fake GitHub of the Dracarys tests (F03-E01). The address comes from ASPNETCORE_URLS or
// ASPNETCORE_HTTP_PORTS (8080 in the container image); the repositories, from FAKE_GITHUB_REPOS_DIR.
using Dracarys.Fakes.GitHub;

await GitHubApplication.Create(args).RunAsync();
