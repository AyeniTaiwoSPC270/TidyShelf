using System.Net;
using System.Text;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Pet;

namespace Tidyshelf.Core.Tests;

public class PetTests
{
    [Fact]
    public void Only_listed_actions_are_recognised_and_tags_are_removed()
    {
        var (text, actions) = PetActions.Parse("Sure! [[search]] [[new-note]] [[format-disk]] [[search]]");
        Assert.Equal("Sure!", text);
        Assert.Equal([PetAction.Search, PetAction.NewNote], actions);
    }

    [Fact]
    public void Prompt_carries_the_personality() =>
        Assert.Contains("grumpy", PetActions.SystemPrompt("grumpy"));

    private sealed class Handler : HttpMessageHandler
    {
        public string? Url, Body;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Url = request.RequestUri!.ToString();
            Body = await request.Content!.ReadAsStringAsync(ct);
            return new(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"data":[{"b64_json":"{{Convert.ToBase64String("png"u8)}}"}]}""", Encoding.UTF8),
            };
        }
    }

    [Fact]
    public async Task Photo_goes_to_the_configured_service_and_returns_the_picture()
    {
        using var temp = new TempFolder();
        var handler = new Handler();
        var picture = await PetImages.FromPhoto(new HttpClient(handler), new AiConfig("https://img.example/v1", "m"), "k",
            temp.File("me.png", "photo-bytes"), CancellationToken.None);
        Assert.Equal("png"u8.ToArray(), picture);
        Assert.Equal("https://img.example/v1/images/edits", handler.Url);
        Assert.Contains("photo-bytes", handler.Body);
    }
}
