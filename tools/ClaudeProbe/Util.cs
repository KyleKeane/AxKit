using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Probe;

internal static class Json
{
    public static readonly JsonSerializerOptions Line = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static readonly JsonSerializerOptions Pretty = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true };
    public static readonly JsonDocumentOptions Lenient = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static string? Str(JsonObject? o, string name) => o?[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    public static int Int(JsonObject? o, string name, int fallback) =>
        o?[name] is JsonValue value && value.TryGetValue<double>(out var number) ? (int)number : fallback;

    public static double? Num(JsonObject? o, string name) =>
        o?[name] is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;

    public static bool Bool(JsonObject? o, string name, bool fallback) =>
        o?[name] is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : fallback;

    /// <summary>A line of a .jsonl file as an object, or null when it is no JSON object.</summary>
    public static JsonObject? TryObject(string text)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static IEnumerable<JsonObject> ReadLines(string path)
    {
        if (!File.Exists(path))
        {
            yield break;
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && TryObject(line) is { } record)
            {
                yield return record;
            }
        }
    }
}

/// <summary>
/// Everything the probe prints goes through here: the user's profile folder becomes %USERPROFILE% in every spelling
/// (plain, with doubled backslashes as in JSON, with forward slashes, as Git Bash writes it, and as Claude Code names a
/// project folder, every other character a hyphen), e-mail addresses become &lt;email&gt;, the account name &lt;name&gt;.
/// </summary>
internal static class Redactor
{
    private static readonly List<(Regex Pattern, string With)> Rules = Build();

    public static string Redact(string text)
    {
        foreach (var (pattern, with) in Rules)
        {
            text = pattern.Replace(text, with);
        }

        return text;
    }

    public static void Out(string text) => Console.Out.WriteLine(Redact(text));

    public static void Err(string text) => Console.Error.WriteLine(Redact(text));

    private static List<(Regex, string)> Build()
    {
        var rules = new List<(Regex, string)>();
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
        if (profile.Length > 3)
        {
            var variants = new List<string>
            {
                profile.Replace("\\", "\\\\"),
                profile,
                profile.Replace('\\', '/'),
                Regex.Replace(profile, "[^A-Za-z0-9]", "-"),
            };
            if (profile.Length > 2 && profile[1] == ':')
            {
                variants.Add("/" + char.ToLowerInvariant(profile[0]) + profile[2..].Replace('\\', '/'));
            }

            foreach (var variant in variants)
            {
                rules.Add((new Regex(Regex.Escape(variant), RegexOptions.IgnoreCase), "%USERPROFILE%"));
            }
        }

        rules.Add((new Regex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.NonBacktracking), "<email>"));
        var name = Environment.UserName;
        if (name.Length >= 3 && !name.Equals("user", StringComparison.OrdinalIgnoreCase) && !name.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            rules.Add((new Regex($@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase), "<name>"));
        }

        return rules;
    }
}
