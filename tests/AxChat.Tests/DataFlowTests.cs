using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The code held to the data-flow file (docs/axChat/data-flow.json; local-system.md section 3; SPEC.md CH-10.6): in
/// every source of src/AxChat and src/AxChat.Core, every call that reaches outside the process (a request, a program
/// started, a socket, a pipe) carries its <c>Outside call, &lt;kind&gt;, &lt;what is reached&gt;:</c> comment and
/// names a destination the file declares with that kind; every place a file is written (each <c>File.Write*</c>,
/// <c>File.Delete</c>, <c>SafeFile</c>, <c>UserSecret.Protect</c>, a settings save, a folder made, a stream opened for
/// writing) carries its <c>Data written, &lt;place&gt;:</c> comment and names a place the file declares; and every
/// place the file says axChat writes is written somewhere. A new call, a new place written or a new program without its
/// entry fails. The comment stands at the end of the line or in the comment lines directly above it.
/// </summary>
public sealed class DataFlowTests
{
    /// <summary>What reaches outside the process, as tools/outside-calls.ps1 finds it.</summary>
    private static readonly Regex OutsidePattern = new(
        @"\.SendAsync\(|\.GetAsync\(|\.GetStringAsync\(|\.GetStreamAsync\(|\.GetByteArrayAsync\(|\.PostAsync\(|new HttpClient\b|WebRequest\.Create\w*\(|new WebClient\b|new Socket\(|new TcpClient\b|new TcpListener\b|new UdpClient\b|new HttpListener\b|\bDns\.GetHost\w*\(|\bProcess\.Start\(|\bnew Process\b|\bProcessRun\.Run(Async)?\(|\bPtyHost\.Start\(|\bCreateProcess\w*\(|\bShellExecuteEx\w*\(|new NamedPipeClientStream\(|NamedPipeServerStreamAcl\.Create\(",
        RegexOptions.CultureInvariant);

    /// <summary>What writes to the disk.</summary>
    private static readonly Regex WritePattern = new(
        @"\bFile\.(Write|Append|Create|Delete|Move|Copy|Replace|Open|SetAttributes)\w*\(|\bSafeFile\.\w+\(|\bUserSecret\.Protect\(|\bSettingsFile\.Save\(|\bDirectory\.(CreateDirectory|Delete|Move)\(|new StreamWriter\(|new FileStream\(",
        RegexOptions.CultureInvariant);

    private static readonly Regex OutsideMarker = new(@"//\s*Outside call, (\w+), ([^:]+):", RegexOptions.CultureInvariant);

    private static readonly Regex WriteMarker = new(@"//\s*Data written, ([^:]+):", RegexOptions.CultureInvariant);

    /// <summary>The file's declarations: the destinations by key with their kind, the places by key with who writes them.</summary>
    private sealed record Flow(Dictionary<string, string> Destinations, Dictionary<string, string> Places);

    private static Flow ReadFlow()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axChat", "data-flow.json")));
        var root = document.RootElement;
        return new Flow(
            root.GetProperty("destinations").EnumerateArray().ToDictionary(d => d.GetProperty("key").GetString()!, d => d.GetProperty("kind").GetString()!),
            root.GetProperty("places").EnumerateArray().ToDictionary(p => p.GetProperty("key").GetString()!, p => p.GetProperty("by").GetString()!));
    }

    private static List<(string Name, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        return [.. new[] { "AxChat", "AxChat.Core" }
            .SelectMany(project => Directory.GetFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{separator}bin{separator}") && !file.Contains($"{separator}obj{separator}"))
            .Order(StringComparer.Ordinal)
            .Select(file => (Path.GetRelativePath(root, file).Replace(separator, '/'), File.ReadAllLines(file)))];
    }

    [Fact]
    public void Every_outside_call_place_written_and_program_started_is_one_the_file_declares()
    {
        var (problems, written) = Check(Sources(), ReadFlow());

        Assert.True(problems.Count == 0, "Not declared in docs/axChat/data-flow.json, or without its comment:\n" + string.Join("\n", problems));
        Assert.Contains("the settings", written);
    }

    [Fact]
    public void Every_place_the_file_says_axChat_writes_is_written_and_every_destination_reached()
    {
        var flow = ReadFlow();
        var sources = Sources();
        var (_, written) = Check(sources, flow);
        var reached = sources.SelectMany(source => source.Lines).Select(line => OutsideMarker.Match(line)).Where(match => match.Success)
            .Select(match => match.Groups[2].Value.Trim()).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(flow.Places.Where(place => place.Value == "axChat" && !written.Contains(place.Key)).Select(place => place.Key));
        Assert.DoesNotContain(flow.Destinations.Keys, key => !reached.Contains(key));
    }

    [Fact]
    public void Every_component_writes_places_of_the_file()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axChat", "data-flow.json")));
        var places = ReadFlow().Places.Keys.ToHashSet(StringComparer.Ordinal);
        var unknown = document.RootElement.GetProperty("components").EnumerateArray()
            .SelectMany(component => component.GetProperty("writes").EnumerateArray().Select(place => $"{component.GetProperty("id").GetString()}: {place.GetString()}"))
            .Where(entry => !places.Contains(entry[(entry.IndexOf(": ", StringComparison.Ordinal) + 2)..]))
            .ToList();

        Assert.Empty(unknown);
    }

    [Fact]
    public void A_planted_call_a_planted_write_and_a_planted_program_are_found()
    {
        // The check seen failing: an undeclared destination, a call without its comment, a write without its comment,
        // a place the file does not declare, a program without its comment; a stream opened for reading is no write.
        var flow = ReadFlow();
        (string, string[]) planted = ("src/AxChat.Core/Planted.cs",
        [
            "// Outside call, network, Somewhere else: a request the file does not declare.",
            "await http.SendAsync(request);",
            "await http.GetAsync(address);",
            "File.WriteAllText(path, text);",
            "// Data written, a cache of answers: a place the file does not declare.",
            "SafeFile.WriteAllText(path, text);",
            "Process.Start(\"curl.exe\");",
            "// Outside call, program, Chat servers: the right target with the wrong kind.",
            "var process = new Process();",
            "using var read = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);",
            "// Data written, the settings: a place the file declares.",
            "SettingsFile.Save(path, this);",
        ]);

        var (problems, written) = Check([planted], flow);

        Assert.Equal(
            [
                "src/AxChat.Core/Planted.cs:2: Outside call to 'Somewhere else' (network), which docs/axChat/data-flow.json does not declare",
                "src/AxChat.Core/Planted.cs:3: a call outside the process without its 'Outside call, <kind>, <what is reached>:' comment",
                "src/AxChat.Core/Planted.cs:4: a file written without its 'Data written, <place>:' comment",
                "src/AxChat.Core/Planted.cs:6: written to 'a cache of answers', which docs/axChat/data-flow.json does not declare",
                "src/AxChat.Core/Planted.cs:7: a call outside the process without its 'Outside call, <kind>, <what is reached>:' comment",
                "src/AxChat.Core/Planted.cs:9: Outside call to 'Chat servers' (program), which docs/axChat/data-flow.json does not declare",
            ],
            problems);
        Assert.Equal(["a cache of answers", "the settings"], written.Order(StringComparer.Ordinal));
    }

    /// <summary>The problems of the sources against the file, and the places they write.</summary>
    private static (List<string> Problems, HashSet<string> Written) Check(IEnumerable<(string Name, string[] Lines)> sources, Flow flow)
    {
        var problems = new List<string>();
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var code = CodeOf(lines[i]);
                if (code.Length == 0)
                {
                    continue;
                }

                if (OutsidePattern.IsMatch(code))
                {
                    if (Marker(lines, i, OutsideMarker) is not { } call)
                    {
                        problems.Add($"{name}:{i + 1}: a call outside the process without its 'Outside call, <kind>, <what is reached>:' comment");
                    }
                    else
                    {
                        var (kind, target) = (call.Groups[1].Value, call.Groups[2].Value.Trim());
                        if (!flow.Destinations.TryGetValue(target, out var declared) || declared != kind)
                        {
                            problems.Add($"{name}:{i + 1}: Outside call to '{target}' ({kind}), which docs/axChat/data-flow.json does not declare");
                        }
                    }
                }

                if (WritePattern.IsMatch(code) && !OpensForReading(code))
                {
                    if (Marker(lines, i, WriteMarker) is not { } place)
                    {
                        problems.Add($"{name}:{i + 1}: a file written without its 'Data written, <place>:' comment");
                    }
                    else
                    {
                        var key = place.Groups[1].Value.Trim();
                        written.Add(key);
                        if (!flow.Places.ContainsKey(key))
                        {
                            problems.Add($"{name}:{i + 1}: written to '{key}', which docs/axChat/data-flow.json does not declare");
                        }
                    }
                }
            }
        }

        return (problems, written);
    }

    /// <summary>A file opened for reading alone, which writes nothing.</summary>
    private static bool OpensForReading(string code) =>
        Regex.IsMatch(code, @"new FileStream\([^;]*FileAccess\.Read\b(?!Write)") || Regex.IsMatch(code, @"\bFile\.Open(Read|Text)\(");

    /// <summary>The line without a comment at its end; empty for a comment line.</summary>
    private static string CodeOf(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("*", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var comment = line.IndexOf("// ", StringComparison.Ordinal);
        return comment < 0 ? line : line[..comment];
    }

    /// <summary>The marker at the end of the line, or in the comment lines directly above it.</summary>
    private static Match? Marker(string[] lines, int at, Regex marker)
    {
        if (marker.Match(lines[at]) is { Success: true } same)
        {
            return same;
        }

        for (var i = at - 1; i >= 0 && lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith("///", StringComparison.Ordinal); i--)
        {
            if (marker.Match(lines[i]) is { Success: true } above)
            {
                return above;
            }
        }

        return null;
    }
}
