using System.Windows;
using System.Windows.Threading;

namespace Tidyshelf.App.Makeover;

/// <summary>Like changing the screen resolution: no answer means going back.</summary>
internal sealed class KeepDialog : GlassWindow
{
    public bool Keep { get; private set; }

    public KeepDialog() : base("Tidyshelf")
    {
        (Width, SizeToContent, Topmost, ShowInTaskbar) = (470, SizeToContent.Height, true, false);
        var left = 45;
        var count = Ui.Hint("");
        var keep = Ui.Primary(L.T("It works, keep it"), () => { Keep = true; Close(); });
        var back = Ui.Button(L.T("Go back"), Close);
        var body = Ui.Stack(
            Ui.Text(L.T("Your new dock and Start menu are on. Try them: press the Windows key, click an app on the dock, click the clock.")),
            count, Ui.Wrap(keep, back));
        body.Margin = new Thickness(22, 4, 22, 22);
        Body = body;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        void Say() => count.Text = L.F("Without an answer, the Windows taskbar comes back in {0} seconds.", left);
        timer.Tick += (_, _) => { left--; Say(); if (left <= 0) Close(); };
        Loaded += (_, _) => timer.Start();
        Closed += (_, _) => timer.Stop();
        Say();
    }
}
