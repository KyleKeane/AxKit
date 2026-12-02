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
}
