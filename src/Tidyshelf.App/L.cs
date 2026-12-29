using System.Globalization;
using System.Resources;

namespace Tidyshelf.App;

/// <summary>Interface text. The English wording is the resource key.</summary>
public static class L
{
    private static readonly ResourceManager Resources = new("Tidyshelf.App.Resources.Strings", typeof(L).Assembly);

    public static string T(string text)
    {
        try { return Resources.GetString(text, CultureInfo.CurrentUICulture) ?? text; }
        catch (MissingManifestResourceException) { return text; }
    }

    public static string F(string text, params object[] args) => string.Format(CultureInfo.CurrentCulture, T(text), args);
}
