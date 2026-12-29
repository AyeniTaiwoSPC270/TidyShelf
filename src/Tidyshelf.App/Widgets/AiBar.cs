using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidyshelf.Core.Ai;

namespace Tidyshelf.App.Widgets;

/// <summary>Opens the AI window with the text filled in. Nothing is sent from here.</summary>
internal sealed class AiBarWidget(Action<AiMode?, string?> open) : Widget("ai", L.T("AI bar"))
{
    public override Size DefaultSize => new(330, 120);

    public override void Start()
    {
        var input = new TextBox { FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
        input.SetResourceReference(FrameworkElement.StyleProperty, "PlainText");
        System.Windows.Automation.AutomationProperties.SetName(input, L.T("Chat with AI"));
        var hint = new TextBlock { Text = L.T("Chat with AI"), Opacity = 0.7, FontSize = 13, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0) };
        input.TextChanged += (_, _) => hint.Visibility = input.Text.Length > 0 ? Visibility.Hidden : Visibility.Visible;

        void Go(AiMode mode) { open(mode, input.Text.Trim()); input.Clear(); }
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Go(AiMode.Chat); };

        var send = Ui.IconButton(Icons.Right, L.T("Open chat"), () => Go(AiMode.Chat), 28, 14, bare: true);
        DockPanel.SetDock(send, Dock.Right);
        var line = new DockPanel { Children = { send, new Grid { Children = { hint, input } } } };

        var tools = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (icon, name, mode) in new[] { (Icons.Chat, L.T("Chat"), AiMode.Chat), (Icons.Translate, L.T("Translate"), AiMode.Translate), (Icons.Pen, L.T("Writing help"), AiMode.Write), (Icons.List, L.T("Summarise"), AiMode.Summarise) })
        {
            var tool = Ui.IconButton(icon, name, () => Go(mode), 36, 18, bare: true);
            tool.Margin = new Thickness(0, 0, 8, 0);
            tools.Children.Add(tool);
        }
        View.Content = Ui.Stack(tools, new Border
        {
            Child = line, Height = 36, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(12, 0, 4, 0), CornerRadius = new CornerRadius(18),
            Background = new SolidColorBrush(Color.FromArgb(0x4A, 5, 7, 26)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x50, 255, 255, 255)), BorderThickness = new Thickness(1),
        });
    }
}
