using Forms = System.Windows.Forms;

namespace Tidyshelf.App.Tray;

internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    /// <param name="build">Fills the menu each time it opens, so it always shows the current state.</param>
    public TrayIcon(Action<Forms.ToolStripItemCollection> build, Action open)
    {
        Forms.ToolStripManager.Renderer = new GlassMenu();
        var menu = new Forms.ContextMenuStrip { Font = new System.Drawing.Font("Segoe UI", 10) };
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

    /// <summary>The night colours of the rest of the app, for the menu Windows draws by the clock.</summary>
    private sealed class GlassMenu() : Forms.ToolStripProfessionalRenderer(new Colours())
    {
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = System.Drawing.Color.White;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = System.Drawing.Color.White;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(143, 211, 255), 2);
            e.Graphics.DrawLines(pen, [new(r.Left + r.Width / 5, r.Top + r.Height / 2), new(r.Left + r.Width * 2 / 5, r.Bottom - r.Height / 4), new(r.Right - r.Width / 5, r.Top + r.Height / 4)]);
        }

        private sealed class Colours : Forms.ProfessionalColorTable
        {
            private static readonly System.Drawing.Color Back = System.Drawing.Color.FromArgb(24, 28, 66), Lit = System.Drawing.Color.FromArgb(58, 72, 140), Line = System.Drawing.Color.FromArgb(78, 88, 140);
            public override System.Drawing.Color ToolStripDropDownBackground => Back;
            public override System.Drawing.Color ImageMarginGradientBegin => Back;
            public override System.Drawing.Color ImageMarginGradientMiddle => Back;
            public override System.Drawing.Color ImageMarginGradientEnd => Back;
            public override System.Drawing.Color MenuItemSelected => Lit;
            public override System.Drawing.Color MenuItemSelectedGradientBegin => Lit;
            public override System.Drawing.Color MenuItemSelectedGradientEnd => Lit;
            public override System.Drawing.Color MenuItemBorder => Lit;
            public override System.Drawing.Color MenuBorder => Line;
            public override System.Drawing.Color SeparatorDark => Line;
            public override System.Drawing.Color SeparatorLight => Back;
        }
    }
}
