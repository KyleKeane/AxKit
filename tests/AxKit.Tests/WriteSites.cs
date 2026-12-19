using System.Text;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The one notion of a write of a file in src, read by the two checks of the sources that ask about every write:
/// <c>ToolDoorTests</c> (a door guards it, or it is judged) and <c>DataMapTests</c> (it names its place of
/// docs/axKit/data-map.json). A write is a line whose code, its strings and its comment left out, holds a call of
/// <see cref="Write"/>, or, in a file that names a FileInfo, a DirectoryInfo or a FileSystemInfo
/// (<see cref="NamesInfoType"/>), a call of <see cref="InfoWrite"/> on any object; a declaration of a Windows function
/// for P/Invoke writes nothing, its calls are found where they stand. Also the member a line is in, as both checks judge
/// a write by its member.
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
    /// unseen. A Delete or a MoveTo on an object whose name does not say what it is is found by <see cref="InfoWrite"/>,
    /// in a file that names one of the Info types.
    /// </summary>
    public static readonly Regex Write = new(
        @"\bFile\.(Write\w*|Append\w*|Create\w*|Copy|Move|Replace|Delete|SetAttributes|SetLastWriteTime\w*|OpenWrite|Encrypt|Decrypt|SetUnixFileMode)\b"
        + @"|\bFile\.Open\([^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\bDirectory\.(CreateDirectory|Delete|Move|CreateSymbolicLink|CreateTempSubdirectory)\b"
        + @"|\bnew\s+(StreamWriter)\b|\bnew\s+FileStream\b[^;]*(FileMode\.(Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(Write|ReadWrite))"
        + @"|\b\w*(Info|info|Entry|entry|Folder|folder|Directory|directory|Dir|dir)\.(MoveTo|CopyTo|Delete|Create|CreateSubdirectory|CreateText|AppendText|OpenWrite|Replace|Encrypt|Decrypt|CreateAsSymbolicLink)\(\s*[^)]*\)\s*;"
        + @"|\bnew\s+(FileInfo|DirectoryInfo)\([^)]*\)\.(MoveTo|CopyTo|Delete|Create\w*|AppendText|OpenWrite|Replace)\b"
        + @"|\b\w*(Image|image|Bitmap|bitmap|Picture|picture|Icon|icon|Shot|shot)\w*\.Save\("
        + @"|\bZipFile\.(CreateFromDirectory|ExtractToDirectory)\b|\bZipFile\.Open\([^;]*ZipArchiveMode\.(Create|Update)|\bnew\s+ZipArchive\([^;]*ZipArchiveMode\.(Create|Update)|\.(ExtractToFile|ExtractToDirectory|CreateEntryFromFile)\("
        + @"|\.(SetValue|CreateSubKey|DeleteValue|DeleteSubKey\w*|DeleteTree)\("
        + @"|\b(SHFileOperation\w*|MoveFile\w*|CopyFile\w*|DeleteFile\w*|ReplaceFile\w*|CreateHardLink\w*|CreateSymbolicLink\w*|SetFileAttributes\w*|RemoveDirectory\w*|CreateDirectoryW)\(|\bIFileOperation\b",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// What a call is made on, for <see cref="InfoWrite"/>: a local, a field or a parameter (a name that starts with a
    /// small letter or an underscore), a property read off something (<c>.Info</c>), or what a call or an index gives
    /// (<c>)</c>, <c>]</c>); never a type's static member (<c>File.</c>, <c>Directory.</c>, which <see cref="Write"/>
    /// reads by their names).
    /// </summary>
    private const string Receiver = @"(?:(?<![\w@])[a-z_]\w*|\.[A-Z]\w*|[)\]])\??\.";

    /// <summary>
    /// The members of FileInfo, DirectoryInfo and FileSystemInfo that change the disk, called on any object
    /// (<see cref="Receiver"/>), found only in a file that names one of the three types (<see cref="NamesInfoType"/>), so
    /// that a list's or a registry key's Delete elsewhere is no write: Delete, MoveTo, Create, CreateSubdirectory,
    /// CreateText, AppendText, OpenWrite, Encrypt, Decrypt and CreateAsSymbolicLink; Open with a mode or an access that
    /// writes; a set of Attributes, IsReadOnly, UnixFileMode or one of the three times. Two names an array, a span, a
    /// stream and a string share are taken by the shape only FileInfo's call has: CopyTo whose result is used (an
    /// array's, a span's and a stream's give none) or whose last argument is the overwrite flag (true, false,
    /// <c>overwrite:</c>), and Replace as a statement of its own (a string's Replace is called for its result). Refresh,
    /// the reads and ResolveLinkTarget write nothing and are left out. What it cannot see: such an object in a file that
    /// names none of the three types (one handed in from another file, held by <c>var</c> or a parameter of another
    /// type), a call on a name that starts with a capital and stands alone (a static one's shape), FileInfo's CopyTo as a statement without the overwrite flag and its
    /// Replace with its result used, a property set in an object initializer, and a call written over two lines. A
    /// stream opened for writing is found where it is opened, by <see cref="Write"/> (File.Open, File.OpenWrite, a
    /// FileStream with a mode or an access that writes written out) or here (a FileInfo's Open or OpenWrite); one
    /// opened with a mode held in a variable, or handed in, is not, and a stream's own Write is never counted: the open
    /// is the write.
    /// </summary>
    public static readonly Regex InfoWrite = new(
        Receiver + @"(?:Delete|MoveTo|Create|CreateSubdirectory|CreateText|AppendText|OpenWrite|Encrypt|Decrypt|CreateAsSymbolicLink)\("
        + "|" + Receiver + @"Open\([^;]*(?:FileMode\.(?:Create\w*|Append|OpenOrCreate|Truncate)|FileAccess\.(?:Write|ReadWrite))"
        + "|" + Receiver + @"(?:Attributes|CreationTime(?:Utc)?|LastAccessTime(?:Utc)?|LastWriteTime(?:Utc)?|IsReadOnly|UnixFileMode)\s*[|&^]?=(?!=)"
        + @"|(?:(?<![=!<>])=(?![=>])|\breturn\b)[^;]*?" + Receiver + @"CopyTo\("
        + "|" + Receiver + @"CopyTo\([^;]*,\s*(?:true|false|overwrite:\s*\w+)\s*\)"
        + @"|^\s*[\w.?]+\.Replace\([^;]*\)\s*;\s*$",
        RegexOptions.CultureInvariant);

    /// <summary>The names of the three Info types, as a word or inside one (GetFileSystemInfos, EnumerateFileSystemInfos).</summary>
    private static readonly Regex InfoType = new("FileInfo|DirectoryInfo|FileSystemInfo", RegexOptions.CultureInvariant);

    /// <summary>Whether a source file names FileInfo, DirectoryInfo or FileSystemInfo in its code (a comment or a string is no naming): then <see cref="InfoWrite"/> counts in it.</summary>
    public static bool NamesInfoType(string[] lines) => lines.Any(line => InfoType.IsMatch(CodeOf(line)));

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

    /// <summary>
    /// The write a line holds, its index in the line's code (<see cref="CodeOf"/>); null for a line that writes nothing, a
    /// comment line and a P/Invoke declaration among them. <paramref name="namesInfoType"/> is
    /// <see cref="NamesInfoType"/> of the line's file: then a call of <see cref="InfoWrite"/> counts too.
    /// </summary>
    public static Match? WriteIn(string line, bool namesInfoType)
    {
        var code = CodeOf(line);
        if (code.Length == 0 || Extern.IsMatch(code))
        {
            return null;
        }

        if (Write.Match(code) is { Success: true } write)
        {
            return write;
        }

        return namesInfoType && InfoWrite.Match(code) is { Success: true } onInfo ? onInfo : null;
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
