using System.Windows;
using System.Windows.Controls;
using Tidyshelf.App.Ai;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement AiTab()
    {
        var key = new PasswordBox { Width = 280 };
        var has = KeyStore.Read("ai") != null;
        return Ui.Stack(
            Ui.Section(L.T("AI tools"),
                Ui.Text(L.T("Chat, translate, get writing help or summarise. Text leaves your PC only when you press Send.")),
                Ui.Primary(L.T("Open AI tools"), () => _host.ShowAi())),
            Ui.Section(L.T("Your service"),
                Ui.Text(L.T("Use your own account with any OpenAI-compatible service. Its charges are yours.")),
                Ui.Field(L.T("Service address"), Options.AiBaseUrl, v => { Options.AiBaseUrl = v.Trim(); Apply(); }),
                Ui.Field(L.T("Model name"), Options.AiModel, v => { Options.AiModel = v.Trim(); Apply(); }),
                Ui.Line(has ? L.T("An API key is saved.") : L.T("No API key saved."), key, L.T("The key is encrypted for your Windows account and is never put in the settings file.")),
                Ui.Row(
                    Ui.Button(L.T("Save key"), () => { if (key.Password.Length > 0) { KeyStore.Write("ai", key.Password.Trim()); Reload(); } }),
                    Ui.Button(L.T("Delete key"), () => { KeyStore.Write("ai", ""); Reload(); }))));
    }
}
