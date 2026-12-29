using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.App.SettingsUi;

namespace Tidyshelf.App;

/// <summary>The window you get when you open Tidyshelf from the Start menu or its tray icon.</summary>
internal sealed class HomeWindow : Window
{
    public HomeWindow(AppHost host)
    {
        Title = "Tidyshelf";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Ui.Themed(this);

        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/logo.png")), Width = 72, Height = 72 };
        var name = new TextBlock { Text = "Tidyshelf", FontSize = 28, FontWeight = FontWeights.SemiBold };
        var line = new TextBlock { Text = L.T("Your desktop, put away."), Opacity = 0.75 };
        var title = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(name);
        title.Children.Add(line);
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(logo);
        head.Children.Add(title);

        var actions = new WrapPanel { Margin = new Thickness(0, 20, 0, 12) };
        void Action(string text, Action click)
        {
            var button = Ui.Button(text, click);
            (button.Width, button.Height, button.Margin) = (150, 52, new Thickness(0, 0, 8, 8));
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            actions.Children.Add(button);
        }
        Action(L.T("New box"), () => host.Run("new-box"));
        Action(L.T("Folder portal"), host.Boxes.CreatePortal);
        Action(L.T("Show or hide boxes"), () => host.Boxes.SetQuickHidden(!host.Boxes.QuickHidden));
        Action(L.T("Search"), host.ShowSearch);
        Action(L.T("Settings"), () => new SettingsWindow(host).Show());
        Action(L.T("Quit Tidyshelf"), () => Application.Current.Shutdown());

        var hint = Ui.Text(L.T("Closing this window keeps Tidyshelf running. Find it again by its icon near the clock."));
        hint.Opacity = 0.75;

        var page = new StackPanel { Margin = new Thickness(24) };
        page.Children.Add(head);
        page.Children.Add(actions);
        page.Children.Add(hint);
        Content = page;
    }
}
