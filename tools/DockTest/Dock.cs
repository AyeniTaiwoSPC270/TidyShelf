using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace DockTest;

/// <summary>A plain dock and a list of checks that tick themselves. The looks are not the point here.</summary>
internal sealed class Dock : Window
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out WindowsBar.Rect area);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);

    private const int DockHeight = 76, Limit = 10 * 60;

    private sealed class Check(string text)
    {
        public readonly TextBlock Line = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 5) };
        public bool? Passed { get; private set; }
        public void Set(bool? passed, string? note = null)
        {
            Passed = passed;
            Line.Text = (passed switch { true => "✔  ", false => "✘  ", _ => "○  " }) + text + (note == null ? "" : $" ({note})");
            Line.Foreground = passed switch { true => Brushes.LightGreen, false => Brushes.Salmon, _ => Brushes.White };
        }
    }

    private readonly Check _hidden = new("The Windows taskbar is gone"), _key = new("Press the Windows key: this window should react, not the Windows Start menu"),
        _combo = new("Press Windows + E: File Explorer should open"), _room = new("Maximise a window: it should stop above the dock"),
        _panel = new("Click Wi-Fi and sound: the Windows panel should open"), _crash = new("Click Crash it: the taskbar should come back by itself. Then open this test again");
    private readonly TextBlock _clock = Text("", 18), _time = Text("", 13), _taps = Text("", 15);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DateTime _started = DateTime.Now;
    private readonly Window _list;
    private KeyWatch? _keys;
    private DateTime _barUntil;
    private int _count;
    private IntPtr _handle;
    private WindowsBar.Rect _reserved;

    public Dock()
    {
        (WindowStyle, ResizeMode, AllowsTransparency, Background) = (WindowStyle.None, ResizeMode.NoResize, true, Brushes.Transparent);
        (Topmost, ShowInTaskbar, ShowActivated, SizeToContent) = (true, false, false, SizeToContent.WidthAndHeight);
        Title = "Tidyshelf dock test";
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children =
        {
            Button("Start", Tapped),
            Button("Files", () => Process.Start("explorer.exe")),
            Button("Wi-Fi and sound", () => { KeyWatch.Send('A'); Later(1200, () => _panel.Set(IsShell(Front()), Front())); }),
            Button("Notifications", () => KeyWatch.Send('N')),
            Button("Show Windows bar (8 s)", () => { _barUntil = DateTime.Now.AddSeconds(8); WindowsBar.Show(); }),
            _clock,
        } };
        _clock.Margin = new Thickness(16, 0, 10, 0);
        Content = new Border { Child = row, Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(22), Background = new SolidColorBrush(Color.FromArgb(0xD8, 18, 22, 58)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x90, 255, 255, 255)), BorderThickness = new Thickness(1.5) };

        Check[] checks = [_hidden, _key, _combo, _room, _panel, _crash];
        foreach (var check in checks) check.Set(null);
        var marker = Path.Combine(WindowsBar.Folder, "crash-recovered");
        if (File.Exists(marker)) { _crash.Set(true); File.Delete(marker); }

        var body = new StackPanel { Margin = new Thickness(22) };
        body.Children.Add(Text("Dock safety test", 22));
        body.Children.Add(_time);
        foreach (var check in checks) { check.Line.FontSize = 15; body.Children.Add(check.Line); }
        body.Children.Add(_taps);
        body.Children.Add(new WrapPanel { Margin = new Thickness(0, 12, 0, 0), Children = { Button("Crash it", () => { WindowsBar.Write("Crashing on purpose."); Process.GetCurrentProcess().Kill(); }), Button("Stop the test", Close) } });
        _list = new Window
        {
            Title = "Tidyshelf dock safety test", Content = body, Width = 520, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.CanMinimize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = new SolidColorBrush(Color.FromRgb(18, 22, 58)), Topmost = true,
        };

        SourceInitialized += (_, _) => Begin();
        SizeChanged += (_, _) => Place();
        Closed += (_, _) => { _timer.Stop(); _keys?.Dispose(); WindowsBar.Release(_handle); _list.Close(); };
        _list.Closed += (_, _) => Close();
    }

    private void Begin()
    {
        _handle = new WindowInteropHelper(this).Handle;
        WindowsBar.Write($"Started on {Environment.OSVersion}, screen {GetSystemMetrics(0)}x{GetSystemMetrics(1)}, scale {Scale}.");
        WindowsBar.Hide();
        _reserved = WindowsBar.Reserve(_handle, new() { Right = GetSystemMetrics(0), Bottom = GetSystemMetrics(1) }, (int)(DockHeight * Scale));
        _keys = new KeyWatch(() => Dispatcher.BeginInvoke(Tapped), key => Dispatcher.BeginInvoke(() => Combination(key)));
        if (!_keys.Works) _key.Set(false, "Windows refused the key hook");
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Tick();
        _list.Show();
    }

    private double Scale => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1;

    private void Place()
    {
        if (_handle == IntPtr.Zero) return;
        Left = (_reserved.Left + _reserved.Right) / Scale / 2 - ActualWidth / 2;
        Top = _reserved.Bottom / Scale - ActualHeight - 8;
    }

    private void Tick()
    {
        var left = Limit - (int)(DateTime.Now - _started).TotalSeconds;
        if (left <= 0) { Close(); return; }
        (_clock.Text, _time.Text) = ($"{DateTime.Now:HH:mm}", $"It ends by itself in {left / 60}:{left % 60:00} and puts everything back.");

        var full = FullScreen();
        if (_keys != null) _keys.Paused = full;
        Visibility = full ? Visibility.Hidden : Visibility.Visible;
        if (DateTime.Now < _barUntil) return;
        // Windows brings its bar back now and then, so it is hidden again.
        WindowsBar.Hide();
        if ((DateTime.Now - _started).TotalSeconds > 3) _hidden.Set(WindowsBar.IsHidden);

        var front = GetForegroundWindow();
        if (_room.Passed != true && IsZoomed(front) && GetWindowRect(front, out var area))
            _room.Set(area.Bottom <= _reserved.Top + 12, $"window ends at {area.Bottom}, dock starts at {_reserved.Top}");
        Place();
    }

    private void Tapped()
    {
        _count++;
        _taps.Text = $"Start was pressed {_count} time(s).";
        _list.Activate();
        Later(700, () =>
        {
            var front = Front();
            _key.Set(!IsShell(front), IsShell(front) ? "the Windows menu opened too" : null);
        });
    }

    private void Combination(int key)
    {
        if (key == 'E') Later(2500, () => { if (_combo.Passed != true) _combo.Set(Front() == "explorer: CabinetWClass", Front()); });
    }

    /// <summary>The program and window type in front. Titles are left out, because they can be private.</summary>
    private static string Front()
    {
        var window = GetForegroundWindow();
        var name = new StringBuilder(128);
        GetClassName(window, name, name.Capacity);
        GetWindowThreadProcessId(window, out var id);
        try { return $"{Process.GetProcessById(id).ProcessName}: {name}"; }
        catch (ArgumentException) { return name.ToString(); }
    }

    private static bool IsShell(string front) =>
        new[] { "StartMenuExperienceHost", "SearchHost", "SearchApp", "ShellExperienceHost", "ShellHost", "ControlCenter" }.Any(n => front.Contains(n, StringComparison.OrdinalIgnoreCase));

    private static bool FullScreen()
    {
        var front = GetForegroundWindow();
        var name = new StringBuilder(64);
        GetClassName(front, name, name.Capacity);
        return front != IntPtr.Zero && name.ToString() is not ("Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow") && !IsZoomed(front) && GetWindowRect(front, out var r)
            && r.Left <= 0 && r.Top <= 0 && r.Right >= GetSystemMetrics(0) && r.Bottom >= GetSystemMetrics(1);
    }

    private static void Later(int milliseconds, Action run)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); run(); };
        timer.Start();
    }

    private static TextBlock Text(string text, double size) => new() { Text = text, FontSize = size, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 6) };

    private static Button Button(string text, Action click)
    {
        var button = new Button { Content = text, Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4), FontSize = 14, Focusable = false };
        button.Click += (_, _) => click();
        return button;
    }
}
