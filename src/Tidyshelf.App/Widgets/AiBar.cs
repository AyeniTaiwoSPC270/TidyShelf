using System.Windows;

namespace Tidyshelf.App.Widgets;

internal sealed class AiBarWidget(Action open) : Widget("ai", L.T("AI bar"))
{
    public override Size DefaultSize => new(280, 90);

    public override void Start() => View.Content = Ui.Button(L.T("Ask, translate, write or summarise"), open);
}
