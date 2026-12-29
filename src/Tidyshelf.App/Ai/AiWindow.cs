using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Ai;

/// <summary>Chat and writing tools. Text leaves the PC only when Send is pressed.</summary>
internal sealed class AiWindow : Window
{
    public static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public static IAiClient Client(Settings settings) =>
        new OpenAiClient(Http, new AiConfig(settings.AiBaseUrl, settings.AiModel), () => KeyStore.Read("ai"));

    private readonly Settings _settings;
    private readonly TextBox _output = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 300 };
    private readonly TextBox _input = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly List<Message> _chat = [];
    private CancellationTokenSource? _sending;
    private AiMode _mode;

    public AiWindow(Settings settings, Action changed)
    {
        Ui.Themed(this);
        _settings = settings;
        Title = L.T("AI tools");
        Width = 560;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var send = Ui.Button(L.T("Send"), () => _ = Send());
        Content = Ui.Stack(
            Ui.Choice(L.T("Tool"), [(L.T("Chat"), AiMode.Chat), (L.T("Translate"), AiMode.Translate), (L.T("Writing help"), AiMode.Write), (L.T("Summarise"), AiMode.Summarise)],
                _mode, v => _mode = v),
            Ui.Field(L.T("Translate into"), settings.TranslateTo, v => { settings.TranslateTo = v; changed(); }),
            _output, _input,
            Ui.Row(send, Ui.Button(L.T("Stop"), () => _sending?.Cancel()), Ui.Button(L.T("Clear"), () => { _chat.Clear(); _output.Clear(); })),
            Ui.Text(L.F("Pressing Send sends your text to {0}.", settings.AiBaseUrl)));
        Closed += (_, _) => _sending?.Cancel();
    }

    private async Task Send()
    {
        var text = _input.Text.Trim();
        if (text.Length == 0 || _sending != null) return;
        _sending = new CancellationTokenSource();

        var messages = AiTasks.Messages(_mode, text, _settings.TranslateTo);
        if (_mode == AiMode.Chat) messages.InsertRange(1, _chat);
        _output.AppendText($"{L.T("You")}: {text}\n\n");
        var reply = new System.Text.StringBuilder();
        try
        {
            await foreach (var part in Client(_settings).StreamAsync(messages, _sending.Token))
            {
                reply.Append(part);
                _output.AppendText(part);
                _output.ScrollToEnd();
            }
            if (_mode == AiMode.Chat) _chat.AddRange([new("user", text), new("assistant", reply.ToString())]);
            _input.Clear();
        }
        catch (AiException e) { _output.AppendText(L.T(e.Message)); }
        catch (OperationCanceledException) { _output.AppendText(L.T("Stopped.")); }
        finally
        {
            _output.AppendText("\n\n");
            _sending.Dispose();
            _sending = null;
        }
    }
}
