using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tidyshelf.Core.Ai;

namespace Tidyshelf.Core.Pet;

public enum PetAction { Search, NewNote, StartPomodoro }

public static partial class PetActions
{
    private static readonly Dictionary<string, PetAction> Tags = new()
    {
        ["search"] = PetAction.Search,
        ["new-note"] = PetAction.NewNote,
        ["pomodoro"] = PetAction.StartPomodoro,
    };

    [GeneratedRegex(@"\[\[([a-z-]+)\]\]")]
    private static partial Regex Tag();

    public static string SystemPrompt(string personality) =>
        $"You are a small desktop pet. Personality: {personality}. Reply in one or two short sentences. " +
        "If the user wants one of these, add the tag at the end: [[search]] opens search, [[new-note]] makes a sticky note, " +
        "[[pomodoro]] starts a focus timer. You cannot do anything else on the computer.";

    /// <summary>Strips all tags and keeps only actions from the fixed list. The user still confirms each.</summary>
    public static (string Text, IReadOnlyList<PetAction> Actions) Parse(string reply)
    {
        var actions = Tag().Matches(reply).Select(m => m.Groups[1].Value).Where(Tags.ContainsKey).Select(t => Tags[t]).Distinct().ToList();
        return (Tag().Replace(reply, "").Trim(), actions);
    }
}

public static class PetImages
{
    /// <summary>Uploads the photo to the image service the user configured and returns a PNG.</summary>
    public static async Task<byte[]> FromPhoto(HttpClient http, AiConfig config, string? key, string photo, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(config.Model), "model" },
            { new StringContent("Turn this into a cute cartoon desktop pet, whole body, plain transparent background."), "prompt" },
        };
        var image = new ByteArrayContent(await File.ReadAllBytesAsync(photo, ct));
        image.Headers.ContentType = new MediaTypeHeaderValue(photo.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
        form.Add(image, "image", "photo" + Path.GetExtension(photo));

        using var request = new HttpRequestMessage(HttpMethod.Post, OpenAiClient.Endpoint(config.BaseUrl, "images/edits")) { Content = form };
        using var response = await OpenAiClient.Send(http, request, key, ct);
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return json.RootElement.GetProperty("data")[0].GetProperty("b64_json").GetBytesFromBase64();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException)
        {
            throw new AiException("The image service did not return a picture.");
        }
    }
}
