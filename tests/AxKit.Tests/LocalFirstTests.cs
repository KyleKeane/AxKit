using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// Local first (root CLAUDE.md rule 8; docs/axKit/SPEC.md G6, B-15, AX-11.11): axKit's own code makes network requests
/// in four places, the updater, the report sender, axChatLocal's requests to the chat server the user names
/// (docs/axChatLocal/SPEC.md CH-7, its file of requests and the one of llama.cpp's router, CH-10.3, to the same server) and
/// axChatLocal's download of the model from Hugging Face (CH-10.4a), and nowhere else; an access layer reaches the network only
/// through the program it runs. Every network request, program start or pipe in src carries its "Outside call, <kind>, ...:"
/// comment (B-17). The calls are found as tools/outside-calls.ps1 finds them, by the patterns of its table $functions,
/// read from the script (one table, never a copy here): a call with no comment at all is found by what it calls, not by
/// its comment, so that a standalone app, or any other code, cannot start talking to the network unseen (the maintainer,
/// 2026-11-22: standalone apps "should be as barebones functional as possible and avoid any network requests";
/// 2026-11-16: every policy a mechanical check). That script's -Check holds the rest of each comment (its targets) and
/// writes the page of the calls.
/// </summary>
[Trait("Holds", "local-first")]
public sealed class LocalFirstTests
{
    /// <summary>
    /// The four places (axChatLocal's requests in its two files of requests and its address rule, which asks Windows'
    /// resolver for a server's name so that only local addresses are connected to, CH-7.2; its download of the model in
    /// one file, CH-10.4a), and the one HTTP client they share, from the repository's root.
    /// </summary>
    private static readonly string[] NetworkPlaces = ["src/AxKit.Core/Updates/", "src/AxKit.Core/Reports/", "src/AxKit.Core/AxKitHttp.cs", "src/AxChatLocal.Core/ChatRun.cs", "src/AxChatLocal.Core/RouterRun.cs", "src/AxChatLocal.Core/AddressRule.cs", "src/AxChatLocal.Core/ModelDownload.cs"];

    /// <summary>A row of the table $functions of tools/outside-calls.ps1: its kind and its pattern, a PowerShell string in single quotes.</summary>
    private static readonly Regex TableRow = new(@"Kind = '(?<kind>\w+)';\s*Pattern = '(?<pattern>(?:[^']|'')*)'");

    /// <summary>The comment of an outside call, as the script reads it: its kind.</summary>
    private static readonly Regex Marker = new(@"//\s*Outside call, (?<kind>\w+), [^:]+:");

    /// <summary>A line that is a comment and nothing else, as the script skips it and reads a comment block above a call.</summary>
    private static readonly Regex PlainComment = new(@"^\s*//(?!/)");

    /// <summary>A line the script passes over: a documentation comment, or a Windows function's declaration (case aside, as PowerShell's -match).</summary>
    private static readonly Regex NoCall = new(@"^\s*///|\bextern\b", RegexOptions.IgnoreCase);

    /// <summary>One call found in src: the file from the root, the line's number, the kind of what it calls, and the kind its comment says, empty for none.</summary>
    private sealed record Call(string File, int Line, string Kind, string Comment);

    /// <summary>The table $functions of tools/outside-calls.ps1, each row's kind and pattern; case-sensitive, as the script matches them.</summary>
    private static List<(string Kind, Regex Pattern)> Table()
    {
        var lines = File.ReadAllLines(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "outside-calls.ps1"));
        var start = Array.FindIndex(lines, line => line.StartsWith("$functions = @(", StringComparison.Ordinal));
        Assert.True(start >= 0, "tools/outside-calls.ps1 has no table $functions.");
        var table = new List<(string Kind, Regex Pattern)>();
        for (var i = start + 1; i < lines.Length && lines[i] != ")"; i++)
        {
            var row = TableRow.Match(lines[i]);
            if (row.Success)
            {
                table.Add((row.Groups["kind"].Value, new Regex(row.Groups["pattern"].Value.Replace("''", "'", StringComparison.Ordinal))));
            }
        }

        // A reading that found no row, or no row of a kind, would hold nothing.
        Assert.Equal(["network", "pipe", "program"], table.Select(row => row.Kind).Distinct().Order(StringComparer.Ordinal));
        return table;
    }

    /// <summary>
    /// Every call of the table in the C# files of src (bin and obj left out), with the kind of its comment: the marker at
    /// the line's end, or the nearest marker in the block of comment lines right above it.
    /// </summary>
    private static List<Call> Calls()
    {
        var table = Table();
        var root = SourceTexts.RepositoryRoot();
        var calls = new List<Call>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (PlainComment.IsMatch(lines[i]) || NoCall.IsMatch(lines[i]))
                {
                    continue;
                }

                foreach (var row in table.Where(entry => entry.Pattern.IsMatch(lines[i])))
                {
                    calls.Add(new Call(relative, i + 1, row.Kind, CommentKind(lines, i)));
                }
            }
        }

        return calls;
    }

    private static string CommentKind(string[] lines, int index)
    {
        var marker = Marker.Match(lines[index]);
        for (var j = index - 1; !marker.Success && j >= 0 && PlainComment.IsMatch(lines[j]); j--)
        {
            marker = Marker.Match(lines[j]);
        }

        return marker.Success ? marker.Groups["kind"].Value : string.Empty;
    }

    private static bool InNetworkPlace(string relative) => NetworkPlaces.Any(place => relative.StartsWith(place, StringComparison.Ordinal));

    [Fact]
    public void Only_the_four_places_reach_the_network()
    {
        var root = SourceTexts.RepositoryRoot();
        var outside = new List<string>();
        var inside = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (!line.Contains("Outside call, network", StringComparison.Ordinal))
                {
                    continue;
                }

                if (InNetworkPlace(relative))
                {
                    inside++;
                }
                else
                {
                    outside.Add($"{relative}:{number}");
                }
            }
        }

        // The calls themselves, by what they call, whether or not they carry a comment.
        var networkCalls = Calls().Where(call => call.Kind == "network").ToList();
        outside.AddRange(networkCalls.Where(call => !InNetworkPlace(call.File)).Select(call => $"{call.File}:{call.Line}"));

        Assert.True(outside.Count == 0, "A network request outside the updater, the report sender, axChatLocal's requests and its download of the model (rule 8): " + string.Join(", ", outside.Distinct()));
        // The comments and the calls are there to be found: a reading that found none would hold nothing.
        Assert.True(inside > 0, "No \"Outside call, network\" comment found in the updater and the report sender.");
        Assert.NotEmpty(networkCalls);
    }

    [Fact]
    public void Every_outside_call_carries_its_comment()
    {
        var calls = Calls();
        Assert.NotEmpty(calls);
        var wrong = calls
            .Where(call => call.Comment != call.Kind)
            .Select(call => call.Comment.Length == 0
                ? $"{call.File}:{call.Line}: a {call.Kind} call with no 'Outside call, {call.Kind}, <what is reached>:' comment above it or at its end"
                : $"{call.File}:{call.Line}: a {call.Kind} call whose comment says '{call.Comment}'")
            .Distinct()
            .ToList();
        Assert.True(wrong.Count == 0, "Every network request, program start or pipe in src carries its comment (rule 8, B-17; tools/outside-calls.ps1): " + string.Join("; ", wrong));
    }
}
