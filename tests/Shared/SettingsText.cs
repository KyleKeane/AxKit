using System.Text.Json.Nodes;

namespace AxKit.TestShared;

/// <summary>
/// A settings file changed as another program or a hand would change it (docs/axKit/SPEC.md AX-5.6): the JSON read,
/// changed and written back.
/// </summary>
internal static class SettingsText
{
    /// <summary>Changes the file's JSON object in place.</summary>
    public static void Change(string path, Action<JsonObject> change)
    {
        var whole = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        change(whole);
        File.WriteAllText(path, whole.ToJsonString());
    }

    /// <summary>
    /// A file set up from a settings object, every member of it, in the bundle's JSON (the folder made too): a file
    /// as another version or a hand left it. A window writes only what a change touched (<c>SettingsFile.Change</c>).
    /// </summary>
    public static void Write(string path, object settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(settings, settings.GetType(), AxKit.Core.SettingsFile.JsonOptions));
    }
}
