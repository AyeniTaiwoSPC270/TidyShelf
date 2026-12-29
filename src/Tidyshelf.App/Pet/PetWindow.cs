using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidyshelf.App.Ai;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Pet;

namespace Tidyshelf.App.Pet;

/// <summary>A small creature that idles, walks and sleeps at the bottom of the screen. Click it to chat.</summary>
internal sealed class PetWindow : Window
{
    private enum Mood { Idle, Walk, Sleep, React }

    private readonly Settings _settings;
    private readonly Action<PetAction> _act;
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private readonly Canvas _body = new() { Width = 96, Height = 96, Background = Brushes.Transparent };
    private readonly TextBlock _bubble = new() { TextWrapping = TextWrapping.Wrap, MaxWidth = 170 };
    private readonly Ellipse _leftEye = Eye(30), _rightEye = Eye(56);
    private readonly TranslateTransform _bounce = new();
    private readonly Random _random = new();
    private Mood _mood;
    private int _left = 30, _step, _direction = 1;

    public PetWindow(Settings settings, Action<PetAction> act)
    {
        _settings = settings;
        _act = act;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Width = 190;
        Height = 180;
        var screen = Shell.Screens()[0];
        Left = screen.X + screen.W - Width - 40;
        Top = screen.Y + screen.H - Height;

        Draw();
        _body.RenderTransform = _bounce;
        var speech = new Border { Child = _bubble, Background = Brushes.White, CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Bottom };
        var panel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(_body, Dock.Bottom);
        panel.Children.Add(_body);
        panel.Children.Add(speech);
        Content = panel;

        _body.MouseLeftButtonDown += (_, _) =>
        {
            var before = new Point(Left, Top);
            DragMove();
            if (new Point(Left, Top) != before) return;
            _mood = Mood.React;
            _left = 12;
            Chat();
        };
        _tick.Tick += (_, _) => Step(screen);
        _tick.Start();
        Closed += (_, _) => _tick.Stop();

        void Say(string text)
        {
            _bubble.Text = text;
            speech.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        _say = Say;
    }

    private readonly Action<string> _say;

    private static Ellipse Eye(double x)
    {
        var eye = new Ellipse { Width = 10, Height = 12, Fill = Brushes.Black };
        Canvas.SetLeft(eye, x);
        Canvas.SetTop(eye, 40);
        return eye;
    }

    private void Draw()
    {
        if (_settings.PetPicture is { } file && File.Exists(file))
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(file);
            bitmap.EndInit();
            _body.Children.Add(new Image { Source = bitmap, Width = 96, Height = 96 });
            return;
        }
        var fur = new SolidColorBrush(Color.FromRgb(120, 196, 170));
        void Add(Shape shape, double x, double y)
        {
            Canvas.SetLeft(shape, x);
            Canvas.SetTop(shape, y);
            _body.Children.Add(shape);
        }
        Add(new Polygon { Points = [new(0, 26), new(10, 0), new(24, 22)], Fill = fur }, 14, 10);
        Add(new Polygon { Points = [new(0, 22), new(14, 0), new(24, 26)], Fill = fur }, 58, 10);
        Add(new Ellipse { Width = 80, Height = 70, Fill = fur }, 8, 22);
        Add(new Ellipse { Width = 44, Height = 28, Fill = Brushes.Honeydew }, 26, 56);
        _body.Children.Add(_leftEye);
        _body.Children.Add(_rightEye);
    }

    private void Step(Core.Model.Rect screen)
    {
        _step++;
        if (--_left <= 0)
        {
            var roll = _random.Next(10);
            (_mood, _left) = roll < 5 ? (Mood.Idle, 40) : roll < 8 ? (Mood.Walk, 30) : (Mood.Sleep, 100);
            _direction = _random.Next(2) == 0 ? -1 : 1;
        }
        var closed = _mood == Mood.Sleep || (_mood == Mood.Idle && _step % 30 == 0);
        _leftEye.Height = _rightEye.Height = closed ? 2 : 12;
        _bounce.Y = _mood switch { Mood.Walk => _step % 2 * -4, Mood.React => _step % 2 * -14, Mood.Sleep => 4, _ => 0 };
        if (_mood != Mood.Walk) return;
        var next = Left + 5 * _direction;
        if (next < screen.X || next + Width > screen.X + screen.W) _direction = -_direction;
        else Left = next;
    }

    private async void Chat()
    {
        if (Ui.Prompt(L.T("Say something to your pet")) is not { Length: > 0 } text) return;
        _say("…");
        var reply = new System.Text.StringBuilder();
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(1));
            var messages = new List<Message> { new("system", PetActions.SystemPrompt(_settings.PetPersonality)), new("user", text) };
            await foreach (var part in AiWindow.Client(_settings).StreamAsync(messages, limit.Token)) reply.Append(part);
        }
        catch (AiException e) { _say(L.T(e.Message)); return; }
        catch (OperationCanceledException) { _say(L.T("Stopped.")); return; }

        var (words, actions) = PetActions.Parse(reply.ToString());
        _say(words);
        foreach (var action in actions)
        {
            var name = action switch { PetAction.Search => L.T("open search"), PetAction.NewNote => L.T("make a new note"), _ => L.T("start a focus timer") };
            if (Ui.Confirm(L.F("Should I {0}?", name))) _act(action);
        }
    }
}
