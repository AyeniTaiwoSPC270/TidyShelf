using System.Windows;
using Microsoft.Win32;
using Tidyshelf.App.Ai;
using Tidyshelf.Core.Ai;
using Tidyshelf.Core.Pet;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement PetTab()
    {
        var panel = Ui.Stack(
            Ui.Check(L.T("Show the desktop pet"), Options.PetEnabled, v => { Options.PetEnabled = v; Apply(); _host.ShowPet(); }),
            Ui.Field(L.T("Personality"), Options.PetPersonality, v => { Options.PetPersonality = v; Apply(); }),
            Ui.Text(L.T("Chat uses the service and key from the AI tab.")),
            Ui.Heading(L.T("A pet made from your photo (needs an image service)")),
            Ui.Field(L.T("Image service address"), Options.ImageBaseUrl, v => { Options.ImageBaseUrl = v.Trim(); Apply(); Reload(); }),
            Ui.Field(L.T("Image model name"), Options.ImageModel, v => { Options.ImageModel = v.Trim(); Apply(); Reload(); }));

        // Offered only once an image-capable service has been set up.
        if (Options.ImageBaseUrl.Length > 0 && Options.ImageModel.Length > 0)
        {
            panel.Children.Add(Ui.Button(L.T("Make my pet from a photo"), () => _ = MakePet()));
            panel.Children.Add(Ui.Text(L.F("The photo is uploaded to {0}. The AI key from the AI tab is sent with it.", Options.ImageBaseUrl)));
        }
        if (Options.PetPicture != null)
            panel.Children.Add(Ui.Button(L.T("Use the original pet"), () => { Options.PetPicture = null; Apply(); _host.ShowPet(); Reload(); }));
        return panel;
    }

    private async Task MakePet()
    {
        var dialog = new OpenFileDialog { Filter = L.T("Photos") + "|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog() != true) return;
        if (!Ui.Confirm(L.F("Upload this photo to {0}?", Options.ImageBaseUrl))) return;
        try
        {
            var picture = await PetImages.FromPhoto(AiWindow.Http, new AiConfig(Options.ImageBaseUrl, Options.ImageModel), KeyStore.Read("ai"), dialog.FileName, CancellationToken.None);
            Directory.CreateDirectory(App.DataFolder);
            var file = Path.Combine(App.DataFolder, $"pet-{DateTime.Now:yyyyMMddHHmmss}.png");
            File.WriteAllBytes(file, picture);
            Options.PetPicture = file;
            Options.PetEnabled = true;
            Apply();
            _host.ShowPet();
            Reload();
        }
        catch (AiException e) { Ui.Error(L.T(e.Message)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException) { Ui.Error(e.Message); }
    }
}
