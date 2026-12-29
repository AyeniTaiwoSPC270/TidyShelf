namespace Tidyshelf.Core.Extras;

public static class DataLocation
{
    public const string Flag = "portable.flag";

    public static string Choose(string appFolder, string appData) =>
        File.Exists(Path.Combine(appFolder, Flag)) ? Path.Combine(appFolder, "data") : Path.Combine(appData, "Tidyshelf");
}
