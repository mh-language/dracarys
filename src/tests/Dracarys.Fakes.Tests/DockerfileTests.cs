using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F03-T11, F09-T01: the Dockerfiles of the three C# fakes, built from src/tests
/// (docker build -f src/tests/&lt;Fake&gt;/Dockerfile src/tests). The images themselves are built by
/// docker build, outside dotnet test.
/// </summary>
public sealed class DockerfileTests
{
    [Theory]
    [InlineData("FakeGitHub")]
    [InlineData("FakeTargetApp")]
    [InlineData("FakeAiProvider")]
    public void Each_fake_has_a_dockerfile_that_publishes_it_on_the_dotnet_10_images(string fake)
    {
        var dockerfile = File.ReadAllText(Path.Combine(Sources.Tests, fake, "Dockerfile"));

        Assert.Contains("FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build", dockerfile);
        Assert.Contains("FROM mcr.microsoft.com/dotnet/aspnet:10.0", dockerfile);
        Assert.Contains("COPY Directory.Build.props ./", dockerfile);
        Assert.Contains($"dotnet publish {fake}/{fake}.csproj", dockerfile);
        Assert.Contains($"ENTRYPOINT [\"dotnet\", \"{fake}.dll\"]", dockerfile);
        Assert.Contains("EXPOSE 8080", dockerfile);
    }

    [Fact]
    public void The_fake_github_image_has_git_with_git_http_backend_merge_tree_and_a_repositories_volume()
    {
        var dockerfile = File.ReadAllText(Path.Combine(Sources.Tests, "FakeGitHub", "Dockerfile"));

        Assert.Contains("apt-get install -y --no-install-recommends git", dockerfile);
        Assert.Contains("git-http-backend", dockerfile);
        Assert.Contains("git merge-tree -h 2>&1 | grep -q -- --write-tree", dockerfile);
        Assert.Contains("ENV FAKE_GITHUB_REPOS_DIR=/srv/git", dockerfile);
        Assert.Contains("VOLUME /srv/git", dockerfile);
    }

    [Fact]
    public void The_build_context_leaves_out_the_build_outputs_and_the_test_monorepo()
    {
        var ignore = File.ReadAllLines(Path.Combine(Sources.Tests, ".dockerignore"));

        Assert.Contains("**/bin/", ignore);
        Assert.Contains("**/obj/", ignore);
        Assert.Contains("test-monorepo/", ignore);
    }
}
