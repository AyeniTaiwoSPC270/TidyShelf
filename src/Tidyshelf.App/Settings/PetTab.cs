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
        var key = new System.Windows.Controls.PasswordBox { Width = 240 };
        var photo = new List<UIElement>
        {
            Ui.Hint(L.T("Needs an image service of your own.")),
            Ui.Field(L.T("Image service address"), Options.ImageBaseUrl, v => { Options.ImageBaseUrl = v.Trim(); Apply(); Reload(); }),
            Ui.Field(L.T("Image model name"), Options.ImageModel, v => { Options.ImageModel = v.Trim(); Apply(); Reload(); }),
            Ui.Line(KeyStore.Read("image") != null ? L.T("An image service key is saved.") : L.T("No image service key saved."), key),
            Ui.Row(
                Ui.Button(L.T("Save key"), () => { if (key.Password.Length > 0) { KeyStore.Write("image", key.Password.Trim()); Reload(); } }),
                Ui.Button(L.T("Delete key"), () => { KeyStore.Write("image", ""); Reload(); })),
        };
        // Offered only once an image-capable service has been set up.
        if (Options.ImageBaseUrl.Length > 0 && Options.ImageModel.Length > 0)
        {
            photo.Add(Ui.Primary(L.T("Make my pet from a photo"), () => _ = MakePet()));
            photo.Add(Ui.Hint(L.F("The photo is uploaded to {0}, with the key above.", Options.ImageBaseUrl)));
        }
        if (Options.PetPicture != null)
            photo.Add(Ui.Button(L.T("Use the original pet"), () => { Options.PetPicture = null; Apply(); _host.ShowPet(); Reload(); }));
        return Ui.Stack(
            Ui.Section(L.T("Desktop pet"),
                Ui.Switch(L.T("Show the desktop pet"), Options.PetEnabled, v => { Options.PetEnabled = v; Apply(); _host.ShowPet(); }),
                Ui.Field(L.T("Personality"), Options.PetPersonality, v => { Options.PetPersonality = v; Apply(); }),
                Ui.Hint(L.T("Chat uses the service and key from the AI tools page."))),
            Ui.Section(L.T("A pet made from your photo"), [.. photo]));
    }

    private async Task MakePet()
    {
        var dialog = new OpenFileDialog { Filter = L.T("Photos") + "|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog() != true) return;
        if (!Ui.Confirm(L.F("Upload this photo to {0}?", Options.ImageBaseUrl))) return;
        try
        {
            var picture = await PetImages.FromPhoto(AiWindow.Http, new AiConfig(Options.ImageBaseUrl, Options.ImageModel), KeyStore.Read("image"), dialog.FileName, CancellationToken.None);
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
