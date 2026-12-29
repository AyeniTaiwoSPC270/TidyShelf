using System.Net;
using System.Text;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public class AiTests
{
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public HttpRequestMessage? Seen;
        public string Body = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Seen = request;
            if (request.Content != null) Body = await request.Content.ReadAsStringAsync(ct);
            return answer(request);
        }
    }

    private static HttpResponseMessage Ok(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8) };

    private static readonly AiConfig Config = new("https://ai.example/v1", "some-model");

    private static async Task<string> Ask(Handler handler, AiConfig? config = null)
    {
        var client = new OpenAiClient(new HttpClient(handler), config ?? Config, () => "sk-secret");
        var text = new StringBuilder();
        await foreach (var part in client.StreamAsync([new("user", "hi")], CancellationToken.None)) text.Append(part);
        return text.ToString();
    }

    [Fact]
    public async Task Streams_the_reply_and_sends_the_key_as_a_bearer_token()
    {
        var handler = new Handler(_ => Ok("""
            : keep-alive

            data: {"choices":[{"delta":{"role":"assistant"}}]}

            data: {"choices":[{"delta":{"content":"Hel"}}]}

            data: {"choices":[{"delta":{"content":"lo"}}]}

            data: [DONE]
            """));
        Assert.Equal("Hello", await Ask(handler));
        Assert.Equal("https://ai.example/v1/chat/completions", handler.Seen!.RequestUri!.ToString());
        Assert.Equal("Bearer sk-secret", handler.Seen.Headers.Authorization!.ToString());
        Assert.Contains("\"stream\":true", handler.Body);
        Assert.DoesNotContain("sk-secret", handler.Body);
    }

    [Fact]
    public async Task Bad_key_is_explained()
    {
        var error = await Assert.ThrowsAsync<AiException>(() => Ask(new Handler(_ => new(HttpStatusCode.Unauthorized))));
        Assert.Contains("key", error.Message);
    }

    [Fact]
    public async Task Offline_is_explained()
    {
        var error = await Assert.ThrowsAsync<AiException>(() => Ask(new Handler(_ => throw new HttpRequestException("no network"))));
        Assert.Contains("reach", error.Message);
    }

    [Theory]
    [InlineData("http://ai.example/v1")]
    [InlineData("not a url")]
    public async Task The_key_is_never_sent_without_https(string url)
    {
        var handler = new Handler(_ => Ok(""));
        await Assert.ThrowsAsync<AiException>(() => Ask(handler, Config with { BaseUrl = url }));
        Assert.Null(handler.Seen);
    }

    [Fact]
    public async Task A_local_server_may_use_http() =>
        Assert.Equal("", await Ask(new Handler(_ => Ok("data: [DONE]")), Config with { BaseUrl = "http://localhost:11434/v1" }));

    [Fact]
    public void Key_is_never_serialized()
    {
        var json = Json.Write(AppState.CreateDefault());
        Assert.DoesNotContain("ApiKey", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Writing_tools_wrap_the_text()
    {
        var messages = AiTasks.Messages(AiMode.Translate, "Good morning", "French");
        Assert.Contains("French", messages[0].Content);
        Assert.Equal(new Message("user", "Good morning"), messages[^1]);
    }
}
