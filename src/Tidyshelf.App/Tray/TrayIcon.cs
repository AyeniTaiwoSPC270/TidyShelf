using Forms = System.Windows.Forms;

namespace Tidyshelf.App.Tray;

internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    /// <param name="build">Fills the menu each time it opens, so it always shows the current state.</param>
    public TrayIcon(Action<Forms.ToolStripItemCollection> build, Action open)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Tidyshelf");
        menu.Opening += (_, e) =>
        {
            menu.Items.Clear();
            build(menu.Items);
            e.Cancel = false;
        };
        _icon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application,
            Text = "Tidyshelf",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => open();
    }

    public static Forms.ToolStripMenuItem Add(Forms.ToolStripItemCollection items, string text, Action click, bool check = false)
    {
        var entry = new Forms.ToolStripMenuItem(text) { Checked = check };
        entry.Click += (_, _) => Ui.Safe(click);
        items.Add(entry);
        return entry;
    }

    public void Notify(string message) => _icon.ShowBalloonTip(5000, "Tidyshelf", message, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
