using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Dracarys.Fakes.AiProvider;
using Dracarys.Fakes.Tests.Support;

namespace Dracarys.Fakes.Tests;

/// <summary>F03-T09 and F03-CA10: the fake AI provider in the formats of Anthropic and OpenAI.</summary>
public sealed class FakeAiProviderTests
{
    static Task<RunningFake> StartAsync() => RunningFake.StartAsync(AiProviderApplication.Create);

    static HttpRequestMessage Anthropic(string? key = "sk-ant-test")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
        {
            Content = new StringContent(
                """{"model":"claude-test","max_tokens":1024,"messages":[{"role":"user","content":"Fix issue #42"}]}""",
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Add("anthropic-version", "2023-06-01");

        if (key is not null)
        {
            request.Headers.Add("x-api-key", key);
        }

        return request;
    }

    static HttpRequestMessage OpenAi(string? key = "sk-test")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1/responses")
        {
            Content = new StringContent("""{"model":"gpt-test","input":"Fix issue #42"}""", Encoding.UTF8, "application/json"),
        };

        if (key is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        return request;
    }

    static async Task SetModeAsync(RunningFake provider, string mode)
    {
        using var response = await provider.PostJsonAsync("/_control/mode", new { mode });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void The_patch_is_the_diff_of_the_fixture()
    {
        Assert.Equal(FixturePatch.Diff, FixtureDocument.Patch);
        Assert.Equal("Accept both selectors", FixturePatch.Summary);
    }

    [Fact]
    public async Task Ca10_api_success_answers_200_with_the_patch_in_the_anthropic_messages_format()
    {
        await using var provider = await StartAsync();

        using var response = await provider.SendAsync(Anthropic());
        var body = await response.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("message", body.Text("type"));
        Assert.Equal("assistant", body.Text("role"));
        Assert.Equal("claude-test", body.Text("model"));
        Assert.Equal("end_turn", body.Text("stop_reason"));
        Assert.StartsWith("msg_", body.Text("id"));
        Assert.NotNull(body["usage"]?["input_tokens"]);

        var content = Assert.Single(body["content"]!.AsArray());
        Assert.Equal("text", content.Text("type"));
        AssertAdapterOutput(content.Text("text"));
    }

    [Fact]
    public async Task Ca10_api_success_answers_200_with_the_patch_in_the_openai_responses_format()
    {
        await using var provider = await StartAsync();

        using var response = await provider.SendAsync(OpenAi());
        var body = await response.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("response", body.Text("object"));
        Assert.Equal("completed", body.Text("status"));
        Assert.Equal("gpt-test", body.Text("model"));
        Assert.StartsWith("resp_", body.Text("id"));

        var message = Assert.Single(body["output"]!.AsArray());
        Assert.Equal("message", message.Text("type"));
        Assert.Equal("assistant", message.Text("role"));
        var content = Assert.Single(message!["content"]!.AsArray());
        Assert.Equal("output_text", content.Text("type"));
        AssertAdapterOutput(content.Text("text"));
    }

    [Fact]
    public async Task Ca10_invalid_key_answers_401_in_the_error_format_of_each_provider()
    {
        await using var provider = await StartAsync();
        await SetModeAsync(provider, "invalid-key");

        using var anthropic = await provider.SendAsync(Anthropic());
        using var openAi = await provider.SendAsync(OpenAi());
        var anthropicBody = await anthropic.JsonAsync();
        var openAiBody = await openAi.JsonAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, anthropic.StatusCode);
        Assert.Equal("error", anthropicBody.Text("type"));
        Assert.Equal("authentication_error", anthropicBody["error"].Text("type"));
        Assert.Equal(HttpStatusCode.Unauthorized, openAi.StatusCode);
        Assert.Equal("invalid_api_key", openAiBody["error"].Text("code"));
    }

    [Fact]
    public async Task Ca10_unavailable_answers_503_to_every_call()
    {
        await using var provider = await StartAsync();
        await SetModeAsync(provider, "unavailable");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var anthropic = await provider.SendAsync(Anthropic());
            using var openAi = await provider.SendAsync(OpenAi());

            Assert.Equal(HttpStatusCode.ServiceUnavailable, anthropic.StatusCode);
            Assert.Equal("api_error", (await anthropic.JsonAsync())["error"].Text("type"));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, openAi.StatusCode);
            Assert.Equal("server_error", (await openAi.JsonAsync())["error"].Text("type"));
        }
    }

    [Fact]
    public async Task Without_a_key_the_answer_is_401_even_in_api_success()
    {
        await using var provider = await StartAsync();

        using var anthropic = await provider.SendAsync(Anthropic(key: null));
        using var openAi = await provider.SendAsync(OpenAi(key: null));

        Assert.Equal(HttpStatusCode.Unauthorized, anthropic.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, openAi.StatusCode);
    }

    [Fact]
    public async Task The_provider_counts_every_call_received_and_reset_clears_the_count_and_the_mode()
    {
        await using var provider = await StartAsync();
        (await provider.SendAsync(Anthropic())).Dispose();
        await SetModeAsync(provider, "unavailable");
        (await provider.SendAsync(Anthropic())).Dispose();
        (await provider.SendAsync(OpenAi())).Dispose();

        var state = await provider.GetJsonAsync("/_control/state");
        Assert.Equal("unavailable", state.Text("mode"));
        Assert.Equal(2, state["calls"]!["messages"]!.GetValue<int>());
        Assert.Equal(1, state["calls"]!["responses"]!.GetValue<int>());
        Assert.Equal(3, state["calls"]!["total"]!.GetValue<int>());

        using var reset = await provider.PostAsync("/_control/reset");
        var after = await provider.GetJsonAsync("/_control/state");

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal("api-success", after.Text("mode"));
        Assert.Equal(0, after["calls"]!["total"]!.GetValue<int>());
        Assert.Equal("api-success", (await provider.GetJsonAsync("/_control/mode")).Text("mode"));
    }

    [Fact]
    public async Task An_unknown_mode_answers_400_and_keeps_the_mode()
    {
        await using var provider = await StartAsync();

        using var response = await provider.PostJsonAsync("/_control/mode", new { mode = "provider-invalid-key" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("api-success", (await provider.GetJsonAsync("/_control/mode")).Text("mode"));
    }

    [Fact]
    public async Task The_patch_of_the_answer_turns_selectors_of_version_A_into_version_B()
    {
        await using var provider = await StartAsync();
        using var response = await provider.SendAsync(Anthropic());
        var output = JsonNode.Parse((await response.JsonAsync())["content"]![0].Text("text"))!;

        using var work = new TempDirectory();
        var selectors = work.Combine("automations", "extract-orders", "Selectors.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(selectors)!);
        await File.WriteAllTextAsync(selectors, FixtureDocument.SelectorsVersionA, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(work.Combine("answer.diff"), output.Text("patch"), TestContext.Current.CancellationToken);

        await GitCli.MustAsync(work.Path, null, "apply", "answer.diff");

        Assert.Contains("id == \"orders\" || id == \"orders-v2\"", await File.ReadAllTextAsync(selectors, TestContext.Current.CancellationToken));
    }

    static void AssertAdapterOutput(string text)
    {
        var output = JsonNode.Parse(text)!.AsObject();

        Assert.Equal("Accept both selectors", output.Text("summary"));
        Assert.Equal(FixtureDocument.Patch, output.Text("patch"));
        Assert.Equal(2, output.Count);
    }
}
