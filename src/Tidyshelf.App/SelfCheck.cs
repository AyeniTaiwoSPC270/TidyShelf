using System.Text;
using System.Windows;
using System.Windows.Threading;
using Tidyshelf.App.SettingsUi;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Snapshots;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.App;

/// <summary>
/// Run with <c>--self-check</c>. It catches screens that fail to open. It cannot tell whether
/// they look or behave right: that is what docs/PC-CHECKS.md is for.
/// </summary>
internal static class SelfCheck
{
    public static async Task Run(Application app, string reportPath)
    {
        var report = new StringBuilder($"Tidyshelf self-check, {DateTime.Now:s}, {Environment.OSVersion}\n");
        var failures = 0;
        app.DispatcherUnhandledException += (_, e) =>
        {
            failures++;
            report.AppendLine($"FAIL (while drawing): {e.Exception}");
            e.Handled = true;
        };

        Ui.ErrorSink = message => report.AppendLine("note (error message shown): " + message);

        async Task Step(string name, Action action)
        {
            try
            {
                action();
                // Let windows lay out and draw before judging.
                await app.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                await Task.Delay(300);
                report.AppendLine("ok   " + name);
            }
            catch (Exception e)
            {
                // Everything is caught on purpose: the report is the point.
                failures++;
                report.AppendLine($"FAIL {name}: {e}");
            }
            File.WriteAllText(reportPath, report.ToString());
        }

        AppHost? host = null;
        var sample = Path.Combine(App.DataFolder, "sample");
        await Step("start", () =>
        {
            Directory.CreateDirectory(sample);
            File.WriteAllText(Path.Combine(sample, "notes.txt"), "x");
            var state = AppState.CreateDefault();
            var files = new Box { Title = "Files", Items = [new ItemRef(Path.Combine(sample, "notes.txt"), ItemKind.File), new ItemRef(Path.Combine(sample, "gone.pdf"), ItemKind.File)] };
            var tab = new Box { Title = "Tab", TabGroup = Guid.NewGuid() };
            var other = new Box { Title = "Other tab", TabGroup = tab.TabGroup };
            var portal = new Box { Title = "Portal", PortalPath = sample };
            state.Layout.Pages[0].Boxes.AddRange([files, tab, other, portal]);
            var x = 40;
            var key = Boxes.BoxManager.ResolutionKey;
            foreach (var box in new[] { files, tab, portal })
            {
                box.BoundsByResolution[key] = new Core.Model.Rect(x, 60, 300, 200);
                x += 320;
            }
            other.BoundsByResolution[key] = tab.BoundsByResolution[key];
            new Store(App.DataFolder).Save(state);
            host = new AppHost(new Store(App.DataFolder));
        });

        if (host != null)
        {
            var boxes = host.Boxes;
            await Step("roll up and out", () => { boxes.SetAllRolledUp(true); boxes.SetAllRolledUp(false); });
            await Step("hide and show", () => { boxes.SetQuickHidden(true); boxes.SetQuickHidden(false); });
            await Step("appearance options", () =>
            {
                var style = boxes.Settings.Style;
                (style.Glass, style.FadeWhenAway, style.Titles, style.Icons) = (true, true, TitleMode.Hover, IconStyle.Circle);
                boxes.Refresh();
            });
            await Step("pages", () => { boxes.AddPage(); boxes.NextPage(); });
            await Step("snapshot and restore", () =>
            {
                host.TakeSnapshot("check", SnapshotType.Manual);
                host.RestoreSnapshot(host.Snapshots.List().First(s => s.Name == "check").Id);
            });
            foreach (var widget in host.Widgets.Select(w => w.Id).ToList())
                await Step("widget " + widget, () => host.SetWidget(widget, true));

            SettingsWindow? settings = null;
            await Step("settings window", () => { settings = new SettingsWindow(host); settings.Show(); });
            var index = 0;
            foreach (var title in settings?.Tabs.ToList() ?? [])
            {
                var tab = index++;
                await Step("settings tab " + title, () => settings!.Show(tab));
            }
            await Step("close settings", () => settings?.Close());

            await Step("main window", host.ShowHome);
            await Step("search", host.ShowSearch);
            await Step("start launcher", host.ShowStart);
            await Step("private box", host.ShowPrivateBox);
            await Step("AI tools", host.ShowAi);
            await Step("pet", () => { boxes.Settings.PetEnabled = true; host.ShowPet(); });
            await Step("quit", host.Shutdown);
        }

        report.AppendLine(failures == 0 ? "RESULT: every screen opened" : $"RESULT: {failures} failure(s)");
        File.WriteAllText(reportPath, report.ToString());
        app.Shutdown(failures == 0 ? 0 : 1);
    }
}
