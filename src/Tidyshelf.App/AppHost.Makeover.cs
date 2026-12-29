using System.Diagnostics;
using System.Windows.Threading;
using Tidyshelf.App.Interop;
using Tidyshelf.App.Makeover;
using Tidyshelf.Core.Desktop;

namespace Tidyshelf.App;

internal partial class AppHost
{
    private DockWindow? _dock;
    private StartMenu? _startMenu;
    private KeyWatch? _keys;

    /// <summary>Switches Tidyshelf's dock and Start on or off. Switched on by hand, it asks whether it works and goes back by itself without an answer.</summary>
    public void SetMakeover(bool on)
    {
        if (on == (_dock != null)) return;
        if (!on)
        {
            StopMakeover();
            Remember(false);
            return;
        }
        StartMakeover();
        if (_dock == null) return;
        // Not a blocking question, because that would also block the dock it is about. Only a yes is saved.
        _question = new KeepDialog();
        _question.Closed += (_, _) =>
        {
            if (_question is not { } asked) return;
            _question = null;
            if (!asked.Keep) StopMakeover();
            Remember(asked.Keep);
        };
        _question.Show();
    }

    private void Remember(bool on)
    {
        if (_down) return;
        Boxes.Settings.Makeover = on;
        Boxes.SaveNow();
        MakeoverChanged?.Invoke();
    }

    private KeepDialog? _question;
    private bool _guarded;

    public event Action? MakeoverChanged;

    private void StartMakeover() => Ui.Safe(() =>
    {
        // The guard runs before anything is hidden. It brings the taskbar back if Tidyshelf is ended or crashes.
        if (!_guarded) Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { ArgumentList = { "--guard", Environment.ProcessId.ToString() }, UseShellExecute = false });
        _guarded = true;
        ShowAgain();
        ShowDock(replaces: true);
        _keys = new KeyWatch(() => System.Windows.Application.Current.Dispatcher.BeginInvoke(ToggleStart));
        if (!_keys.Works) _tray.Notify(L.T("Windows did not let Tidyshelf use the Windows key. Click Start on the dock instead."));
    });

    private void StopMakeover()
    {
        if (_dock == null) return;
        var question = _question;
        _question = null;
        question?.Close();
        _keys?.Dispose();
        _startMenu?.Close();
        _dock.Close();
        (_keys, _startMenu, _dock) = (null, null, null);
        if (!_down) ShowAgain();
        // Shown even when the restore command was quicker and there is nothing left to restore.
        WindowsBar.Show();
        WindowsBar.Restore();
    }

    /// <summary>The space for boxes and widgets changed with the bar, so they are placed again once Windows is done.</summary>
    private void ShowAgain()
    {
        var before = Tidyshelf.App.Boxes.BoxManager.ResolutionKey;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) => { timer.Stop(); if (_down || before == Tidyshelf.App.Boxes.BoxManager.ResolutionKey) return; Boxes.ShowPage(); ShowWidgets(); };
        timer.Start();
    }

    /// <param name="replaces">False only for the self-check, which must not touch the Windows taskbar.</param>
    public void ShowDock(bool replaces)
    {
        _dock = new DockWindow(this, replaces);
        _dock.Show();
        _startMenu = new StartMenu(this);
    }

    public void ToggleStart()
    {
        if (_dock == null || _startMenu == null) return;
        if (_startMenu.IsVisible) _startMenu.Hide();
        else _startMenu.Open(_dock.Edge);
    }

    public void HideStart() => _startMenu?.Hide();

    /// <summary>In full-screen apps and games the Windows key keeps its usual meaning.</summary>
    public void WatchKeys(bool on) { if (_keys != null) _keys.Paused = !on; }

    public void TogglePin(List<string> pins, AppEntry app)
    {
        if (pins.RemoveAll(p => p.Equals(app.Id, StringComparison.OrdinalIgnoreCase)) == 0) pins.Add(app.Id);
        Boxes.Changed();
        _dock?.Refresh();
    }
}
