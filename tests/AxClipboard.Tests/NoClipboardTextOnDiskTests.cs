using System.Text;
using System.Text.RegularExpressions;

namespace AxClipboard.Tests;

/// <summary>
/// The statement "axClipboard writes no clipboard text to disk" (PRIVACY.md, axClipboard's entry; docs/axClipboard/SPEC.md CP-3.4 and
/// CP-D5, the maintainer's decision of 2026-12-03 that removed the kept history), held against a later change: whoever
/// prunes this test removes the one check that stands behind those words. Read off the sources of src/AxClipboard and
/// src/AxClipboard.Core:
/// - every call there that writes a file is one of <see cref="Allowed"/>, each with its reason; a new one fails here
///   until it is judged and listed, and a listed one that went fails too, so that the list stays what is there;
/// - every Log call there passes string literals alone, with at most the exception after them, so that no value, a
///   clipboard item least of all, reaches the log through axClipboard's own code.
/// What it cannot see: a write or a log line in the shared code axClipboard runs on (AxKit.Forms' HotkeyForm and AxKitForm,
/// AxKit.Core's Log and SettingsFile, which log the hotkey, a program's name and system messages; this test does not
/// read them), a write through a helper of another name, an exception whose message would hold a copied text, and
/// Windows' own clipboard history and page file.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed class NoClipboardTextOnDiskTests
{
    private static readonly string[] Folders = ["src/AxClipboard", "src/AxClipboard.Core"];

    /// <summary>The calls that write a file, as the statement's check names them.</summary>
    private static readonly Regex Write = new(
        @"\bFile\.(Write\w*|Append\w*|Create\w*|Open\w*|Copy|Move|Replace)\b|\bnew\s+(FileStream|StreamWriter)\b|\bSafeFile\.\w+|\bSettingsFile\.Change\b",
        RegexOptions.CultureInvariant);

    /// <summary>The writes that are there, each with how often and why it holds no clipboard text.</summary>
    private static readonly (string File, string Call, int Count, string Reason)[] Allowed =
    [
        ("src/AxClipboard.Core/ClipSettings.cs", "SettingsFile.Change", 2,
            "the settings file, through the bundle's one writer: Load's removal of the retired members and the window's " +
            "changes of a setting; ClipSettings has no member for a history (The_settings_hold_no_history)"),
    ];

    [Fact]
    public void Every_write_of_a_file_is_one_judged()
    {
        var found = new Dictionary<(string File, string Call), int>();
        foreach (var (file, text) in Sources())
        {
            foreach (Match match in Write.Matches(text))
            {
                var call = Regex.Replace(match.Value, @"\s+", " ");
                found[(file, call)] = found.GetValueOrDefault((file, call)) + 1;
            }
        }

        var allowed = Allowed.ToDictionary(entry => (entry.File, entry.Call), entry => entry.Count);
        var unjudged = found.Where(pair => allowed.GetValueOrDefault(pair.Key) != pair.Value).Select(pair => $"{pair.Key.File}: {pair.Key.Call} x{pair.Value}");
        var gone = allowed.Where(pair => !found.ContainsKey(pair.Key)).Select(pair => $"{pair.Key.File}: {pair.Key.Call} (listed, not there)");
        Assert.True(!unjudged.Any() && !gone.Any(),
            "axClipboard writes no clipboard text to disk (PRIVACY.md, CP-3.4): judge each write and list it with its reason, or take it out: " +
            string.Join("; ", unjudged.Concat(gone)));
    }

    [Fact]
    public void Every_log_call_passes_literals_alone()
    {
        var offending = new List<string>();
        var calls = 0;
        foreach (var (file, text) in Sources())
        {
            foreach (Match match in Regex.Matches(text, @"\bLog\.\w+\("))
            {
                calls++;
                var arguments = Arguments(text, match.Index + match.Length);
                if (!Regex.IsMatch(WithoutPlainLiterals(arguments), @"^\s*(,\s*ex\s*)?$"))
                {
                    offending.Add($"{file}: {match.Value}{arguments})");
                }
            }
        }

        Assert.True(calls > 0, "the Log calls of axClipboard were not found: the reading of the sources is out of date");
        Assert.True(offending.Count == 0,
            "a Log call of axClipboard passes something other than string literals and the exception, which could carry a copied text: " +
            string.Join("; ", offending));
    }

    /// <summary>The C# files of the two folders, bin and obj left out, each without its comment lines.</summary>
    private static IEnumerable<(string File, string Text)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var folder in Folders)
        {
            foreach (var path in Directory.GetFiles(Path.Combine(root, folder.Replace('/', Path.DirectorySeparatorChar)), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
                if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal))
                {
                    continue;
                }

                var lines = File.ReadLines(path).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal));
                yield return (relative, string.Join("\n", lines));
            }
        }
    }

    /// <summary>What stands between a call's opening parenthesis (at <paramref name="start"/>) and its closing one, over lines, parentheses inside string literals passed over.</summary>
    private static string Arguments(string text, int start)
    {
        var depth = 1;
        var inString = false;
        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];
            if (inString)
            {
                if (c == '\\')
                {
                    i++;
                }
                else if (c == '"')
                {
                    inString = false;
                }
            }
            else if (c == '"')
            {
                inString = true;
            }
            else if (c == '(')
            {
                depth++;
            }
            else if (c == ')' && --depth == 0)
            {
                return text[start..i];
            }
        }

        return text[start..];
    }

    /// <summary>The arguments with every plain string literal taken out; an interpolated one (<c>$"</c>) stays, with its dollar sign, so that it never passes.</summary>
    private static string WithoutPlainLiterals(string arguments)
    {
        var kept = new StringBuilder();
        for (var i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == '"' && (i == 0 || arguments[i - 1] != '$'))
            {
                for (i++; i < arguments.Length && arguments[i] != '"'; i++)
                {
                    if (arguments[i] == '\\')
                    {
                        i++;
                    }
                }

                continue;
            }

            kept.Append(arguments[i]);
        }

        return kept.ToString();
    }
}
