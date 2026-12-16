using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The code held to the data-flow file (docs/axChatLocal/data-flow.json; local-system.md section 3; SPEC.md CH-10.6): in
/// every source of src/AxChatLocal and src/AxChatLocal.Core, every call that reaches outside the process (a request, a program
/// started, a socket, a pipe) carries its <c>Outside call, &lt;kind&gt;, &lt;what is reached&gt;:</c> comment and
/// names a destination the file declares with that kind; every place a file is written (each <c>File.Write*</c>,
/// <c>File.Delete</c>, <c>SafeFile</c>, <c>UserSecret.Protect</c>, a settings save, a folder made, a stream opened for
/// writing) carries its <c>Data written, &lt;place&gt;:</c> comment and names a place the file declares; and every
/// place the file says axChatLocal writes is written somewhere. A new call, a new place written or a new program without its
/// entry fails. The comment stands at the end of the line or in the comment lines directly above it.
/// </summary>
[Trait("Holds", "local-first")]
public sealed class DataFlowTests
{
    /// <summary>
    /// What reaches outside the process: what tools/outside-calls.ps1 finds, and the forms that script does not look
    /// for: the other requests of HttpClient (Send, PutAsync, DeleteAsync, PatchAsync), a web socket, a
    /// ping, a connect of a socket, ShellExecute, a pipe server, and the target-typed <c>new()</c> of each kind.
    /// </summary>
    private static readonly Regex OutsidePattern = new(
        @"\.SendAsync\(|\.Send\(|\.GetAsync\(|\.GetStringAsync\(|\.GetStreamAsync\(|\.GetByteArrayAsync\(|\.PostAsync\(|\.PutAsync\(|\.DeleteAsync\(|\.PatchAsync\(|\.Connect(Async)?\("
        + @"|new HttpClient\b|WebRequest\.Create\w*\(|new WebClient\b|new Socket\(|new TcpClient\b|new TcpListener\b|new UdpClient\b|new HttpListener\b|new ClientWebSocket\b|new Ping\b|\bDns\.GetHost\w*\("
        + @"|\bProcess\.Start\(|\bnew Process\b|\bProcessRun\.Run(Async)?\(|\bPtyHost\.Start\(|\bCreateProcess\w*\(|\bShellExecute\w*\(|new NamedPipeClientStream\(|new NamedPipeServerStream\(|NamedPipeServerStreamAcl\.Create\("
        + @"|\b(HttpClient|WebClient|Socket|TcpClient|TcpListener|UdpClient|HttpListener|ClientWebSocket|Ping|Process|NamedPipeClientStream|NamedPipeServerStream)\s+\w+\s*=\s*new\s*\(",
        RegexOptions.CultureInvariant);

    /// <summary>The calls that look like an outside call and are none: the window's transcript takes the message the user sends (<c>ChatTranscript.Send</c>).</summary>
    private static readonly Regex NotOutside = new(@"\b_transcript\.Send\(", RegexOptions.CultureInvariant);

    /// <summary>
    /// What writes to the disk: a call of File, Directory, SafeFile, UserSecret or a change of the settings file, also as a method
    /// group; a stream for writing; FileInfo's writes; RandomAccess's writes; Windows' own file functions by P/Invoke.
    /// </summary>
    private static readonly Regex WritePattern = new(
        @"\bFile\.(Write|Append|Create|Delete|Move|Copy|Replace|Open|SetAttributes|Encrypt|Decrypt)\w*\b|\bSafeFile\.\w+|\bUserSecret\.Protect\b|\bSettingsFile\.Change\b|\bDirectory\.(CreateDirectory|Delete|Move)\b"
        + @"|new StreamWriter\(|new FileStream\(|\b(FileStream|StreamWriter)\s+\w+\s*=\s*new\s*\("
        + @"|\.(MoveTo|AppendText|OpenWrite|CreateText|Encrypt|Decrypt)\(|\.Delete\(\)|\bRandomAccess\.Write\w*\b"
        + @"|\b(DeleteFile|MoveFile|MoveFileEx|CopyFile|ReplaceFile|WriteFile|CreateFile|SetFileInformationByHandle|RemoveDirectory)W?\(",
        RegexOptions.CultureInvariant);

    /// <summary>A mode that makes or changes a file, whatever the access asked for.</summary>
    private static readonly Regex WriteMode = new(@"\bFileMode\.(Create|CreateNew|OpenOrCreate|Append|Truncate)\b", RegexOptions.CultureInvariant);

    /// <summary>A file opened with an access asked for; with <c>FileAccess.Read</c> alone it writes nothing.</summary>
    private static readonly Regex OpenWithAccess = new(@"\bnew\s+FileStream\s*\(|\bFileStream\s+\w+\s*=\s*new\s*\(|\bFile\.Open(Handle)?\s*\(", RegexOptions.CultureInvariant);

    /// <summary>An access that writes.</summary>
    private static readonly Regex WriteAccess = new(@"\bFileAccess\.(Write|ReadWrite)\b", RegexOptions.CultureInvariant);

    /// <summary>A static import that would let File's or Directory's writes go by their bare names, past every pattern.</summary>
    private static readonly Regex StaticImport = new(@"\busing\s+static\s+System\.IO\.(File|Directory|FileInfo|DirectoryInfo|RandomAccess)\b", RegexOptions.CultureInvariant);

    private static readonly Regex OutsideMarker = new(@"//\s*Outside call, (\w+), ([^:]+):", RegexOptions.CultureInvariant);

    private static readonly Regex WriteMarker = new(@"//\s*Data written, ([^:]+):", RegexOptions.CultureInvariant);

    /// <summary>The file's declarations: the destinations by key with their kind, the places by key with who writes them.</summary>
    private sealed record Flow(Dictionary<string, string> Destinations, Dictionary<string, string> Places);

    private static Flow ReadFlow()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axChatLocal", "data-flow.json")));
        var root = document.RootElement;
        return new Flow(
            root.GetProperty("destinations").EnumerateArray().ToDictionary(d => d.GetProperty("key").GetString()!, d => d.GetProperty("kind").GetString()!),
            root.GetProperty("places").EnumerateArray().ToDictionary(p => p.GetProperty("key").GetString()!, p => p.GetProperty("by").GetString()!));
    }

    private static List<(string Name, string[] Lines)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        return [.. new[] { "AxChatLocal", "AxChatLocal.Core" }
            .SelectMany(project => Directory.GetFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{separator}bin{separator}") && !file.Contains($"{separator}obj{separator}"))
            .Order(StringComparer.Ordinal)
            .Select(file => (Path.GetRelativePath(root, file).Replace(separator, '/'), File.ReadAllLines(file)))];
    }

    [Fact]
    public void Every_outside_call_place_written_and_program_started_is_one_the_file_declares()
    {
        var (problems, written) = Check(Sources(), ReadFlow());

        Assert.True(problems.Count == 0, "Not declared in docs/axChatLocal/data-flow.json, or without its comment:\n" + string.Join("\n", problems));
        Assert.Contains("the settings", written);
    }

    [Fact]
    public void Every_place_the_file_says_axChatLocal_writes_is_written_and_every_destination_reached()
    {
        var flow = ReadFlow();
        var sources = Sources();
        var (_, written) = Check(sources, flow);
        var reached = sources.SelectMany(source => source.Lines).Select(line => OutsideMarker.Match(line)).Where(match => match.Success)
            .Select(match => match.Groups[2].Value.Trim()).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(flow.Places.Where(place => place.Value == "axChatLocal" && !written.Contains(place.Key)).Select(place => place.Key));
        Assert.DoesNotContain(flow.Destinations.Keys, key => !reached.Contains(key));
    }

    [Fact]
    public void Every_component_writes_places_of_the_file()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axChatLocal", "data-flow.json")));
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
        (string, string[]) planted = ("src/AxChatLocal.Core/Planted.cs",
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
            "SettingsFile.Change<ChatSettings>(path, change);",
        ]);

        var (problems, written) = Check([planted], flow);

        Assert.Equal(
            [
                "src/AxChatLocal.Core/Planted.cs:2: Outside call to 'Somewhere else' (network), which docs/axChatLocal/data-flow.json does not declare",
                "src/AxChatLocal.Core/Planted.cs:3: a call outside the process without its 'Outside call, <kind>, <what is reached>:' comment",
                "src/AxChatLocal.Core/Planted.cs:4: a file written without its 'Data written, <place>:' comment",
                "src/AxChatLocal.Core/Planted.cs:6: written to 'a cache of answers', which docs/axChatLocal/data-flow.json does not declare",
                "src/AxChatLocal.Core/Planted.cs:7: a call outside the process without its 'Outside call, <kind>, <what is reached>:' comment",
                "src/AxChatLocal.Core/Planted.cs:9: Outside call to 'Chat servers' (program), which docs/axChatLocal/data-flow.json does not declare",
            ],
            problems);
        Assert.Equal(["a cache of answers", "the settings"], written.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_form_of_a_write_or_an_outside_call_is_found_however_it_is_written()
    {
        // Each of these once went by the patterns unseen: the ways C# has to write the same call.
        string[] writes =
        [
            "FileStream s = new(path, FileMode.Create);",
            "using FileStream s = new(path, FileMode.Append, FileAccess.Write);",
            "var s = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Read);",
            "var s = new FileStream(path, FileMode.Open, FileAccess.Read | FileAccess.Write);",
            "var s = new FileStream(path, FileMode.Truncate, FileAccess.Read);",
            "var s = new FileStream(path, FileMode.CreateNew, FileAccess.Read);",
            "new FileInfo(path).Delete();",
            "info.MoveTo(target);",
            "using var w = info.AppendText();",
            "using var w = new FileInfo(path).OpenWrite();",
            "lines.ForEach(File.Delete);",
            "Func<string, string, Task> save = File.WriteAllTextAsync;",
            "var s = \"see a // b\"; File.WriteAllText(path, s);",
            "await RandomAccess.WriteAsync(handle, bytes, 0);",
            "DeleteFileW(path);",
            "File.Move(from, to);",
            "using var h = File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite);",
        ];
        string[] calls =
        [
            "HttpClient client = new();",
            "var answer = http.Send(request);",
            "await http.PutAsync(address, body);",
            "await http.DeleteAsync(address);",
            "await http.PatchAsync(address, body);",
            "using var ws = new ClientWebSocket();",
            "new Ping().Send(address);",
            "Process p = new() { StartInfo = start };",
            "ShellExecuteW(0, \"open\", file, null, null, 1);",
            "using var pipe = new NamedPipeServerStream(\"name\");",
            "Socket s = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);",
            "await socket.ConnectAsync(endpoint);",
        ];
        (string, string[]) planted = ("src/AxChatLocal.Core/Planted.cs", [.. writes, .. calls, "using static System.IO.File;"]);

        var (problems, _) = Check([planted], ReadFlow());

        var found = problems.Select(problem => int.Parse(problem.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        var missed = Enumerable.Range(1, writes.Length + calls.Length + 1).Where(line => !found.Contains(line)).Select(line => planted.Item2[line - 1]).ToList();
        Assert.True(missed.Count == 0, "Not found:\n" + string.Join("\n", missed));
        Assert.Contains("src/AxChatLocal.Core/Planted.cs:30: a static import of a class that writes files, whose calls no check would see", problems);
    }

    [Fact]
    public void A_read_a_declaration_and_a_comment_in_a_string_are_no_write_and_no_call()
    {
        (string, string[]) planted = ("src/AxChatLocal.Core/Planted.cs",
        [
            "using var read = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);",
            "using var text = File.OpenText(path);",
            "using var image = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);",
            "var words = \"a // File.WriteAllText(path)\";",
            "private static extern bool CreateProcessW(string application);",
            "_transcript.Send(text, \"the model\");",
        ]);

        Assert.Empty(Check([planted], ReadFlow()).Problems);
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
                // A declaration of a Windows function for P/Invoke calls nothing; its calls are found where they stand.
                if (code.Length == 0 || Regex.IsMatch(code, @"\bextern\b"))
                {
                    continue;
                }

                if (StaticImport.IsMatch(code))
                {
                    problems.Add($"{name}:{i + 1}: a static import of a class that writes files, whose calls no check would see");
                }

                if (OutsidePattern.IsMatch(NotOutside.Replace(code, " ")))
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
                            problems.Add($"{name}:{i + 1}: Outside call to '{target}' ({kind}), which docs/axChatLocal/data-flow.json does not declare");
                        }
                    }
                }

                if (Writes(code))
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
                            problems.Add($"{name}:{i + 1}: written to '{key}', which docs/axChatLocal/data-flow.json does not declare");
                        }
                    }
                }
            }
        }

        return (problems, written);
    }

    /// <summary>
    /// Whether a line writes to the disk: a mode that makes or changes a file, whatever the access; else any write of
    /// <see cref="WritePattern"/> once the reads are taken out (File.OpenRead and File.OpenText, and a file opened with
    /// <c>FileAccess.Read</c> and no access that writes). The door of a write (<c>ToolDoor.WriteFile</c>) writes
    /// nothing: the write it guards is found where it stands.
    /// </summary>
    private static bool Writes(string code)
    {
        if (WriteMode.IsMatch(code))
        {
            return true;
        }

        var rest = Regex.Replace(code, @"\bFile\.Open(Read|Text)\b|\bToolDoor\.WriteFile\(", " ");
        if (Regex.IsMatch(rest, @"\bFileAccess\.Read\b") && !WriteAccess.IsMatch(rest))
        {
            rest = OpenWithAccess.Replace(rest, " ");
        }

        return WritePattern.IsMatch(rest);
    }

    /// <summary>The line without a comment at its end, and without what its strings hold (a "//" in a string, as in an address, is no comment); empty for a comment line.</summary>
    private static string CodeOf(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("*", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        var code = new System.Text.StringBuilder();
        var inString = false;
        var verbatim = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inString)
            {
                if (!verbatim && c == '\\')
                {
                    i++;
                }
                else if (c == '"' && verbatim && i + 1 < line.Length && line[i + 1] == '"')
                {
                    i++;
                }
                else if (c == '"')
                {
                    inString = false;
                    code.Append(c);
                }

                continue;
            }

            if (c == '/' && i + 1 < line.Length && line[i + 1] == '/')
            {
                break;
            }

            if (c == '\'' && i + 2 < line.Length)
            {
                // A character: '"' or '\'' or '/', kept out of the scan.
                var end = line.IndexOf('\'', line[i + 1] == '\\' ? i + 3 : i + 2);
                if (end > i)
                {
                    code.Append("' '");
                    i = end;
                    continue;
                }
            }

            if (c == '"')
            {
                inString = true;
                verbatim = i > 0 && (line[i - 1] == '@' || (line[i - 1] == '$' && i > 1 && line[i - 2] == '@'));
            }

            code.Append(c);
        }

        return code.ToString();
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
