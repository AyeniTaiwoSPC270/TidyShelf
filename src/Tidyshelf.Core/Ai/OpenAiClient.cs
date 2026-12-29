using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Tidyshelf.Core.Ai;

public record Message(string Role, string Content);

public record AiConfig(string BaseUrl, string Model);

public class AiException(string message) : Exception(message);

public interface IAiClient
{
    IAsyncEnumerable<string> StreamAsync(IReadOnlyList<Message> m, CancellationToken ct);
}

/// <summary>Talks to any OpenAI-compatible service the user chooses.</summary>
public class OpenAiClient(HttpClient http, AiConfig config, Func<string?> key) : IAiClient
{
    public static Uri Endpoint(string baseUrl, string path)
    {
        if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/" + path, UriKind.Absolute, out var uri)
            || !(uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
            throw new AiException("The service address must start with https:// (http:// only for this PC).");
        return uri;
    }

    public static async Task<HttpResponseMessage> Send(HttpClient http, HttpRequestMessage request, string? key, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(key)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct); }
        catch (HttpRequestException) { throw new AiException("Could not reach the service. Check your connection and the address."); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new AiException("Could not reach the service in time."); }

        if (response.IsSuccessStatusCode) return response;
        var status = response.StatusCode;
        response.Dispose();
        throw new AiException(status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            ? "The service refused the API key."
            : $"The service answered with error {(int)status}.");
    }

    public async IAsyncEnumerable<string> StreamAsync(IReadOnlyList<Message> m, [EnumeratorCancellation] CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config.Model)) throw new AiException("Set a model name in the AI settings.");
        var body = JsonSerializer.Serialize(new { model = config.Model, stream = true, messages = m.Select(x => new { role = x.Role, content = x.Content }) });
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint(config.BaseUrl, "chat/completions"))
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        using var response = await Send(http, request, key(), ct);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        while (true)
        {
            string? line;
            try { line = await reader.ReadLineAsync(ct); }
            catch (IOException) { throw new AiException("The connection to the service was lost."); }
            if (line == null) yield break;
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var data = line[5..].Trim();
            if (data == "[DONE]") yield break;
            if (Delta(data) is { Length: > 0 } text) yield return text;
        }
    }

    private static string? Delta(string data)
    {
        try
        {
            using var json = JsonDocument.Parse(data);
            var choices = json.RootElement.GetProperty("choices");
            return choices.GetArrayLength() > 0 && choices[0].TryGetProperty("delta", out var delta) && delta.TryGetProperty("content", out var content)
                ? content.GetString() : null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }
}
