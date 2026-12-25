using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// Security rule SR-116 (docs/axKit/security.json): every right to the foreground axKit hands on goes to one process by
/// its id (a process it just started, the window a request is handed to, a window of a workflow's run), never to
/// whatever process asks next, as Windows' ASFW_ANY would give it. Windows' call cannot be watched from a test, so the
/// check reads the sources (<see cref="WriteSites"/>): every call of <c>AllowSetForegroundWindow</c> in src hands it a
/// process's id by name (a name that ends in Id or ProcessId: <c>started.Id</c>, <c>processId</c>,
/// <c>window.ProcessId</c>), never a number, a constant or a cast; no code names ASFW_ANY; and every file the rule's
/// places name holds such a call, so that the check never passes by finding none. What it cannot see: a name that ends
/// in Id and holds the value of ASFW_ANY, and a call written over two lines.
/// </summary>
[Trait("Holds", "trust")]
public sealed class ForegroundRightGoesToOneProcessTests
{
    private const string Call = "AllowSetForegroundWindow";

    /// <summary>A process's id by name: a local, a field or a parameter, or a member read off one, whose last name is Id or ends in ProcessId.</summary>
    private static readonly Regex ProcessIdByName = new(@"^(?:[A-Za-z_]\w*\.)*(?:Id|[A-Za-z_]*[Pp]rocessId)$", RegexOptions.CultureInvariant);

    [Fact]
    public void Every_right_to_the_foreground_goes_to_one_process_by_its_id()
    {
        var root = SourceTexts.RepositoryRoot();
        var problems = new List<string>();
        var calling = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (file, lines) in WriteSites.Sources(root))
        {
            var (calls, found) = Handed(file, lines);
            problems.AddRange(found);
            if (calls > 0)
            {
                calling.Add(file);
            }
        }

        Assert.True(problems.Count == 0, "These lines hand the right to the foreground to something other than one process named by its id (SR-116); hand it to the process just started or the window's own process:\n" + string.Join("\n", problems));

        using var record = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "axKit", "security.json")));
        var places = record.RootElement.GetProperty("rules").EnumerateArray()
            .Single(rule => rule.GetProperty("id").GetString() == "SR-116")
            .GetProperty("places").EnumerateArray()
            .Select(place => Regex.Replace(place.GetString()!, @" \(\d+\)$", string.Empty))
            .ToList();
        Assert.NotEmpty(places);
        Assert.All(places, place => Assert.True(calling.Contains(place), $"{place} is a place of SR-116 and the check found no call of {Call} in it: the check would be looking at nothing"));
    }

    [Fact]
    public void The_check_refuses_any_process_a_number_a_constant_and_a_cast_and_passes_an_id_by_name()
    {
        string[] lines =
        [
            "    // AllowSetForegroundWindow(-1) in a comment hands nothing",
            "    private static extern bool AllowSetForegroundWindow(int processId);",
            "        AllowSetForegroundWindow(started.Id);",
            "        Native.AllowSetForegroundWindow(window.ProcessId);",
            "        AllowSetForegroundWindow(processId);",
            "        AllowSetForegroundWindow(-1);",
            "        AllowSetForegroundWindow(AnyProcess);",
            "        AllowSetForegroundWindow(unchecked((uint)-1));",
            "        AllowSetForegroundWindow(uint.MaxValue);",
            "        const int ASFW_ANY = -1;",
            "        Action hand = AllowSetForegroundWindow;",
        ];

        var (calls, found) = Handed("a.cs", lines);
        Assert.Equal(8, calls);
        Assert.Equal(["a.cs:6", "a.cs:7", "a.cs:8", "a.cs:9", "a.cs:10", "a.cs:11"], found.Select(entry => entry[..entry.IndexOf(": ", StringComparison.Ordinal)]));
    }

    /// <summary>
    /// The lines of one file whose code names the function (its calls, and a name of it without a call), and the lines that hand it to anything but a process's id by name
    /// ("file:line: the line"): a call whose argument is no such name, a line that names ASFW_ANY, and a line that names
    /// the function without calling it. A comment and a declaration for P/Invoke hand nothing.
    /// </summary>
    private static (int Calls, List<string> Found) Handed(string file, string[] lines)
    {
        var calls = 0;
        var found = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var code = WriteSites.CodeOf(lines[i]);
            var at = $"{file}:{i + 1}: {lines[i].Trim()}";
            if (code.Contains("ASFW_ANY", StringComparison.Ordinal))
            {
                found.Add(at);
                continue;
            }

            var index = code.IndexOf(Call, StringComparison.Ordinal);
            if (index < 0 || Regex.IsMatch(code, @"\bextern\b"))
            {
                continue;
            }

            calls++;
            var open = index + Call.Length;
            if (open >= code.Length || code[open] != '(' || Argument(code, open) is not { } argument || !ProcessIdByName.IsMatch(argument))
            {
                found.Add(at);
            }
        }

        return (calls, found);
    }

    /// <summary>The text between the parenthesis at <paramref name="open"/> and the one that closes it, trimmed; null when it does not close on the line.</summary>
    private static string? Argument(string code, int open)
    {
        var depth = 0;
        for (var i = open; i < code.Length; i++)
        {
            if (code[i] == '(')
            {
                depth++;
            }
            else if (code[i] == ')' && --depth == 0)
            {
                return code[(open + 1)..i].Trim();
            }
        }

        return null;
    }
}
