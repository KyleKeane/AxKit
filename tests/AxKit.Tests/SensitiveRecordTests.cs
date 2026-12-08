using System.Text;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What a sensitive app's notices give the recent actions (docs/axKit/mcp.md MC-4.6; docs/axPass/SPEC.md PW-4.6): the
/// recent actions go to AI help and the fuller report, so every notice of axClip, axPass and axChatLocal is recorded by
/// fixed words of the code's own, never by a title that names an entry, a group, a database, a clipboard item or a
/// connection. Read off the sources: every <c>Recorded =</c> and <c>recorded:</c> of the three apps' folders is a
/// string literal without holes, a constant the same file declares (or the window base's <c>FailTitle</c>), a constant
/// written <c>Type.Name</c> that the class <c>Type</c> declares, or a choice between such by a condition or a switch;
/// and every notice the three apps show gives such words in its own initializer or call. What the base shows (find,
/// the shortcuts, a field's change) has no words of its own and is recorded as <see cref="RecentActions.UnnamedNotice"/>
/// in a sensitive window.
/// </summary>
public sealed class SensitiveRecordTests
{
    /// <summary>The folders of the apps that <see cref="App.Sensitive"/> names.</summary>
    private static readonly string[] Folders = ["AxPass", "AxPass.Core", "AxClip", "AxClip.Core", "AxChatLocal", "AxChatLocal.Core"];

    /// <summary>The calls that show a notice, each of which takes its recorded words.</summary>
    private static readonly Regex ShowsNotice = new(@"\b(ShowNotice|ShowForm|AskText|ChooseFromList|ShowError)\(", RegexOptions.CultureInvariant);

    /// <summary>Where recorded words are given: a notice's property or the argument of a call that shows one.</summary>
    private static readonly Regex GivesWords = new(@"\b(Recorded\s*=(?![=>])|recorded:)", RegexOptions.CultureInvariant);

    /// <summary>A type's declaration, whose name its constants are written with.</summary>
    private static readonly Regex TypeDeclaration = new(@"\b(class|struct|record|interface|enum)\s+(\w+)", RegexOptions.CultureInvariant);

    /// <summary>
    /// A constant string's declaration as a member, which is written with its access. A constant declared inside a
    /// method has none and does not count: its name would otherwise pass for fixed words in every other method of the
    /// file, where a variable of the same name can hold anything.
    /// </summary>
    private static readonly Regex ConstantDeclaration = new(@"\b(?:public|internal|protected|private)\s+(?:new\s+)?const\s+string\s+(\w+)\s*=", RegexOptions.CultureInvariant);

    /// <summary>The window base, whose <c>FailTitle</c> every window writes without its class's name.</summary>
    private const string BaseType = "AxKitForm";

    private const string BaseFailTitle = "FailTitle";

    [Fact]
    public void The_apps_are_the_sensitive_ones()
    {
        Assert.Equal(
            [Dispatch.AxChatLocal, Dispatch.AxClip, Dispatch.AxPass],
            Dispatch.Apps.Where(app => app.Sensitive).Select(app => app.Verb).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_recorded_word_of_a_sensitive_app_is_fixed_by_the_code()
    {
        var declared = Declarations();
        var found = 0;
        var wrong = new List<string>();
        foreach (var (file, code) in Sources())
        {
            foreach (Match given in GivesWords.Matches(code))
            {
                found++;
                var value = Expression(code, given.Index + given.Length).Trim();
                if (!Fixed(value, file, declared))
                {
                    wrong.Add($"{file}:{Line(code, given.Index)}: {value}");
                }
            }
        }

        Assert.True(found >= 25, $"Only {found} recorded words were found: the reading of the sources is wrong.");
        Assert.True(wrong.Count == 0,
            "Recorded words that are not fixed by the code (write a literal, a constant this file declares, or Type.Name of a constant the class Type declares):\n"
            + string.Join("\n", wrong));
    }

    [Fact]
    public void Every_notice_of_a_sensitive_app_gives_its_recorded_words()
    {
        var found = 0;
        var missing = new List<string>();
        foreach (var (file, code) in Sources())
        {
            foreach (Match call in ShowsNotice.Matches(code))
            {
                if (IsDeclaration(code, call.Index))
                {
                    continue;
                }

                found++;
                var argument = Expression(code, call.Index + call.Length).Trim();
                // A notice made beforehand is shown by its variable: its words are in the last statement that set it.
                var byVariable = call.Value == "ShowNotice(" && Regex.IsMatch(argument, @"^\w+$");
                var given = byVariable
                    ? Regex.Matches(code[..call.Index], $@"\b{argument}\s*=(?![=>])").LastOrDefault() is { } set && GivesOwnWords(Statement(code, set.Index), byVariable: true)
                    : GivesOwnWords(Statement(code, call.Index), byVariable: false);
                if (!given)
                {
                    missing.Add($"{file}:{Line(code, call.Index)}: {call.Value}");
                }
            }
        }

        Assert.True(found >= 25, $"Only {found} notices were found: the reading of the sources is wrong.");
        Assert.True(missing.Count == 0,
            "Notices without recorded words of their own (give the call recorded: <words>, the notice Recorded = <words> in its initializer "
            + "or with { Recorded = <words> } in the statement that shows it, or, for a notice shown by its variable, in the last statement that sets the variable):\n"
            + string.Join("\n", missing));
    }

    /// <summary>
    /// The calls that make a menu item of the three apps, whose first argument is the item's label. A label names the
    /// command in the recent actions, the log and the questions of axKit Tools, so it is fixed by the code; the one
    /// way a label of the user's reaches a menu is <c>RecentMenu.FillNames</c>, whose numbered entries the recent
    /// actions and the questions name by their number (<see cref="RecentActions.LabelOrEntryNumber"/>). Not read here:
    /// the choices of <c>ChoiceItems</c> (made from a list of the code's, the lock's minutes or the speech modes) and
    /// the resources of <c>CreateHelpMenu</c> (literals of the code), whose labels are not the first argument. Not
    /// held either, so a review looks for them: a label given after the item is made (<c>item.Text = ...</c>), in an
    /// initializer (<c>new ToolStripMenuItem { Text = ... }</c>), or to a collection's own
    /// <c>DropDownItems.Add("...", ...)</c>; none is written in the three apps today.
    /// </summary>
    private static readonly Regex MakesMenuItem = new(@"(\bnew ToolStripMenuItem|\bnew Command|(?<![\w.])Item|\bToggle|\bCreateChimesItem|\bCreateMusicItem|\bCreateDoneMenu|\bCreateTranscriptContext)\(", RegexOptions.CultureInvariant);

    [Fact]
    public void Every_menu_label_of_a_sensitive_app_is_fixed_by_the_code()
    {
        var declared = Declarations();
        var found = 0;
        var wrong = new List<string>();
        foreach (var (file, code) in Sources().Where(source => !source.File.Contains(".Core/", StringComparison.Ordinal)))
        {
            foreach (Match call in MakesMenuItem.Matches(code))
            {
                if (IsDeclaration(code, call.Index))
                {
                    continue;
                }

                var label = Expression(code, call.Index + call.Length).Trim();
                if (label.Length == 0)
                {
                    // A menu of the bar whose name the window base gives (PlaceMenuBar).
                    continue;
                }

                found++;
                if (!Fixed(label, file, declared))
                {
                    wrong.Add($"{file}:{Line(code, call.Index)}: {call.Value}{label}");
                }
            }
        }

        Assert.True(found >= 40, $"Only {found} menu items were found: the reading of the sources is wrong.");
        Assert.True(wrong.Count == 0, "Menu labels that are not fixed by the code (a list of the user's goes through RecentMenu.FillNames):\n" + string.Join("\n", wrong));
    }

    [Theory]
    [InlineData("entry.Name")]
    [InlineData("node.Name")]
    [InlineData("kept.Name")]
    [InlineData("values.Name")]
    [InlineData("pin.Title")]
    [InlineData("Title")]
    [InlineData("notice.Title")]
    [InlineData("entry.Text")]
    public void A_name_of_the_user_s_data_is_never_taken_for_fixed_words(string value)
    {
        var declared = Declarations();
        foreach (var (file, _) in Sources().Where(source => !source.File.Contains(".Core/", StringComparison.Ordinal)))
        {
            Assert.False(Fixed(Normalized(value), file, declared), $"{value} was taken for fixed words in {file}");
        }
    }

    [Theory]
    [InlineData("src/AxPass/PassForm.cs", "\"Unlock a database\"", true)]
    [InlineData("src/AxPass/PassForm.Commands.cs", "FailTitle", true)]
    [InlineData("src/AxPass/PassForm.Commands.cs", "AgainTitle", true)]
    [InlineData("src/AxPass/PassForm.cs", "AgainTitle", false)]
    [InlineData("src/AxPass/PassForm.Commands.cs", "TopName", false)]
    [InlineData("src/AxChatLocal/ChatForm.cs", "about", false)]
    [InlineData("src/AxChatLocal/ChatForm.Server.cs", "FirewallRule.Title", true)]
    [InlineData("src/AxChatLocal/ChatForm.Server.cs", "FirewallRule.Nothing", false)]
    [InlineData("src/AxChatLocal/ChatForm.Server.cs", "AxChatLocal.FirewallRule.Title", false)]
    [InlineData("src/AxChatLocal/ChatForm.cs", "ChatForm.SavedPageRecorded", true)]
    [InlineData("src/AxChatLocal/ChatForm.cs", "SavedPageRecorded", false)]
    [InlineData("src/AxPass/PassForm.Commands.cs", "node.IsGroup ? \"Delete a group?\" : \"Delete an entry?\"", true)]
    [InlineData("src/AxChatLocal/ChatForm.cs", "mode switch { PageMode.New => ConnectPageHeading, PageMode.Change => ChatForm.SavedPageRecorded, _ => NotConnectedHeading }", true)]
    [InlineData("src/AxPass/PassForm.cs", "$\"Unlock {name}\"", false)]
    [InlineData("src/AxPass/PassForm.cs", "\"Unlock \" + name", false)]
    [InlineData("src/AxPass/PassForm.cs", "title", false)]
    [InlineData("src/AxPass/PassForm.cs", "PassTree.DatabaseName(path)", false)]
    [InlineData("src/AxPass/PassForm.Commands.cs", "node.IsGroup ? \"Delete a group?\" : node.Name", false)]
    [InlineData("src/AxChatLocal/ChatForm.cs", "mode switch { PageMode.New => ConnectPageHeading, _ => values.Name }", false)]
    public void The_reading_tells_fixed_words_from_words_of_the_user_s(string file, string value, bool isFixed)
    {
        Assert.Equal(isFixed, Fixed(Normalized(value), file, Declarations()));
    }

    [Theory]
    [InlineData("ShowNotice(Notice.Ask(Title, text, \"&Yes\", Yes) with { Recorded = \"Asked\" })", false, true)]
    [InlineData("ShowNotice(new Notice(Title, text, [new OverlayChoice(\"&Go\", () => ShowNotice(new Notice(a, b) { Recorded = \"Inner\" }))]))", false, false)]
    [InlineData("AskText(Title, text, \"Name:\", \"Name\", string.Empty, \"&Add\", Add, recorded: \"New name\")", false, true)]
    [InlineData("ChooseFromList(Title, text, \"Group\", choices, 0, chosen => { AskText(a, b, c, d, e, f, g, recorded: \"Inner\"); })", false, false)]
    [InlineData("notice = Notice.Plain(Title, text) with { Recorded = \"Shown\" }", true, true)]
    [InlineData("notice = notice with { Kind = EventKind.Failed }", true, false)]
    public void Recorded_words_count_only_in_the_notice_s_own_initializer_or_call(string statement, bool byVariable, bool gives)
    {
        Assert.Equal(gives, GivesOwnWords(Normalized(statement), byVariable));
    }

    /// <summary>The C# files of the sensitive apps, each with its string literals and comments replaced (<see cref="Normalized"/>).</summary>
    private static IEnumerable<(string File, string Code)> Sources()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var folder in Folders)
        {
            foreach (var path in Directory.GetFiles(Path.Combine(root, "src", folder), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
                {
                    continue;
                }

                yield return (relative, Normalized(File.ReadAllText(path).ReplaceLineEndings("\n")));
            }
        }
    }

    /// <summary>Every <c>const string</c> under src: by the file that declares it, and by the type that declares it.</summary>
    private sealed record Declared(Dictionary<string, HashSet<string>> ByFile, Dictionary<string, HashSet<string>> ByType);

    private static Declared Declarations()
    {
        var root = SourceTexts.RepositoryRoot();
        var byFile = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var byType = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            var code = Normalized(File.ReadAllText(path).ReplaceLineEndings("\n"));
            var types = TypesAt(code);
            foreach (Match constant in ConstantDeclaration.Matches(code))
            {
                var name = constant.Groups[1].Value;
                Add(byFile, relative, name);
                if (types[constant.Index] is { } type)
                {
                    Add(byType, type, name);
                }
            }
        }

        return new Declared(byFile, byType);

        static void Add(Dictionary<string, HashSet<string>> names, string key, string name)
        {
            if (!names.TryGetValue(key, out var set))
            {
                names[key] = set = new HashSet<string>(StringComparer.Ordinal);
            }

            set.Add(name);
        }
    }

    /// <summary>For each index of the normalized code, the innermost type whose body holds it; null outside any.</summary>
    private static string?[] TypesAt(string code)
    {
        var starts = TypeDeclaration.Matches(code).ToDictionary(match => match.Index, match => match.Groups[2].Value);
        var at = new string?[code.Length];
        var stack = new Stack<string?>();
        string? pending = null;
        for (var i = 0; i < code.Length; i++)
        {
            if (starts.TryGetValue(i, out var name))
            {
                pending = name;
            }

            var c = code[i];
            if (c == '{')
            {
                stack.Push(pending);
                pending = null;
            }
            else if (c == '}' && stack.Count > 0)
            {
                stack.Pop();
            }
            else if (c == ';')
            {
                // A record of one line (record Name(...);) has no body.
                pending = null;
            }

            at[i] = stack.FirstOrDefault(type => type is not null);
        }

        return at;
    }

    /// <summary>
    /// Whether a value is fixed by the code: a plain literal; a bare name only when the same file declares it as a
    /// constant of a type (never a method's own), or the window base's <c>FailTitle</c>; <c>Type.Name</c> only when the class <c>Type</c> declares that
    /// constant; or a choice between such by a condition (<c>a ? b : c</c>, the condition free) or a switch (each arm's
    /// value). Never an interpolated literal, a joining <c>+</c>, a call, a variable or any other dotted name.
    /// </summary>
    private static bool Fixed(string value, string file, Declared declared)
    {
        value = value.Trim();
        var switchAt = TopLevel(value, " switch");
        if (switchAt >= 0)
        {
            var open = value.IndexOf('{', switchAt);
            var close = value.LastIndexOf('}');
            if (open < 0 || close < open)
            {
                return false;
            }

            var arms = SplitTop(value[(open + 1)..close], ',').Where(arm => arm.Trim().Length > 0).ToList();
            return arms.Count > 0 && arms.All(arm => arm.IndexOf("=>", StringComparison.Ordinal) is var to and >= 0 && Fixed(arm[(to + 2)..], file, declared));
        }

        var question = TopLevel(value, " ? ");
        if (question >= 0)
        {
            var colon = TopLevel(value, " : ", question + 3);
            return colon >= 0 && Fixed(value[(question + 3)..colon], file, declared) && Fixed(value[(colon + 3)..], file, declared);
        }

        if (value == PlainLiteral)
        {
            return true;
        }

        if (Regex.Match(value, @"^(\w+)$") is { Success: true } bare)
        {
            var name = bare.Groups[1].Value;
            return Declares(declared.ByFile, file, name) || (name == BaseFailTitle && Declares(declared.ByType, BaseType, name));
        }

        return Regex.Match(value, @"^(\w+)\.(\w+)$") is { Success: true } dotted && Declares(declared.ByType, dotted.Groups[1].Value, dotted.Groups[2].Value);
    }

    private static bool Declares(Dictionary<string, HashSet<string>> names, string key, string name) =>
        names.TryGetValue(key, out var set) && set.Contains(name);

    /// <summary>What a plain literal is in the normalized code; an interpolated one is <see cref="HoledLiteral"/>.</summary>
    private const string PlainLiteral = "\"L\"";

    private const string HoledLiteral = "$\"I\"";

    /// <summary>
    /// The code with every comment left out and every string or character literal replaced by a token: a plain one by
    /// <see cref="PlainLiteral"/>, an interpolated one by <see cref="HoledLiteral"/>, a character by <c>'c'</c>; the
    /// quotes inside an interpolation's holes, a verbatim literal's doubled quotes and a raw literal are understood. The
    /// line breaks inside what is replaced are kept after it, so that a line's number stays the file's own.
    /// </summary>
    private static string Normalized(string code)
    {
        var text = new StringBuilder(code.Length);
        var i = 0;
        while (i < code.Length)
        {
            var c = code[i];
            if (c == '/' && i + 1 < code.Length && code[i + 1] == '/')
            {
                while (i < code.Length && code[i] != '\n')
                {
                    i++;
                }

                continue;
            }

            if (c == '/' && i + 1 < code.Length && code[i + 1] == '*')
            {
                var end = code.IndexOf("*/", i + 2, StringComparison.Ordinal);
                end = end < 0 ? code.Length : end + 2;
                text.Append('\n', code.AsSpan(i, end - i).Count('\n'));
                i = end;
                continue;
            }

            if (c == '\'')
            {
                i = CharEnd(code, i);
                text.Append("'c'");
                continue;
            }

            if (c is '$' or '@' or '"' && LiteralStart(code, i) is { } literal)
            {
                var end = StringEnd(code, literal.Quote, literal.Interpolated, literal.Verbatim);
                text.Append(literal.Interpolated ? HoledLiteral : PlainLiteral);
                text.Append('\n', code.AsSpan(i, end - i).Count('\n'));
                i = end;
                continue;
            }

            text.Append(c);
            i++;
        }

        return text.ToString();
    }

    /// <summary>The literal that starts at a prefix or a quote: where its first quote is, and its kind; null for a lone <c>$</c> or <c>@</c>.</summary>
    private static (int Quote, bool Interpolated, bool Verbatim)? LiteralStart(string code, int at)
    {
        var interpolated = false;
        var verbatim = false;
        var i = at;
        while (i < code.Length && code[i] is '$' or '@')
        {
            interpolated |= code[i] == '$';
            verbatim |= code[i] == '@';
            i++;
        }

        // An identifier written with @ (@class) and a $ outside a string are no literal.
        return i < code.Length && code[i] == '"' ? (i, interpolated, verbatim) : null;
    }

    /// <summary>The index after a string literal whose first quote is at <paramref name="quote"/>.</summary>
    private static int StringEnd(string code, int quote, bool interpolated, bool verbatim)
    {
        if (code.AsSpan(quote).StartsWith("\"\"\""))
        {
            // A raw literal: its quotes, as many as open it, close it; its holes are not looked into.
            var count = 0;
            while (quote + count < code.Length && code[quote + count] == '"')
            {
                count++;
            }

            var end = code.IndexOf(new string('"', count), quote + count, StringComparison.Ordinal);
            return end < 0 ? code.Length : end + count;
        }

        var i = quote + 1;
        while (i < code.Length)
        {
            var c = code[i];
            if (!verbatim && c == '\\')
            {
                i += 2;
                continue;
            }

            if (verbatim && c == '"' && i + 1 < code.Length && code[i + 1] == '"')
            {
                i += 2;
                continue;
            }

            if (c == '"')
            {
                return i + 1;
            }

            if (interpolated && c == '{')
            {
                if (i + 1 < code.Length && code[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }

                i = HoleEnd(code, i + 1);
                continue;
            }

            i++;
        }

        return code.Length;
    }

    /// <summary>The index after the closing brace of an interpolation's hole, past the literals inside it.</summary>
    private static int HoleEnd(string code, int i)
    {
        var depth = 0;
        while (i < code.Length)
        {
            var c = code[i];
            if (c == '\'')
            {
                i = CharEnd(code, i);
                continue;
            }

            if (c is '$' or '@' or '"' && LiteralStart(code, i) is { } literal)
            {
                i = StringEnd(code, literal.Quote, literal.Interpolated, literal.Verbatim);
                continue;
            }

            if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                if (depth == 0)
                {
                    return i + 1;
                }

                depth--;
            }

            i++;
        }

        return code.Length;
    }

    /// <summary>The index after a character literal that starts at <paramref name="i"/>.</summary>
    private static int CharEnd(string code, int i)
    {
        i += i + 1 < code.Length && code[i + 1] == '\\' ? 3 : 2;
        while (i < code.Length && code[i] != '\'')
        {
            i++;
        }

        return i + 1;
    }

    /// <summary>The expression from <paramref name="start"/> to the comma, semicolon or closing bracket that ends it at its own depth.</summary>
    private static string Expression(string code, int start)
    {
        var depth = 0;
        for (var i = start; i < code.Length; i++)
        {
            var c = code[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (depth == 0)
                {
                    return code[start..i];
                }

                depth--;
            }
            else if (c is ',' or ';' && depth == 0)
            {
                return code[start..i];
            }
        }

        return code[start..];
    }

    /// <summary>The statement from <paramref name="start"/> to its semicolon at its own depth.</summary>
    private static string Statement(string code, int start)
    {
        var depth = 0;
        for (var i = start; i < code.Length; i++)
        {
            var c = code[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == ';' && depth == 0)
            {
                return code[start..i];
            }
        }

        return code[start..];
    }

    /// <summary>
    /// Whether a statement gives recorded words to its own notice, by the brackets open where the words are: a call's
    /// <c>recorded:</c> inside the call's own parentheses alone; a notice's <c>Recorded =</c> in the initializer or the
    /// <c>with</c> of the call's argument (a parenthesis, then a brace), or, in the statement that sets a notice's
    /// variable, in its initializer or <c>with</c> (a brace alone). Words inside an answer's action belong to a notice
    /// shown later and do not count.
    /// </summary>
    private static bool GivesOwnWords(string statement, bool byVariable)
    {
        var open = new StringBuilder();
        for (var i = 0; i < statement.Length; i++)
        {
            var c = statement[i];
            if (c is '(' or '[' or '{')
            {
                open.Append(c);
            }
            else if (c is ')' or ']' or '}')
            {
                if (open.Length > 0)
                {
                    open.Length--;
                }
            }
            else if (GivesWords.Match(statement, i) is { Success: true } given && given.Index == i)
            {
                var brackets = open.ToString();
                var own = given.Value == "recorded:" ? !byVariable && brackets == "(" : brackets == (byVariable ? "{" : "({");
                if (own)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether the call at <paramref name="at"/> is a method's declaration rather than a call.</summary>
    private static bool IsDeclaration(string code, int at)
    {
        var lineStart = code.LastIndexOf('\n', Math.Max(0, at - 1)) + 1;
        return Regex.IsMatch(code[lineStart..at], @"\b(void|bool|string|Task)\s+$");
    }

    /// <summary>The index of <paramref name="what"/> outside any bracket of <paramref name="value"/>, from <paramref name="from"/>; -1 for none.</summary>
    private static int TopLevel(string value, string what, int from = 0)
    {
        var depth = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (depth == 0 && i >= from && string.CompareOrdinal(value, i, what, 0, what.Length) == 0)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The parts of <paramref name="value"/> between the separators outside any bracket.</summary>
    private static List<string> SplitTop(string value, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == separator && depth == 0)
            {
                parts.Add(value[start..i]);
                start = i + 1;
            }
        }

        parts.Add(value[start..]);
        return parts;
    }

    /// <summary>The line's number of an index in the normalized code, the file's own (<see cref="Normalized"/>).</summary>
    private static int Line(string code, int index) => code.AsSpan(0, index).Count('\n') + 1;
}
