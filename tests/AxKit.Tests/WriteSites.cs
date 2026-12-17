using System.Text;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The one notion of a write of a file in src, read by the two checks of the sources that ask about every write:
/// <c>ToolDoorTests</c> (a door guards it, or it is judged) and <c>DataMapTests</c> (it names its place of
/// docs/axKit/data-map.json). A write is a line whose code, its strings and its comment left out, holds a call of
/// <see cref="Write"/>; a declaration of a Windows function for P/Invoke writes nothing, its calls are found where they
/// stand. Also the member a line is in, as both checks judge a write by its member.
/// </summary>
internal static class WriteSites
{
    /// <summary>
    /// The calls that write a file, delete or move one, or make a folder: File's and Directory's, a stream opened for
    /// writing (File.OpenWrite, File.Open or a FileStream with a mode or an access that writes), a FileInfo's or a
    /// DirectoryInfo's (MoveTo, CopyTo, Delete, Create and the rest, on an object whose name says it is one), a picture's
    /// Save, an archive opened to create or update and its entries written out, the registry's writes, and the shell's
    /// and Windows' own file operations (SHFileOperation, IFileOperation, MoveFileEx and its kin). A narrower pattern
    /// would leave File.OpenWrite, File.Open, the Info classes, Image.Save, ZipFile.Open, the registry and the shell
    /// unseen. What it cannot see: a Delete or a MoveTo on an object whose name does not say what it is.
    /// </summary>
    public static readonly Regex Write = new(
        @"\bFile\.(Write\w*|Append\w*|Create\w*|Copy|Move|Replace|Delete|SetAttributes|SetLastWriteTime\w*|OpenWrite|Encrypt|Decrypt|SetUnixFileMode)\b"
        + @"|\bFile\.Open\([^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\bDirectory\.(CreateDirectory|Delete|Move|CreateSymbolicLink|CreateTempSubdirectory)\b"
        + @"|\bnew\s+(StreamWriter)\b|\bnew\s+FileStream\b[^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\b\w*(Info|info|Entry|entry|Folder|folder|Directory|directory|Dir|dir)\.(MoveTo|CopyTo|Delete|Create|CreateSubdirectory|CreateText|AppendText|OpenWrite|Replace|Encrypt|Decrypt|CreateAsSymbolicLink|Refresh)\(\s*[^)]*\)\s*;"
        + @"|\bnew\s+(FileInfo|DirectoryInfo)\([^)]*\)\.(MoveTo|CopyTo|Delete|Create\w*|AppendText|OpenWrite|Replace)\b"
        + @"|\b\w*(Image|image|Bitmap|bitmap|Picture|picture|Icon|icon|Shot|shot)\w*\.Save\("
        + @"|\bZipFile\.(CreateFromDirectory|ExtractToDirectory)\b|\bZipFile\.Open\([^;]*ZipArchiveMode\.(Create|Update)|\bnew\s+ZipArchive\([^;]*ZipArchiveMode\.(Create|Update)|\.(ExtractToFile|ExtractToDirectory|CreateEntryFromFile)\("
        + @"|\.(SetValue|CreateSubKey|DeleteValue|DeleteSubKey\w*|DeleteTree)\("
        + @"|\b(SHFileOperation\w*|MoveFile\w*|CopyFile\w*|DeleteFile\w*|ReplaceFile\w*|CreateHardLink\w*|CreateSymbolicLink\w*|SetFileAttributes\w*|RemoveDirectory\w*|CreateDirectoryW)\(|\bIFileOperation\b",
        RegexOptions.CultureInvariant);

    /// <summary>A declaration of a Windows function for P/Invoke, which calls nothing.</summary>
    private static readonly Regex Extern = new(@"\bextern\b", RegexOptions.CultureInvariant);

    /// <summary>A member's declaration line, at a class's or a nested class's indentation.</summary>
    private static readonly Regex Declaration = new(
        @"^( {4}| {8})(public|private|internal|protected)\b[^=;]*?\b(?<name>\w+)(<[^>()]*>)?\(",
        RegexOptions.CultureInvariant);

    /// <summary>The C# files of src (or of <paramref name="folder"/>, tests for the checks that read the tests too) under <paramref name="root"/>, the repository's root the calling check gives, bin and obj left out, each by its path from the root and its lines as written.</summary>
    public static IEnumerable<(string File, string[] Lines)> Sources(string root, string folder = "src")
    {
        foreach (var path in Directory.GetFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            yield return (relative, File.ReadAllLines(path));
        }
    }

    /// <summary>The write a line holds, its index in the line's code (<see cref="CodeOf"/>); null for a line that writes nothing, a comment line and a P/Invoke declaration among them.</summary>
    public static Match? WriteIn(string line)
    {
        var code = CodeOf(line);
        if (code.Length == 0 || Extern.IsMatch(code))
        {
            return null;
        }

        return Write.Match(code) is { Success: true } write ? write : null;
    }

    /// <summary>The line's code: without a comment at its end and without what its strings hold (a "//" in a string, as in an address, is no comment); empty for a comment line.</summary>
    public static string CodeOf(string line) => Split(line).Code;

    /// <summary>The comment at the line's end, from its two slashes on; the whole line for a comment line; empty for none.</summary>
    public static string CommentOf(string line) => Split(line).Comment;

    /// <summary>The line's code (<see cref="CodeOf"/>) and its comment (<see cref="CommentOf"/>).</summary>
    public static (string Code, string Comment) Split(string line)
    {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("*", StringComparison.Ordinal))
        {
            return (string.Empty, trimmed);
        }

        var code = new StringBuilder();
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
                return (code.ToString(), line[i..]);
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

        return (code.ToString(), string.Empty);
    }

    /// <summary>The member a line is in: the nearest declaration above it, and its line; "(file)" before the first.</summary>
    public static (string Member, int Start) MemberAt(string[] lines, int index)
    {
        for (var i = index; i >= 0; i--)
        {
            var match = Declaration.Match(lines[i]);
            if (match.Success)
            {
                return (match.Groups["name"].Value, i);
            }
        }

        return ("(file)", 0);
    }
}
