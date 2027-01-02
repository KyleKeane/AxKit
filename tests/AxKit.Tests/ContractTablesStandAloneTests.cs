using System.Text.RegularExpressions;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The contract tables of release 6 build without the code of the prototype: no file under src/AxKit.Core/Contracts
/// names a type of AxKit.Core that is declared outside that folder, but those of <see cref="Allowed"/>. The sources are
/// read as text, so a reference in a comment (a cref) counts too. A word that is also the name of such a type is a use of
/// it unless it stands as a member: after a full stop, as the name of a parameter, a property or a value of an enum, or
/// as such a name used again in the file that declares it.
/// </summary>
[Trait("Holds", "contracts")]
public sealed partial class ContractTablesStandAloneTests
{
    /// <summary>The types outside the folder that a contract table may name, each with why.</summary>
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["TextHoles"] = "cited by PieceWords as what fills the holes of its words; kept with its test (docs/axKit/files-of-6.json)",
        ["AiCaution"] = "cited by WorkflowSwitchTable as where the caution's approved words are; kept",
    };

    private static readonly string Core = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core");

    private static readonly string Contracts = Path.Combine(Core, "Contracts") + Path.DirectorySeparatorChar;

    [Fact]
    public void No_contract_table_names_a_type_from_outside_the_contracts()
    {
        var outside = OutsideTypes();
        Assert.Contains("Log", outside);
        Assert.DoesNotContain("DataClass", outside);
        var tables = Directory.GetFiles(Contracts, "*.cs");
        Assert.True(tables.Length > 30, $"only {tables.Length} files of contract tables were read");

        var named = tables.SelectMany(file => Named(File.ReadAllText(file), outside).Select(type => (File: Path.GetFileName(file), Type: type))).ToList();

        Assert.True(named.All(one => Allowed.ContainsKey(one.Type)), "A contract table names a type of the prototype; give the tables their own: "
            + string.Join("; ", named.Where(one => !Allowed.ContainsKey(one.Type)).Select(one => $"{one.File}: {one.Type}")));
        // An entry of the list that no table names any more goes.
        Assert.Equal(Allowed.Keys.Order(), named.Select(one => one.Type).Distinct().Order());
    }

    [Theory]
    [InlineData("public sealed record Row(App Of, AppId Id);", "App")]
    [InlineData("public static readonly IReadOnlyList<App> Rows = [];", "App")]
    [InlineData("    App[] all = [];", "App")]
    [InlineData("    App? one = null;", "App")]
    [InlineData("    public string Path => Log.Folder;", "Log")]
    [InlineData("    public object Made => new Log(1);", "Log")]
    [InlineData("    public object Cast => (Log)one;", "Log")]
    [InlineData("    public bool Is => one is Log;", "Log")]
    [InlineData("using AxKit.Core.Events;", "AxKit.Core.Events")]
    [InlineData("    public object Path => AxKit.Core.Log.Folder;", "AxKit.Core.Log")]
    [InlineData("/// <summary>As <see cref=\"Log.Folder\"/> says.</summary>", "Log")]
    // The name of a member, used again as one, and the type beside it.
    [InlineData("public sealed record Row(AppId App);\n    App Other => null;", "App")]
    public void A_type_of_the_prototype_is_found_where_it_is_used(string text, string type)
    {
        Assert.Equal([type], Named(text, ["App", "Log", "Line"]));
    }

    [Theory]
    [InlineData("public sealed record Row(AppId App, DateOnly? Log);\n    public bool Same => one.App == other.App;")]
    [InlineData("public enum Sound\n{\n    Log,\n    App = 3,\n    Line\n}")]
    [InlineData("    private static string Line(string text) => text;\n    page.Append(Line(text));")]
    [InlineData("    new(1, App: two),")]
    [InlineData("    public const string Word = \"Log, App\"; // the Log of an App")]
    [InlineData("/// <summary>The Log of an App, <see cref=\"Row.App\"/>.</summary>")]
    [InlineData("namespace AxKit.Core.Contracts;\nusing static AxKit.Core.Contracts.Chord;")]
    public void A_member_of_that_name_a_text_and_a_comment_are_no_use_of_it(string text)
    {
        Assert.Empty(Named(text, ["App", "Log", "Line"]));
    }

    /// <summary>The names of the types AxKit.Core declares outside Contracts, without those a contract table declares for itself.</summary>
    private static HashSet<string> OutsideTypes()
    {
        var folders = new[] { "bin", "obj" }.Select(name => Path.Combine(Core, name) + Path.DirectorySeparatorChar).ToArray();
        var files = Directory.GetFiles(Core, "*.cs", SearchOption.AllDirectories).Where(file => !folders.Any(folder => file.StartsWith(folder, StringComparison.OrdinalIgnoreCase))).ToLookup(file => file.StartsWith(Contracts, StringComparison.OrdinalIgnoreCase));
        static IEnumerable<string> Types(IEnumerable<string> files) =>
            files.SelectMany(file => Declaration().Matches(WithoutTextsAndComments(File.ReadAllText(file))).Select(match => match.Groups[1].Value));
        return [.. Types(files[false]).Except(Types(files[true]))];
    }

    /// <summary>The types of <paramref name="outside"/> that a source names, each once; a name written out from AxKit.Core is given as it is written.</summary>
    private static List<string> Named(string text, HashSet<string> outside)
    {
        var found = new List<string>();
        foreach (Match cref in Cref().Matches(text))
        {
            // The first word of a cref is a type; what follows a full stop is its member.
            found.AddRange(Word().Matches(cref.Groups[1].Value).Where(word => word.Index == 0 || cref.Groups[1].Value[word.Index - 1] != '.').Select(word => word.Value).Where(outside.Contains));
        }

        var code = WithoutTextsAndComments(text);
        found.AddRange(FromCore().Matches(code).Select(match => match.Value));
        code = FromCore().Replace(code, "x");
        var words = Word().Matches(code).Where(word => outside.Contains(word.Value) && (word.Index == 0 || code[word.Index - 1] != '.')).ToList();
        var members = words.Where(word => IsMemberName(code, word)).Select(word => word.Value).ToHashSet();
        found.AddRange(words.Where(word => !IsMemberName(code, word) && (!members.Contains(word.Value) || TypePlace().IsMatch(code[(word.Index + word.Length)..]))).Select(word => word.Value));
        return [.. found.Distinct()];
    }

    /// <summary>Whether a word stands where a member gets its name: after its type, alone on its line as a value of an enum, or before the colon of a named argument.</summary>
    private static bool IsMemberName(string code, Match word)
    {
        var before = code[..word.Index];
        var after = code[(word.Index + word.Length)..];
        if (AfterAType().Match(before) is { Success: true } type && !Keywords.Contains(type.Groups[1].Value))
        {
            return true;
        }

        return (EnumValueBefore().IsMatch(before) && EnumValueAfter().IsMatch(after)) || (ArgumentBefore().IsMatch(before) && ArgumentAfter().IsMatch(after));
    }

    /// <summary>The words that can stand before a type and are no type themselves.</summary>
    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "await", "case", "const", "else", "explicit", "extern", "implicit", "in", "internal", "is", "new", "not", "operator", "or", "and", "out", "override", "params",
        "partial", "private", "protected", "public", "readonly", "ref", "required", "return", "sealed", "static", "throw", "using", "virtual", "when", "where",
    ];

    /// <summary>A source without its comments and with its texts empty; no contract table has a raw text or a text over several lines.</summary>
    private static string WithoutTextsAndComments(string text) =>
        TextOrComment().Replace(text.ReplaceLineEndings("\n"), match => match.Value[0] == '/' ? string.Empty : "\"\"");

    [GeneratedRegex("""//[^\n]*|/\*.*?\*/|\$?@"(?:""|[^"])*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+'""", RegexOptions.Singleline)]
    private static partial Regex TextOrComment();

    [GeneratedRegex(@"\b(?:class|record\s+struct|record|struct|enum|interface|delegate\s+[\w<>?\[\], .]+?)\s+([A-Z]\w*)")]
    private static partial Regex Declaration();

    [GeneratedRegex("cref=\"([^\"]+)\"")]
    private static partial Regex Cref();

    [GeneratedRegex(@"\b[A-Z]\w*")]
    private static partial Regex Word();

    [GeneratedRegex(@"\bAxKit\.Core\.(?!Contracts\b)\w+")]
    private static partial Regex FromCore();

    /// <summary>A word, a generic type's end (never an arrow's), an array's or a question mark, then a space: what a type leaves before the name it is the type of.</summary>
    [GeneratedRegex(@"(?:\b(\w+)|(?<!=)>|\]|\w\?)[ ]+$", RegexOptions.RightToLeft)]
    private static partial Regex AfterAType();

    [GeneratedRegex(@"(?:^|\n)[ ]*$", RegexOptions.RightToLeft)]
    private static partial Regex EnumValueBefore();

    [GeneratedRegex(@"^(?:[ ]*=[ ]*\d+)?[ ]*(?:,[ ]*(?:\n|$)|\n\s*\})")]
    private static partial Regex EnumValueAfter();

    [GeneratedRegex(@"[(,]\s*$", RegexOptions.RightToLeft)]
    private static partial Regex ArgumentBefore();

    [GeneratedRegex("^:[^:]")]
    private static partial Regex ArgumentAfter();

    /// <summary>What follows a type and never a member: the end of a generic type's list, an array's brackets, or the name it is the type of.</summary>
    [GeneratedRegex(@"^(?:\[\]|\??[ ]+(?!(?:is|as|and|or|switch|with|in|when)\b)[A-Za-z_]\w*)")]
    private static partial Regex TypePlace();
}
