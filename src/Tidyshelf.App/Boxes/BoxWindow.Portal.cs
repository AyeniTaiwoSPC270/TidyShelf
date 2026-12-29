using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic.FileIO;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Portals;

namespace Tidyshelf.App.Boxes;

/// <summary>Folder portals. These are the only places where Tidyshelf copies, moves or deletes, and only on request.</summary>
internal partial class BoxWindow
{
    private PortalModel? _portal;
    private FileSystemWatcher? _portalWatcher;

    private PortalModel Portal()
    {
        if (_portal != null && ItemRef.PathComparer.Equals(_portal.Root, Path.TrimEndingDirectorySeparator(_active.PortalPath!))) return _portal;
        _portal = new PortalModel(_active.PortalPath!);
        Watch();
        return _portal;
    }

    private void Watch()
    {
        _portalWatcher?.Dispose();
        _portalWatcher = null;
        if (_portal == null || !Directory.Exists(_portal.Current)) return;
        var watcher = new FileSystemWatcher(_portal.Current) { EnableRaisingEvents = true };
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => { timer.Stop(); if (_active.PortalPath != null) RenderItems(); };
        void Changed() => Dispatcher.BeginInvoke(() => { timer.Stop(); timer.Start(); });
        watcher.Created += (_, _) => Changed();
        watcher.Deleted += (_, _) => Changed();
        watcher.Renamed += (_, _) => Changed();
        _portalWatcher = watcher;
        Closed += (_, _) => watcher.Dispose();
    }

    private void RenderPortal()
    {
        var portal = Portal();
        if (!portal.Available)
        {
            _items.Children.Add(Label(L.T("This folder is not available."), 12));
            return;
        }
        if (!ItemRef.PathComparer.Equals(portal.Current, portal.Root))
        {
            var up = new TextBlock { Text = "⬆ " + L.T("Back"), Foreground = System.Windows.Media.Brushes.White, Cursor = Cursors.Hand, Margin = new Thickness(6) };
            up.MouseLeftButtonUp += (_, _) => { portal.Up(); Watch(); RenderItems(); };
            _items.Children.Add(up);
        }
        foreach (var entry in portal.Entries.Take(500)) _items.Children.Add(PortalTile(entry));
    }

    private FrameworkElement PortalTile(ItemRef entry)
    {
        var image = new Image { Width = 32, Height = 32, Source = ShellIcons.Get(entry, Style_.ShortcutArrows, false) };
        var name = Label(PathText.DisplayName(entry.Path), 12);
        name.TextWrapping = TextWrapping.Wrap;
        name.TextAlignment = TextAlignment.Center;
        name.MaxHeight = 34;
        var tile = new StackPanel { Background = System.Windows.Media.Brushes.Transparent };
        tile.Children.Add(Decorate(image));
        tile.Children.Add(name);
        tile.ToolTip = Preview(entry);

        void Activate()
        {
            if (entry.Kind == ItemKind.Folder) { if (Portal().Enter(entry.Path)) { Watch(); RenderItems(); } }
            else Ui.Safe(() => Interop.Shell.Open(entry.Path));
        }

        Point? down = null;
        tile.MouseLeftButtonDown += (_, e) =>
        {
            down = e.GetPosition(this);
            if (e.ClickCount == 2 && !SingleClick) Activate();
        };
        tile.MouseLeftButtonUp += (_, _) => { if (down != null && SingleClick) Activate(); down = null; };
        tile.MouseMove += (_, e) =>
        {
            if (down is not { } start || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - start).Length < 6) return;
            down = null;
            // A normal file drag: Explorer decides between copy and move, as it always does.
            DragDrop.DoDragDrop(tile, new DataObject(DataFormats.FileDrop, new[] { entry.Path }),
                DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
        };
        tile.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            var menu = new ContextMenu { PlacementTarget = tile };
            AddEntry(menu.Items, L.T("Open"), Activate);
            AddEntry(menu.Items, L.T("Move to Recycle Bin"), () => Recycle(entry));
            menu.IsOpen = true;
        };
        return tile;
    }

    private static object Preview(ItemRef entry)
    {
        if (PathText.Extension(entry.Path) is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif")) return entry.Path;
        try
        {
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 240;
            bitmap.UriSource = new Uri(entry.Path);
            bitmap.EndInit();
            return new Image { Source = bitmap, MaxWidth = 240 };
        }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException) { return entry.Path; }
    }

    private void Recycle(ItemRef entry)
    {
        var drive = new DriveInfo(Path.GetPathRoot(entry.Path)!);
        // Removable and network drives have no Recycle Bin: deleting there would be permanent.
        if (drive.DriveType != DriveType.Fixed) { Ui.Error(L.T("This drive has no Recycle Bin, so Tidyshelf will not delete from it.")); return; }
        if (!Ui.Confirm(L.F("Move \"{0}\" to the Recycle Bin?", Path.GetFileName(entry.Path)))) return;
        try
        {
            if (entry.Kind == ItemKind.Folder) FileSystem.DeleteDirectory(entry.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
            else FileSystem.DeleteFile(entry.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
        }
        catch (OperationCanceledException) { }
        RenderItems();
    }

    private void OnPortalDrag(DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        var target = Portal().Current;
        if (!Directory.Exists(target) || !paths.All(p => PortalModel.CanDrop(p, target))) return;
        var sameDrive = paths.All(p => string.Equals(Path.GetPathRoot(p), Path.GetPathRoot(target), StringComparison.OrdinalIgnoreCase));
        var kind = PortalModel.DropKindFor(sameDrive, e.KeyStates.HasFlag(DragDropKeyStates.ControlKey), e.KeyStates.HasFlag(DragDropKeyStates.ShiftKey));
        var wanted = kind == DropKind.Move ? DragDropEffects.Move : DragDropEffects.Copy;
        e.Effects = e.AllowedEffects.HasFlag(wanted) ? wanted : e.AllowedEffects & DragDropEffects.Copy;
    }

    private void OnPortalDrop(DragEventArgs e)
    {
        OnPortalDrag(e);
        if (e.Effects == DragDropEffects.None) return;
        var move = e.Effects == DragDropEffects.Move;
        var target = Portal().Current;
        // The transfer is done here, so the source must not also delete anything.
        e.Effects = DragDropEffects.Copy;
        foreach (var source in (string[])e.Data.GetData(DataFormats.FileDrop))
        {
            var destination = Path.Combine(target, Path.GetFileName(Path.TrimEndingDirectorySeparator(source)));
            try
            {
                Ui.Safe(() =>
                {
                    if (Directory.Exists(source))
                    {
                        if (move) FileSystem.MoveDirectory(source, destination, UIOption.AllDialogs);
                        else FileSystem.CopyDirectory(source, destination, UIOption.AllDialogs);
                    }
                    else if (move) FileSystem.MoveFile(source, destination, UIOption.AllDialogs);
                    else FileSystem.CopyFile(source, destination, UIOption.AllDialogs);
                });
            }
            catch (OperationCanceledException) { break; }
        }
        RenderItems();
    }
}
