using System.Text.Json.Nodes;
using System.Xml.Linq;
using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>
/// F03-T01 and F03-T03: the automation contract, the manifests of the reference automations and
/// the test profiles, as files of the test monorepo.
/// </summary>
public sealed class AutomationContractTests
{
    static readonly string[] ManifestFields = ["id", "kind", "profile", "project", "arguments", "result"];
    static readonly string[] ProfileFields = ["os", "os_version", "architecture", "runtime", "sdk", "build_tool", "requires_desktop", "dependencies"];
    static readonly string[] Automations = ["extract-orders", "extract-orders-audit", "extract-orders-winforms"];

    static JsonObject ReadJson(string path) => (JsonObject)JsonNode.Parse(File.ReadAllText(path))!;

    [Fact]
    public void The_contract_documents_the_manifest_the_profile_the_invocation_the_result_and_the_exit_code()
    {
        var contract = File.ReadAllText(Path.Combine(Sources.TestMonorepo, "AUTOMATION-CONTRACT.md"));

        foreach (var name in ManifestFields.Concat(ProfileFields))
        {
            Assert.Contains($"`{name}`", contract);
        }

        foreach (var text in new[]
        {
            "automations/<id>/dracarys.json", "profiles/<profile>.json", "`console`", "`winforms`",
            "--dracarys-parameters <parameters.json> --dracarys-result <result.json>",
            "`summary`", "`data`", "`failure`", "{ \"code\": \"<CODE>\", \"message\": \"<text>\" }",
            "`0` on success", "`DRACARYS_TARGET_URL`",
            "`ELEMENT_NOT_FOUND` | 2", "`APPLICATION_UNAVAILABLE` | 3", "`TARGET_TIMEOUT` | 4",
        })
        {
            Assert.Contains(text, contract);
        }
    }

    [Fact]
    public void The_reference_automations_are_the_three_of_the_fixture()
    {
        var folders = Directory.EnumerateDirectories(Sources.Automations).Select(Path.GetFileName).Order(StringComparer.Ordinal);

        Assert.Equal(Automations, folders);
    }

    [Theory]
    [InlineData("extract-orders", "console", "linux-dotnet8-x64", "extract-orders.csproj")]
    [InlineData("extract-orders-audit", "console", "linux-dotnet8-x64", "extract-orders-audit.csproj")]
    [InlineData("extract-orders-winforms", "winforms", "windows-dotnet-framework-48-x86", "extract-orders-winforms.csproj")]
    public void Each_manifest_has_exactly_the_contract_fields(string id, string kind, string profile, string project)
    {
        var folder = Path.Combine(Sources.Automations, id);
        var manifest = ReadJson(Path.Combine(folder, "dracarys.json"));

        Assert.Equal(ManifestFields.Order(StringComparer.Ordinal), manifest.Select(pair => pair.Key).Order(StringComparer.Ordinal));
        Assert.Equal(id, manifest.Text("id"));
        Assert.Equal(kind, manifest.Text("kind"));
        Assert.Equal(profile, manifest.Text("profile"));
        Assert.Equal(project, manifest.Text("project"));
        Assert.Equal("file", manifest.Text("result"));
        Assert.Equal(
            ["--dracarys-parameters", "{parameters}", "--dracarys-result", "{result}"],
            manifest["arguments"]!.AsArray().Select(item => item!.GetValue<string>()));
        Assert.True(File.Exists(Path.Combine(folder, project)), project);
        Assert.True(File.Exists(Path.Combine(Sources.Profiles, $"{profile}.json")), profile);
    }

    [Theory]
    [InlineData("linux-dotnet8-x64", "linux", "x64", "Microsoft.NETCore.App 8.0", "8.0.100", false)]
    [InlineData("linux-dotnet8-arm64", "linux", "arm64", "Microsoft.NETCore.App 8.0", "8.0.100", false)]
    [InlineData("windows-dotnet8-x64", "windows", "x64", "Microsoft.NETCore.App 8.0", "8.0.100", false)]
    [InlineData("windows-dotnet-framework-48-x86", "windows", "x86", ".NETFramework 4.8", "8.0.100", true)]
    [InlineData("linux-dotnet10-x64", "linux", "x64", "Microsoft.NETCore.App 10.0", "10.0.100", false)]
    public void Each_test_profile_has_exactly_the_contract_fields(string id, string os, string architecture, string runtime, string sdk, bool desktop)
    {
        var profile = ReadJson(Path.Combine(Sources.Profiles, $"{id}.json"));

        Assert.Equal(ProfileFields.Order(StringComparer.Ordinal), profile.Select(pair => pair.Key).Order(StringComparer.Ordinal));
        Assert.Equal(os, profile.Text("os"));
        Assert.Equal("any", profile.Text("os_version"));
        Assert.Equal(architecture, profile.Text("architecture"));
        Assert.Equal(runtime, profile.Text("runtime"));
        Assert.Equal(sdk, profile.Text("sdk"));
        Assert.Equal("dotnet", profile.Text("build_tool"));
        Assert.Equal(desktop, profile["requires_desktop"]!.GetValue<bool>());
        Assert.Empty(profile["dependencies"]!.AsArray());
    }

    [Fact]
    public void The_profiles_are_the_five_of_the_spec()
    {
        var profiles = Directory.EnumerateFiles(Sources.Profiles, "*.json").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);

        Assert.Equal(
            ["linux-dotnet10-x64", "linux-dotnet8-arm64", "linux-dotnet8-x64", "windows-dotnet-framework-48-x86", "windows-dotnet8-x64"],
            profiles);
    }

    [Theory]
    [InlineData("extract-orders", "net8.0", null)]
    [InlineData("extract-orders-audit", "net8.0", null)]
    [InlineData("extract-orders-winforms", "net48", "x86")]
    public void Each_automation_project_is_self_contained(string id, string framework, string? platform)
    {
        var project = XDocument.Load(Path.Combine(Sources.Automations, id, $"{id}.csproj"));
        string? Property(string name) => project.Descendants(name).SingleOrDefault()?.Value;

        Assert.Equal("false", Property("ImportDirectoryBuildProps"));
        Assert.Equal("false", Property("ImportDirectoryBuildTargets"));
        Assert.Equal("false", Property("ImportDirectoryPackagesProps"));
        Assert.Equal(framework, Property("TargetFramework"));
        Assert.Equal(platform, Property("PlatformTarget"));
        Assert.Empty(project.Descendants("PackageReference"));
        Assert.Empty(project.Descendants("ProjectReference"));

        if (framework == "net8.0")
        {
            Assert.Equal("false", Property("CheckEolTargetFramework"));
        }
    }

    [Fact]
    public void Nothing_in_the_test_monorepo_imports_settings_from_outside_an_automation_folder()
    {
        var names = new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", "NuGet.config", "nuget.config" };
        var found = Directory.EnumerateFiles(Sources.TestMonorepo, "*", SearchOption.AllDirectories)
            .Where(file => names.Contains(Path.GetFileName(file)));

        Assert.Empty(found);
    }

    [Fact]
    public void The_automations_are_outside_the_solution()
    {
        var solution = File.ReadAllText(Path.Combine(Sources.RepositoryRoot, "src", "Dracarys.slnx"));

        Assert.DoesNotContain("test-monorepo", solution);
        Assert.Contains("tests/FakeGitHub/FakeGitHub.csproj", solution);
        Assert.Contains("tests/Dracarys.Fakes.Tests/Dracarys.Fakes.Tests.csproj", solution);
    }
}
