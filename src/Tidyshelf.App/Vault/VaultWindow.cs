using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using Tidyshelf.Core.Vaults;
using Store = Tidyshelf.Core.Vaults.Vault;

namespace Tidyshelf.App.Vaults;

/// <summary>The private box. It locks when idle, when Windows locks, when closed and on quit.</summary>
internal sealed class VaultWindow : Window
{
    [StructLayout(LayoutKind.Sequential)] private struct LastInput { public int Size; public uint Time; }
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput info);

    private readonly Store _vault = new(Path.Combine(App.DataFolder, "private"));
    private readonly DispatcherTimer _idle = new() { Interval = TimeSpan.FromSeconds(15) };

    public VaultWindow()
    {
        Ui.Themed(this);
        Title = L.T("Private box");
        Width = 560;
        Height = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _idle.Tick += (_, _) =>
        {
            var info = new LastInput { Size = Marshal.SizeOf<LastInput>() };
            if (GetLastInputInfo(ref info) && (uint)Environment.TickCount - info.Time > 5 * 60 * 1000) Close();
        };
        _idle.Start();
        SystemEvents.SessionSwitch += OnSession;
        Closed += (_, _) =>
        {
            _idle.Stop();
            SystemEvents.SessionSwitch -= OnSession;
            _vault.Lock();
        };
        Render();
    }

    private void OnSession(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) Dispatcher.BeginInvoke(Close);
    }

    private void Render()
    {
        if (!_vault.Exists) Content = Setup();
        else if (!_vault.IsUnlocked) Content = Locked();
        else Content = Unlocked();
    }

    private static string? NewPassword()
    {
        var first = Ui.Prompt(L.T("Choose a password (at least 8 characters)"), password: true);
        if (first == null) return null;
        if (first.Length < 8) { Ui.Error(L.T("The password is too short.")); return null; }
        if (Ui.Prompt(L.T("Type the password again"), password: true) == first) return first;
        Ui.Error(L.T("The passwords do not match."));
        return null;
    }

    private UIElement Setup() => Ui.Stack(
        Ui.Text(L.T("The private box keeps files encrypted and protected by a password.")),
        Ui.Text(L.T("If you lose both the password and the recovery key, the files are lost. Nobody can recover them.")),
        Ui.Button(L.T("Create private box"), () =>
        {
            if (NewPassword() is not { } password) return;
            var recovery = Store.Create(Path.Combine(App.DataFolder, "private"), password);
            ShowRecovery(recovery);
            _vault.Unlock(password);
            Render();
        }));

    private void ShowRecovery(string recovery)
    {
        var window = new Window { Title = L.T("Recovery key"), Owner = this, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var key = new TextBox { Text = recovery, IsReadOnly = true, FontSize = 18, Width = 340 };
        var saved = new CheckBox { Content = L.T("I have written the recovery key down"), Margin = new Thickness(0, 8, 0, 8) };
        var done = new Button { Content = L.T("Done"), IsEnabled = false, Width = 90 };
        saved.Click += (_, _) => done.IsEnabled = saved.IsChecked == true;
        done.Click += (_, _) => window.Close();
        window.Content = Ui.Stack(Ui.Text(L.T("This key opens the private box if you forget the password. It is shown only now.")), key, saved, done);
        window.ShowDialog();
    }

    private UIElement Locked()
    {
        var password = new PasswordBox { Width = 280, HorizontalAlignment = HorizontalAlignment.Left };
        var unlock = Ui.Button(L.T("Unlock"), () =>
        {
            if (_vault.Unlock(password.Password)) Render();
            else Ui.Error(L.T("Wrong password."));
        });
        unlock.IsDefault = true;
        return Ui.Stack(Ui.Text(L.T("Password")), password, unlock,
            Ui.Button(L.T("Use the recovery key"), () =>
            {
                if (Ui.Prompt(L.T("Recovery key")) is not { } key) return;
                if (!_vault.UnlockWithRecovery(key)) { Ui.Error(L.T("Wrong recovery key.")); return; }
                if (NewPassword() is { } changed) _vault.ChangePassword(changed);
                Render();
            }));
    }

    private UIElement Unlocked()
    {
        var list = new ListBox { Height = 280, DisplayMemberPath = nameof(VaultEntry.Name), ItemsSource = _vault.Entries };
        VaultEntry? Selected() => list.SelectedItem as VaultEntry;

        bool Export(VaultEntry entry)
        {
            var dialog = new SaveFileDialog { FileName = entry.Name, OverwritePrompt = false };
            if (dialog.ShowDialog(this) != true) return false;
            _vault.Export(entry.Id, dialog.FileName);
            return true;
        }

        return Ui.Stack(
            list,
            Ui.Row(
                Ui.Button(L.T("Add files"), () =>
                {
                    var dialog = new OpenFileDialog { Multiselect = true };
                    if (dialog.ShowDialog(this) != true) return;
                    if (!Ui.Confirm(L.F("Move {0} file(s) into the private box? The originals are deleted after an encrypted copy is checked. Deleting does not securely erase the disk.", dialog.FileNames.Length))) return;
                    try { foreach (var file in dialog.FileNames) _vault.AddFile(file); }
                    finally { Render(); }
                }),
                Ui.Button(L.T("Save a copy"), () => { if (Selected() is { } entry) Export(entry); }),
                Ui.Button(L.T("Move out"), () => { if (Selected() is { } entry && Export(entry)) { _vault.Remove(entry.Id); Render(); } })),
            Ui.Row(
                Ui.Button(L.T("Change password"), () => { if (NewPassword() is { } changed) _vault.ChangePassword(changed); }),
                Ui.Button(L.T("Lock"), () => { _vault.Lock(); Render(); })));
    }
}
