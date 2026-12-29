using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Ai;

/// <summary>Chat and writing tools. Text leaves the PC only when Send is pressed.</summary>
internal sealed class AiWindow : GlassWindow
{
    public static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public static IAiClient Client(Settings settings) =>
        new OpenAiClient(Http, new AiConfig(settings.AiBaseUrl, settings.AiModel), () => KeyStore.Read("ai"));

    private readonly Settings _settings;
    private readonly TextBox _output = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(6) };
    private readonly TextBox _input = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 92, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Dictionary<AiMode, RadioButton> _modes = [];
    private readonly List<Message> _chat = [];
    private CancellationTokenSource? _sending;
    private AiMode _mode;

    public AiWindow(Settings settings, Action changed) : base(L.T("AI tools"), resizable: true)
    {
        _settings = settings;
        (Width, Height, MinWidth, MinHeight) = (620, 620, 460, 440);

        var language = Ui.Field(L.T("Translate into"), settings.TranslateTo, v => { settings.TranslateTo = v; changed(); });
        var tabs = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var (name, mode) in new[] { (L.T("Chat"), AiMode.Chat), (L.T("Translate"), AiMode.Translate), (L.T("Writing help"), AiMode.Write), (L.T("Summarise"), AiMode.Summarise) })
        {
            var tab = new RadioButton { GroupName = "ai", Content = name };
            tab.SetResourceReference(StyleProperty, "TabItemPill");
            tab.Checked += (_, _) => { _mode = mode; language.Visibility = mode == AiMode.Translate ? Visibility.Visible : Visibility.Collapsed; };
            _modes[mode] = tab;
            tabs.Children.Add(tab);
        }
        _modes[AiMode.Chat].IsChecked = true;
        System.Windows.Automation.AutomationProperties.SetName(_output, L.T("Answers"));
        System.Windows.Automation.AutomationProperties.SetName(_input, L.T("Your text"));

        var top = Ui.Stack(tabs, language);
        var bottom = Ui.Stack(_input,
            Ui.Wrap(Ui.Primary(L.T("Send"), () => _ = Send()), Ui.Button(L.T("Stop"), () => _sending?.Cancel()), Ui.Button(L.T("Clear"), () => { _chat.Clear(); _output.Clear(); })),
            Ui.Hint(L.F("Pressing Send sends your text to {0}.", settings.AiBaseUrl)));
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        Body = new DockPanel { Margin = new Thickness(20, 4, 20, 14), Children = { top, bottom, _output } };
        Closed += (_, _) => _sending?.Cancel();
    }

    /// <summary>Fills in what was chosen elsewhere. It is not sent until Send is pressed.</summary>
    public void Prepare(AiMode? mode, string? text)
    {
        if (mode is { } m) _modes[m].IsChecked = true;
        if (!string.IsNullOrEmpty(text)) _input.Text = text;
        _input.Focus();
        _input.CaretIndex = _input.Text.Length;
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
