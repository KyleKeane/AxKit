using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Core.Read;

/// <summary>
/// The files of the core by their path from the repository's top, from the disk or from a commit. A copy with one text
/// changed is a new <see cref="Texts"/>, so that a planted damage never touches a file. Line ends are made alike.
/// </summary>
public sealed class Texts
{
    private readonly Dictionary<string, Lazy<string>> _of;

    private Texts(Dictionary<string, Lazy<string>> of)
    {
        _of = of;
    }

    public bool Has(string path) => _of.ContainsKey(path);

    public string Of(string path) => _of.TryGetValue(path, out var text) ? text.Value : throw new FileNotFoundException($"{path} is not there");

    /// <summary>The paths a list of patterns names, in order: "*" is any name within one folder, "**" any folders.</summary>
    public List<string> Named(IEnumerable<string> patterns)
    {
        var forms = patterns.Select(Form).ToList();
        return [.. _of.Keys.Where(path => forms.Any(form => form.IsMatch(path))).Order(StringComparer.Ordinal)];
    }

    /// <summary>The files a kind is read from.</summary>
    public IEnumerable<string> Of(KindRow kind) => Named(kind.From).Where(path => path != kind.Except);

    /// <summary>A copy in which one file has another text, or is not there (null).</summary>
    public Texts With(string path, string? text)
    {
        var of = new Dictionary<string, Lazy<string>>(_of, StringComparer.Ordinal);
        if (text is null)
        {
            of.Remove(path);
        }
        else
        {
            of[path] = new Lazy<string>(text);
        }

        return new Texts(of);
    }

    /// <summary>Whether two hold the same files with the same words.</summary>
    public bool Same(Texts other) => _of.Count == other._of.Count && _of.Keys.All(path => other.Has(path) && (path == Tree.List
        ? Of(path).Split('\n').Order(StringComparer.Ordinal).SequenceEqual(other.Of(path).Split('\n').Order(StringComparer.Ordinal))
        : Of(path) == other.Of(path)));

    public static Texts FromDisk(string root, IEnumerable<string> patterns)
    {
        var of = new Dictionary<string, Lazy<string>>(StringComparer.Ordinal);
        foreach (var pattern in patterns.Where(pattern => !pattern.StartsWith('{')))
        {
            var form = Form(pattern);
            var folder = FixedFolder(pattern);
            var top = Path.Combine(root, folder);
            if (!Directory.Exists(top))
            {
                continue;
            }

            foreach (var file in Files(top, pattern[folder.Length..].TrimStart('/').Contains('/')))
            {
                var path = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (form.IsMatch(path))
                {
                    of.TryAdd(path, new Lazy<string>(() => Alike(File.ReadAllText(file, Encoding.UTF8))));
                }
            }
        }

        // Asked of git only where the tree is read: the tables of an earlier judge may stand in a folder git does not know.
        of[Tree.List] = new Lazy<string>(() =>
        {
            var listed = Git(root, null, "ls-files", "-z", "--cached", "--others", "--exclude-standard") ?? throw new InvalidOperationException("git does not list the files here");
            return string.Join('\n', Encoding.UTF8.GetString(listed).Split('\0').Where(path => path.Length > 0 && File.Exists(Path.Combine(root, path))));
        });
        return new Texts(of);
    }

    public static Texts FromCommit(string root, string commit, IEnumerable<string> patterns)
    {
        var forms = patterns.Select(Form).ToList();
        var listed = Git(root, null, "ls-tree", "-r", "-z", "--name-only", commit) ?? throw new InvalidOperationException($"git does not list the files of {commit}");
        var all = Encoding.UTF8.GetString(listed).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var paths = all.Where(path => forms.Any(form => form.IsMatch(path))).ToList();
        var given = Git(root, string.Concat(paths.Select(path => $"{commit}:{path}\n")), "cat-file", "--batch")
            ?? throw new InvalidOperationException($"git does not give the files of {commit}");
        var of = new Dictionary<string, Lazy<string>>(StringComparer.Ordinal) { [Tree.List] = new Lazy<string>(string.Join('\n', all)) };
        var at = 0;
        foreach (var path in paths)
        {
            // "<object> blob <length>", a line end, the bytes, a line end.
            var end = Array.IndexOf(given, (byte)'\n', at);
            var head = Encoding.ASCII.GetString(given, at, end - at).Split(' ');
            if (head.Length != 3 || head[1] != "blob")
            {
                throw new InvalidOperationException($"git does not give {path} of {commit}");
            }

            var length = int.Parse(head[2], CultureInfo.InvariantCulture);
            of[path] = new Lazy<string>(Alike(Encoding.UTF8.GetString(given, end + 1, length)));
            at = end + 1 + length + 1;
        }

        return new Texts(of);
    }

    /// <summary>
    /// git.exe in the folders of the path, by its whole name: started by its bare name, Windows would look in the folder of
    /// this program and in the current one first, where a file of the repository could stand in for it.
    /// </summary>
    private static readonly Lazy<string> GitProgram = new(() =>
    {
        static string Whole(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        string[] never = [Whole(Environment.CurrentDirectory), Whole(AppContext.BaseDirectory)];
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(folder => folder.Trim('"')).Where(Path.IsPathFullyQualified)
            .Where(folder => !never.Contains(Whole(folder), StringComparer.OrdinalIgnoreCase))
            .Select(folder => Path.Combine(folder, "git.exe")).FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("git.exe is in no folder of the path");
    });

    /// <summary>What git prints, or null where it fails. Git is the one program this tool starts.</summary>
    public static byte[]? Git(string root, string? given, params string[] arguments)
    {
        var start = new ProcessStartInfo(GitProgram.Value)
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("git does not start");
        process.ErrorDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        var writing = Task.Run(() =>
        {
            if (given is not null)
            {
                process.StandardInput.BaseStream.Write(Encoding.UTF8.GetBytes(given));
            }

            process.StandardInput.Close();
        });
        using var all = new MemoryStream();
        process.StandardOutput.BaseStream.CopyTo(all);
        writing.Wait();
        process.WaitForExit();
        return process.ExitCode == 0 ? all.ToArray() : null;
    }

    /// <summary>The one line git prints, or null where it fails or prints none.</summary>
    public static string? GitLine(string root, params string[] arguments)
    {
        var said = Git(root, null, arguments);
        var line = said is null ? "" : Encoding.UTF8.GetString(said).Trim();
        return line.Length == 0 ? null : line;
    }

    public static Regex Form(string pattern) => new(
        "^" + Regex.Escape(pattern).Replace(@"\*\*/", "(?:.*/)?").Replace(@"\*", "[^/]*") + "$", RegexOptions.CultureInvariant);

    private static string Alike(string text) => text.TrimStart('\uFEFF').Replace("\r\n", "\n");

    /// <summary>The folder a pattern stands in, as far as no star is in it.</summary>
    private static string FixedFolder(string pattern)
    {
        var star = pattern.IndexOf('*');
        var slash = (star < 0 ? pattern : pattern[..star]).LastIndexOf('/');
        return slash < 0 ? "" : pattern[..slash];
    }

    private static IEnumerable<string> Files(string folder, bool inner)
    {
        foreach (var file in Directory.EnumerateFiles(folder))
        {
            yield return file;
        }

        // What a build writes is no file of the repository.
        foreach (var next in inner ? Directory.EnumerateDirectories(folder).Where(next => Path.GetFileName(next) is not ("bin" or "obj" or ".git")) : [])
        {
            foreach (var file in Files(next, true))
            {
                yield return file;
            }
        }
    }
}
