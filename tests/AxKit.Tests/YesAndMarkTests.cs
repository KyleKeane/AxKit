using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/tables_tools</c>, the writer of the core, built into a folder of its own: the digest of a file, the signed
/// texts of a yes and of a mark, the two keys, and the hook that records the maintainer's answer. Each test has a folder and
/// keys of its own; the folder of the real keys is never touched.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class YesAndMarkTests(YesAndMarkTests.Built built) : IClassFixture<YesAndMarkTests.Built>, IDisposable
{
    private const string YesLabel = "Yes, make this change";
    private const string NoLabel = "No, leave it as it is";
    private const string Question = "The rule of the line ends. Was: \"one\". Is: \"two\". Why: it reads better.";
    private const string Proposal = "P-0123456789ab";
    private const string AnyDigest = "aaaabbbbccccddddeeeeffff0000111122223333444455556666777788889999";

    private static readonly string Root = SourceTexts.RepositoryRoot();

    private readonly TempFolder _folder = new("yes-and-mark");

    public void Dispose() => _folder.Dispose();

    /// <summary>The writer built once for the class, its code loaded from the bytes so that the folder can be deleted.</summary>
    public sealed class Built : IDisposable
    {
        private readonly TempFolder _folder = new("tables-tools");
        private readonly Assembly _code;

        public Built()
        {
            var start = new ProcessStartInfo("dotnet");
            foreach (var argument in new[] { "build", Path.Combine(Root, "tools", "tables_tools", "Tables.csproj"), "-c", "Release", "--artifacts-path", _folder.Path, "--nologo", "-v", "q", "--disable-build-servers" })
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.True(result.ExitCode == 0, result.Printed + result.Error);
            var folder = Path.Combine(_folder.Path, "bin", "Tables", "release");
            Program = Path.Combine(folder, "Tables.exe");
            _code = Assembly.Load(File.ReadAllBytes(Path.Combine(folder, "Tables.dll")));
        }

        public string Program { get; }

        public string Digest(byte[] bytes) => (string)Call("Digest", "Of", bytes)!;

        public string Yes(string id, string proposal, string digest, string date, params string[] opened) => (string)Call("Signed", "Yes", id, proposal, digest, date, opened)!;

        public string Mark(string path, string digest, int number, string? yes) => (string)Call("Signed", "Mark", path, digest, number, yes)!;

        public string? NameOf(string content) => (string?)Call("ProposalName", "Of", Encoding.UTF8.GetBytes(content));

        public byte[] Open(byte[] closed) => (byte[])Call("WindowsProtection", "Open", closed)!;

        /// <summary>New keys in the folder, as their rows of the trusted keys: the yes's, then the mark's.</summary>
        public object[] MakeKeys(string folder) => (object[])Member("Keys", "Make").Invoke(Keys(folder), null)!;

        public string Sign(string folder, string use, string text) => (string)Member("Keys", "Sign").Invoke(Keys(folder), [use, text])!;

        /// <summary>The id of the key that fits, or null.</summary>
        public string? Verify(string use, string text, string signature, params object[] trusted)
        {
            var rows = Array.CreateInstance(Type("PublicKey"), trusted.Length);
            trusted.CopyTo(rows, 0);
            return (string?)Call("Keys", "Verify", use, text, signature, rows);
        }

        public object[] Trusted(string text) => (object[])Call("Keys", "Trusted", text)!;

        /// <summary>The hook run in this process, by a clock of the test's.</summary>
        public void Hook(string record, string folder, TimeProvider time) => Call("YesHook", "Run", new MemoryStream(Encoding.UTF8.GetBytes(record)), folder, time);

        public static string IdOf(object key) => (string)key.GetType().GetProperty("Id")!.GetValue(key)!;

        public void Dispose() => _folder.Dispose();

        private object Keys(string folder) => Activator.CreateInstance(Type("Keys"), folder)!;

        private Type Type(string name) => _code.GetType("Tables." + name, throwOnError: true)!;

        private MethodInfo Member(string type, string name) => Type(type).GetMethod(name) ?? throw new InvalidOperationException($"{type} has no {name}.");

        private object? Call(string type, string name, params object?[] arguments) => Member(type, name).Invoke(null, arguments);
    }

    [Fact]
    public void One_content_has_one_digest_whatever_its_line_ends_and_one_sign_more_gives_another()
    {
        var withLf = Encoding.UTF8.GetBytes("one\ntwo\n");
        var expected = Convert.ToHexStringLower(SHA256.HashData(withLf));
        Assert.Equal(expected, built.Digest(withLf));
        Assert.Equal(expected, built.Digest(Encoding.UTF8.GetBytes("one\r\ntwo\r\n")));
        Assert.Equal(expected, built.Digest([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("one\r\ntwo\n")]));
        Assert.NotEqual(expected, built.Digest(Encoding.UTF8.GetBytes("one\ntwo.\n")));
        Assert.NotEqual(expected, built.Digest(Encoding.UTF8.GetBytes("one\rtwo\n")));
        Assert.NotEqual(expected, built.Digest([.. withLf, 0xEF, 0xBB, 0xBF]));
    }

    [Fact]
    public void A_yes_verifies_and_changed_by_one_sign_or_with_another_key_it_does_not()
    {
        var text = built.Yes("Y-1", Proposal, AnyDigest, "2027-01-02", "change rules:git", "add decisions:D-1200");
        Assert.Equal($"axkit core yes 1\nY-1\n{Proposal}\n{AnyDigest}\n2027-01-02\nadd decisions:D-1200\nchange rules:git", text);
        OnlyItsOwnKeyAndTextFit("yes", "mark", text,
        [
            built.Yes("Y-2", Proposal, AnyDigest, "2027-01-02", "change rules:git", "add decisions:D-1200"),
            built.Yes("Y-1", Proposal + "c", AnyDigest, "2027-01-02", "change rules:git", "add decisions:D-1200"),
            built.Yes("Y-1", Proposal, "b" + AnyDigest[1..], "2027-01-02", "change rules:git", "add decisions:D-1200"),
            built.Yes("Y-1", Proposal, AnyDigest, "2027-01-03", "change rules:git", "add decisions:D-1200"),
            built.Yes("Y-1", Proposal, AnyDigest, "2027-01-02", "change rules:git", "add decisions:D-1201"),
            built.Yes("Y-1", Proposal, AnyDigest, "2027-01-02", "change rules:git"),
        ]);
    }

    [Fact]
    public void A_mark_verifies_and_changed_by_one_sign_or_with_another_key_it_does_not()
    {
        var text = built.Mark("spec/map.json", AnyDigest, 1, "Y-1");
        Assert.Equal($"axkit core mark 1\nspec/map.json\n{AnyDigest}\n1\nY-1", text);
        Assert.Equal($"axkit core mark 1\nspec/map.json\n{AnyDigest}\n1\n-", built.Mark("spec/map.json", AnyDigest, 1, null));
        OnlyItsOwnKeyAndTextFit("mark", "yes", text,
        [
            built.Mark("spec/map.jsom", AnyDigest, 1, "Y-1"),
            built.Mark("spec/map.json", "b" + AnyDigest[1..], 1, "Y-1"),
            built.Mark("spec/map.json", AnyDigest, 2, "Y-1"),
            built.Mark("spec/map.json", AnyDigest, 1, "Y-2"),
            built.Mark("spec/map.json", AnyDigest, 1, null),
        ]);
    }

    [Fact]
    public void A_part_with_a_line_end_is_never_signed()
    {
        Assert.Throws<TargetInvocationException>(() => built.Yes("Y-1", Proposal, AnyDigest, "2027-01-02", "add decisions:D-1\nadd decisions:D-2"));
        Assert.Throws<TargetInvocationException>(() => built.Mark("a\rb", AnyDigest, 1, null));
    }

    [Fact]
    public void The_keys_are_made_once_each_shown_with_its_use_and_for_the_current_user_alone()
    {
        var first = Run([], "make-key");
        Assert.Equal(0, first.ExitCode);
        Assert.Equal(["use", "public", "id", "use", "public", "id"], first.Printed.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(':')[0]));
        Assert.Contains("use: yes", first.Printed, StringComparison.Ordinal);
        Assert.Contains("use: mark", first.Printed, StringComparison.Ordinal);
        foreach (var name in new[] { "yes.key", "mark.key" })
        {
            var access = new FileInfo(Path.Combine(_folder.Path, name)).GetAccessControl();
            Assert.True(access.AreAccessRulesProtected);
            var rule = Assert.Single(access.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>());
            Assert.Equal(WindowsIdentity.GetCurrent().User, rule.IdentityReference);
        }

        foreach (var (stays, goes) in new[] { ("yes.key", "none"), ("yes.key", "mark.key"), ("mark.key", "yes.key") })
        {
            var (kept, other) = (Path.Combine(_folder.Path, stays), Path.Combine(_folder.Path, goes));
            var (before, gone) = (File.ReadAllBytes(kept), File.Exists(other) ? File.ReadAllBytes(other) : null);
            File.Delete(other);
            var second = Run([], "make-key");
            Assert.Equal((1, ""), (second.ExitCode, second.Printed));
            Assert.Equal("No key was made: there is a key already, and a second one is not made.", second.Error.Trim());
            Assert.Equal(before, File.ReadAllBytes(kept));
            Assert.False(File.Exists(other));
            if (gone is not null)
            {
                File.WriteAllBytes(other, gone);
            }
        }
    }

    [Fact]
    public void A_proposals_name_is_the_digest_of_everything_but_its_id()
    {
        const string rest = "{\"title\":\"one\",,\"question\":\"two\"}";
        var name = "P-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rest)))[..12];
        Assert.Equal(name, built.NameOf("{\"title\":\"one\",\"id\":\"\",\"question\":\"two\"}"));
        Assert.Equal(name, built.NameOf("{\"title\":\"one\",\"id\":\"P-any\",\"question\":\"two\"}"));
        Assert.Equal(name, built.NameOf("\uFEFF{\"title\":\"one\",\"id\" : \"P-any\",\"question\":\"two\"}"));
        Assert.NotEqual(name, built.NameOf("{\"title\":\"one\",\"id\":\"P-any\",\"question\":\"two.\"}"));
        // An id deeper down is content, and a second one could hide what it says.
        Assert.NotEqual(built.NameOf("{\"row\":{\"id\":\"D-1\"}}"), built.NameOf("{\"row\":{\"id\":\"D-2\"}}"));
        Assert.Null(built.NameOf("{\"id\":\"a\",\"id\":\"b\"}"));
        Assert.Null(built.NameOf("[]"));
        Assert.Null(built.NameOf("{"));
    }

    [Fact]
    public void The_right_question_answered_yes_writes_a_yes_that_verifies()
    {
        var keys = built.MakeKeys(_folder.Path);
        var id = Propose();
        Recorded(Hook(Call(Question, YesLabel)));

        var yes = Kept(id)!;
        Assert.Equal(["id", "proposal", "digest", "date", "opened", "answer", "signature"], yes.Select(member => member.Key));
        Assert.Equal("yes", (string?)yes["answer"]);
        Assert.Equal("Y" + id[1..], (string?)yes["id"]);
        Assert.Equal(id, (string?)yes["proposal"]);
        Assert.Equal(built.Digest(File.ReadAllBytes(ProposalFile(id))), (string?)yes["digest"]);
        Assert.True(DateOnly.TryParseExact((string?)yes["date"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
        string[] opened = [.. yes["opened"]!.AsArray().Select(one => (string)one!)];
        Assert.Equal(["add decisions:D-1200", "change rules:git"], opened);
        var text = string.Join('\n', ["axkit core yes 1", (string)yes["id"]!, id, (string)yes["digest"]!, (string)yes["date"]!, .. opened]);
        Assert.Equal(Built.IdOf(keys[0]), built.Verify("yes", text, (string)yes["signature"]!, keys));
        Assert.Null(built.Verify("mark", text, (string)yes["signature"]!, keys));
    }

    /// <summary>Half past eleven in the evening of 2 January in UTC is the morning of 3 January in Tokyo.</summary>
    [Fact]
    public void The_date_of_a_yes_is_the_day_in_UTC()
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        var clock = new ClockIn("Tokyo Standard Time", new DateTimeOffset(2027, 1, 2, 23, 30, 0, TimeSpan.Zero));
        Assert.Equal(3, clock.GetLocalNow().Day);
        built.Hook(Call(Question, YesLabel).ToJsonString(), _folder.Path, clock);
        Assert.Equal("2027-01-02", (string?)Kept(id)!["date"]);
    }

    private sealed class ClockIn(string zone, DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(zone);

        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>A yes counts until the next question alone, whatever becomes of that one.</summary>
    [Theory]
    [InlineData("the question in another form", "The yes was not recorded: the question was asked in another form.")]
    [InlineData("two proposals with one question", "The yes was not recorded: two proposals ask the same question.")]
    [InlineData("a question of something else", "")]
    [InlineData("a question with one sign more", "")]
    [InlineData("the proposal changed by a byte", "The yes was not recorded: a proposal does not fit its name.")]
    [InlineData("a record with no questions", "The yes was not recorded: the record holds no questions.")]
    [InlineData("the folder proposals gone", "")]
    public void A_signed_yes_is_gone_after_the_next_question(string next, string line)
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        Recorded(Hook(Call(Question, YesLabel)));
        Assert.NotNull((string?)Kept(id)!["signature"]);

        var call = Call(Question, YesLabel);
        switch (next)
        {
            case "the question in another form":
                call["tool_input"]!["questions"]![0]!["header"] = "Other";
                break;
            case "two proposals with one question":
                Propose(needs: ["change rules:keys"]);
                break;
            case "a question of something else":
                call = JsonNode.Parse(call.ToJsonString().Replace("\"Core\"", "\"Colour\"", StringComparison.Ordinal))!.AsObject();
                call["tool_input"]!["questions"]![0]!["question"] = "Which colour?";
                call["tool_response"]!["questions"]![0]!["question"] = "Which colour?";
                break;
            case "a question with one sign more":
                call = Call(Question + ".", YesLabel);
                break;
            case "the proposal changed by a byte":
                File.AppendAllText(ProposalFile(id), " ");
                break;
            case "a record with no questions":
                call["tool_input"]!.AsObject().Remove("questions");
                break;
            default:
                Directory.Delete(Path.Combine(_folder.Path, "proposals"), recursive: true);
                break;
        }

        var result = Hook(call);
        Assert.Equal((line.Length == 0 ? 0 : 2, "", line), (result.ExitCode, result.Printed, result.Error.Trim()));
        NothingIsKept();
    }

    [Fact]
    public void An_older_yes_that_cannot_be_deleted_is_a_fault_and_nothing_is_recorded()
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        Recorded(Hook(Call(Question, YesLabel)));
        var other = Propose("Another question?");
        using (File.Open(Path.Combine(_folder.Path, "yes", id + ".json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            IsAFault(Hook(Call("Another question?", YesLabel)), "an older yes could not be taken back");
        }

        Assert.Null(Kept(other));
    }

    [Fact]
    public void A_yes_in_the_input_alone_is_a_fault_and_writes_nothing()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        var call = Call(Question, YesLabel);
        call["tool_input"]!["answers"] = call["tool_response"]!["answers"]!.DeepClone();
        call["tool_response"]!.AsObject().Remove("answers");
        IsAFault(Hook(call), "the record holds no answer to the question");
        NothingIsKept();

        call.Remove("tool_response");
        IsAFault(Hook(call), "the question answered is not the question asked");
        NothingIsKept();
    }

    [Fact]
    public void A_yes_in_the_input_beside_a_no_in_the_response_is_a_no()
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        var call = Call(Question, NoLabel);
        call["tool_input"]!["answers"] = new JsonObject { [Question] = YesLabel };
        Recorded(Hook(call));
        ItIsANo(id);
    }

    [Fact]
    public void The_newest_answer_stands_until_the_yes_is_used()
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        Recorded(Hook(Call(Question, NoLabel)));
        ItIsANo(id);
        Recorded(Hook(Call(Question, YesLabel)));
        Assert.Equal("yes", (string?)Kept(id)!["answer"]);
        Recorded(Hook(Call(Question, NoLabel)));
        ItIsANo(id);

        Recorded(Hook(Call(Question, YesLabel)));
        var yes = Kept(id)!.ToJsonString();
        _folder.File($@"used\{id}.json", "{}");
        Recorded(Hook(Call(Question, NoLabel)));
        Assert.Equal(yes, Kept(id)!.ToJsonString());
    }

    [Theory]
    [InlineData("zebra-words of his own")]
    [InlineData("Yes, make this change, zebra-words")]
    [InlineData("yes, make this change zebra-words")]
    public void Free_words_are_a_no_and_are_kept_nowhere(string words)
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        Recorded(Hook(Call(Question, words)));
        ItIsANo(id);
        Assert.All(Directory.EnumerateFiles(_folder.Path, "*", SearchOption.AllDirectories),
            file => Assert.DoesNotContain("zebra-words", Encoding.UTF8.GetString(File.ReadAllBytes(file)), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("tool_response", "{\"any\":{\"notes\":\"only the first half\"}}", false)]
    [InlineData("tool_response", "{\"any\":{}}", false)]
    [InlineData("tool_response", "\"words\"", false)]
    [InlineData("tool_input", "[\"words\"]", false)]
    [InlineData("tool_response", "{}", true)]
    [InlineData("tool_response", "null", true)]
    public void A_yes_with_a_note_beside_it_is_a_no(string side, string annotations, bool isYes)
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        var call = Call(Question, YesLabel);
        call[side]!["annotations"] = JsonNode.Parse(annotations);
        Recorded(Hook(call));
        Assert.Equal(isYes ? "yes" : "no", (string?)Kept(id)!["answer"]);
    }

    [Fact]
    public void A_question_that_differs_by_one_space_writes_nothing()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        Recorded(Hook(Call(Question + " ", YesLabel)));
        NothingIsKept();
    }

    /// <summary>Each change of one thing of our question, made in the call and in the result alike, or in the result alone.</summary>
    [Theory]
    [InlineData("\"Yes, make this change\"}", "\"Yes, make this change.\"}")]
    [InlineData("\"No, leave it as it is\"", "\"No\"")]
    [InlineData("The change is written as shown.", "Nothing is written.")]
    [InlineData("Nothing is written.", "")]
    [InlineData("\"header\":\"Core\"", "\"header\":\"The core\"")]
    [InlineData("\"multiSelect\":false", "\"multiSelect\":true")]
    [InlineData("\"multiSelect\":false,", "")]
    [InlineData("\"options\":[", "\"options\":[{\"description\":\"\",\"label\":\"Later\"},")]
    public void Our_question_in_another_form_is_a_fault(string was, string now)
    {
        built.MakeKeys(_folder.Path);
        Propose();
        var text = Call(Question, YesLabel).ToJsonString();
        var changed = text.Replace(was, now, StringComparison.Ordinal);
        Assert.NotEqual(text, changed);
        IsAFault(Hook(JsonNode.Parse(changed)!.AsObject()), "the question was asked in another form");
        NothingIsKept();

        var resultAlone = Call(Question, YesLabel);
        resultAlone["tool_response"] = JsonNode.Parse(changed)!["tool_response"]!.DeepClone();
        IsAFault(Hook(resultAlone), "the question answered is not the question asked");
        NothingIsKept();
    }

    [Fact]
    public void The_two_answers_in_the_other_order_are_another_form()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        var call = Call(Question, YesLabel);
        foreach (var side in new[] { "tool_input", "tool_response" })
        {
            var options = call[side]!["questions"]![0]!["options"]!.AsArray();
            var first = options[0]!;
            options.RemoveAt(0);
            options.Add(first);
        }

        IsAFault(Hook(call), "the question was asked in another form");
        NothingIsKept();
    }

    [Fact]
    public void Our_question_on_one_side_alone_is_a_fault()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        foreach (var side in new[] { "tool_input", "tool_response" })
        {
            var call = Call(Question, YesLabel);
            call[side]!["questions"]![0]!["question"] = Question + " ";
            IsAFault(Hook(call), "the question answered is not the question asked");
        }

        NothingIsKept();
    }

    [Fact]
    public void Our_question_with_another_beside_it_or_twice_is_a_fault()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        IsAFault(Hook(Filled(TwoQuestions, Question, YesLabel)), "the question was not asked alone");
        foreach (var side in new[] { "tool_input", "tool_response" })
        {
            var twice = Call(Question, YesLabel);
            twice[side]!["questions"]!.AsArray().Add(twice[side]!["questions"]![0]!.DeepClone());
            IsAFault(Hook(twice), "the question was not asked alone");
        }

        NothingIsKept();
    }

    [Fact]
    public void Two_open_proposals_with_one_question_get_no_yes_and_keep_no_other_from_its_own()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        Propose(needs: ["change rules:keys"]);
        IsAFault(Hook(Call(Question, YesLabel)), "two proposals ask the same question");
        NothingIsKept();

        var other = Propose("Another question?");
        Recorded(Hook(Call("Another question?", YesLabel)));
        Assert.Equal(other + ".json", Path.GetFileName(Assert.Single(Directory.EnumerateFiles(Path.Combine(_folder.Path, "yes")))));
    }

    [Fact]
    public void A_proposal_that_does_not_fit_its_name_gets_no_yes()
    {
        built.MakeKeys(_folder.Path);
        var id = Propose();
        var right = File.ReadAllText(ProposalFile(id));
        string[] wrong = [right.Replace("rules:git", "rules:all", StringComparison.Ordinal), right.Replace(id, "P-000000000000", StringComparison.Ordinal), right.Replace($",\"id\":\"{id}\"", "", StringComparison.Ordinal)];
        foreach (var text in wrong)
        {
            Assert.NotEqual(right, text);
            File.WriteAllText(ProposalFile(id), text);
            IsAFault(Hook(Call(Question, YesLabel)), "a proposal does not fit its name");
        }

        File.Delete(ProposalFile(id));
        _folder.File(@"proposals\P-000000000000.json", right);
        IsAFault(Hook(Call(Question, YesLabel)), "a proposal does not fit its name");
        NothingIsKept();
    }

    [Theory]
    [InlineData("A dash \u2013 here?", "the question holds signs that are not allowed")]
    [InlineData("A hidden \u200B sign?", "the question holds signs that are not allowed")]
    [InlineData("A tab\there?", "the question holds signs that are not allowed")]
    [InlineData("Two\r\nlines?", "the question holds signs that are not allowed")]
    [InlineData(null, "the question is too long")]
    public void A_question_of_other_signs_or_too_many_is_a_fault(string? question, string kind)
    {
        built.MakeKeys(_folder.Path);
        question ??= new string('a', 4001);
        Propose(question);
        IsAFault(Hook(Call(question, YesLabel)), kind);
        NothingIsKept();
    }

    [Fact]
    public void A_question_of_4000_signs_with_line_feeds_is_asked()
    {
        built.MakeKeys(_folder.Path);
        var question = "One\n" + new string('a', 3996);
        var id = Propose(question);
        Recorded(Hook(Call(question, YesLabel)));
        Assert.Equal("yes", (string?)Kept(id)!["answer"]);
    }

    [Theory]
    [InlineData("the proposal does not say what it opens")]
    [InlineData("the proposal does not say what it opens", "")]
    [InlineData("a part of the signed text has a line end", "add decisions:D-1\nadd decisions:D-2")]
    public void A_proposal_that_opens_nothing_or_two_in_one_gets_no_yes(string kind, params string[] needs)
    {
        built.MakeKeys(_folder.Path);
        Propose(needs: needs);
        IsAFault(Hook(Call(Question, YesLabel)), kind);
        NothingIsKept();
    }

    [Fact]
    public void A_proposal_without_its_list_of_what_it_opens_gets_no_yes()
    {
        built.MakeKeys(_folder.Path);
        Write(new JsonObject { ["question"] = Question });
        IsAFault(Hook(Call(Question, YesLabel)), "the proposal does not say what it opens");
        NothingIsKept();
    }

    [Fact]
    public void A_link_in_the_folder_or_the_folder_itself_is_a_fault()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        var elsewhere = Directory.CreateDirectory(Path.Combine(_folder.Path, "..", Path.GetFileName(_folder.Path) + "-elsewhere")).FullName;
        try
        {
            var link = Path.Combine(_folder.Path, "yes");
            Junction(link, elsewhere);
            IsAFault(Hook(Call(Question, YesLabel)), "a folder or a file of the core is a link");
            Directory.Delete(link);
            Assert.Empty(Directory.EnumerateFileSystemEntries(elsewhere));

            var whole = Path.Combine(elsewhere, "core");
            Junction(whole, _folder.Path);
            IsAFault(RunIn(whole, [Call(Question, YesLabel).ToJsonString()], "yes-hook"), "a folder or a file of the core is a link");
            Assert.Equal("No key was made: a folder or a file of the core is a link.", RunIn(whole, [], "make-key").Error.Trim());
            Directory.Delete(whole);
            NothingIsKept();
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    /// <summary>The recorded calls of the question tool, whose own questions have other answers than the two: none is a yes, even to a proposal that asks the same words.</summary>
    [Theory]
    [InlineData("question.jsonl", "the question was asked in another form")]
    [InlineData("two-questions.jsonl", "the question was not asked alone")]
    public void A_recorded_call_of_another_question_writes_nothing(string fixture, string kind)
    {
        built.MakeKeys(_folder.Path);
        var input = RecordedInput(fixture);
        var asked = (string)input["questions"]![0]!["question"]!;
        var response = input.DeepClone();
        response["answers"] = new JsonObject { [asked] = YesLabel };
        var call = new JsonObject { ["tool_name"] = "AskUserQuestion", ["tool_input"] = input, ["tool_response"] = response };
        Propose();
        Recorded(Hook(call));
        NothingIsKept();

        Propose(asked);
        IsAFault(Hook(call), kind);
        NothingIsKept();
    }

    [Fact]
    public void Broken_JSON_is_a_fault_in_one_line_and_writes_nothing()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        IsAFault(Run(["{ \"tool_name\": zebra-words"], "yes-hook"), "the record is not JSON");
        NothingIsKept();
    }

    [Fact]
    public void Another_tool_does_nothing()
    {
        built.MakeKeys(_folder.Path);
        Propose();
        var call = Call(Question, YesLabel);
        call["tool_name"] = "Write";
        Recorded(Hook(call));
        NothingIsKept();
    }

    [Fact]
    public void A_yes_without_a_key_or_without_an_answer_is_a_fault()
    {
        Propose();
        IsAFault(Hook(Call(Question, YesLabel)), "there is no key");
        NothingIsKept();

        var call = Call(Question, YesLabel);
        call["tool_response"]!["answers"] = new JsonObject();
        IsAFault(Hook(call), "the record holds no answer to the question");
        NothingIsKept();
    }

    [Fact]
    public void A_damaged_proposal_is_a_fault_and_keeps_no_other_from_its_yes()
    {
        built.MakeKeys(_folder.Path);
        _folder.File(@"proposals\P-000000000000.json", "{");
        var id = Propose();
        IsOfAnother(Hook(Call(Question, YesLabel)), "a proposal is not JSON");
        Assert.Equal("yes", (string?)Kept(id)!["answer"]);

        // Nothing of ours was asked: the recorded colour question.
        var input = RecordedInput("question.jsonl");
        IsOfAnother(Hook(new JsonObject { ["tool_name"] = "AskUserQuestion", ["tool_input"] = input }), "a proposal is not JSON");

        // Ours was asked, and the one proposal there cannot say whether it was this.
        File.Delete(ProposalFile(id));
        IsAFault(Hook(Call(Question, YesLabel)), "a proposal is not JSON");
        NothingIsKept();
    }

    /// <summary>core.ps1 beside a changed source that would not even compile: it has no hook, and nothing is built.</summary>
    [Fact]
    public void The_hook_does_not_go_through_the_script()
    {
        var script = _folder.File(@"repository\tools\tables_tools\core.ps1", File.ReadAllText(Path.Combine(Root, "tools", "tables_tools", "core.ps1")));
        _folder.File(@"repository\tools\tables_tools\Tables.csproj", File.ReadAllText(Path.Combine(Root, "tools", "tables_tools", "Tables.csproj")));
        _folder.File(@"repository\tools\tables_tools\YesHook.cs", "changed, and no C#");
        var result = Ended(new ProcessStartInfo("powershell.exe"), ["{}"], "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "yes-hook", "--folder", _folder.Path);
        Assert.Equal((2, "", "The hook starts the installed program itself."), (result.ExitCode, result.Printed, result.Error.Trim()));
        Assert.Equal(["Tables.csproj", "YesHook.cs", "core.ps1"],
            Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(script)!).Select(one => Path.GetFileName(one)!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void No_output_and_no_file_holds_a_private_key()
    {
        var results = new List<ProcessResult> { Run([], "make-key"), Run([], "make-key") };
        Propose();
        results.Add(Hook(Call(Question, NoLabel)));
        results.Add(Hook(Call(Question, YesLabel)));
        results.Add(Run(["{"], "yes-hook"));
        results.Add(Run([], "sign"));
        results.Add(ProcessRun.Run(new ProcessStartInfo(built.Program), [], ScriptLimit.ForOneStart));
        results.Add(ProcessRun.Run(new ProcessStartInfo(built.Program, "help"), [], ScriptLimit.ForOneStart));
        Assert.Equal([0, 1, 0, 0, 2, 2, 2, 0], results.Select(result => result.ExitCode));
        var texts = results.Select(result => result.Printed + result.Error)
            .Concat(Directory.EnumerateFiles(_folder.Path, "*", SearchOption.AllDirectories).Select(file => Encoding.Latin1.GetString(File.ReadAllBytes(file))))
            .ToList();

        foreach (var name in new[] { "yes.key", "mark.key" })
        {
            var open = built.Open(File.ReadAllBytes(Path.Combine(_folder.Path, name)));
            using var key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(open, out _);
            var secret = key.ExportParameters(includePrivateParameters: true).D!;
            string[] forms = [Convert.ToBase64String(open), Convert.ToHexString(open), Convert.ToBase64String(secret), Convert.ToHexString(secret)];
            Assert.Contains(Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), results[0].Printed, StringComparison.Ordinal);
            Assert.All(texts, text => Assert.All(forms, form => Assert.DoesNotContain(form, text, StringComparison.OrdinalIgnoreCase)));
            Assert.All(texts, text => Assert.DoesNotContain(Encoding.Latin1.GetString(secret), text, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void The_trusted_keys_read_as_a_list()
    {
        _ = built.Trusted(File.ReadAllText(Path.Combine(Root, "tools", "tables_tools", "trusted-keys.json")));
    }

    [Fact]
    public void Two_trusted_keys_one_of_each_use_are_read_as_they_are_written()
    {
        var keys = built.MakeKeys(_folder.Path);
        string[] rows = [.. keys.Select(key => $$"""{ "id": "{{Value(key, "Id")}}", "use": "{{Value(key, "Use")}}", "public": "{{Value(key, "Public")}}", "from": "2027-01-02", "until": null }""")];
        var read = built.Trusted($$"""{ "keys": [ {{string.Join(", ", rows)}} ] }""");
        Assert.Equal(["yes", "mark"], read.Select(key => Value(key, "Use")));
        foreach (var (made, back) in keys.Zip(read))
        {
            Assert.Equal((Value(made, "Id"), Value(made, "Public"), "2027-01-02", null), (Value(back, "Id"), Value(back, "Public"), Value(back, "From"), Value(back, "Until")));
        }

        var signature = built.Sign(_folder.Path, "mark", "text");
        Assert.Equal(Value(keys[1], "Id"), built.Verify("mark", "text", signature, read));
        Assert.Throws<TargetInvocationException>(() => built.Trusted($$"""{ "keys": [ {{rows[0].Replace("\"yes\"", "\"any\"", StringComparison.Ordinal)}} ] }"""));
        Assert.Throws<TargetInvocationException>(() => built.Trusted("""{ "keys": [ { "id": "a" } ] }"""));

        static string? Value(object key, string name) => (string?)key.GetType().GetProperty(name)!.GetValue(key);
    }

    /// <summary>A folder where the second key's file goes makes its making fail after the first is there.</summary>
    [Fact]
    public void When_the_second_key_fails_the_first_is_deleted_too()
    {
        var inTheWay = Directory.CreateDirectory(Path.Combine(_folder.Path, "mark.key"));
        var failed = Run([], "make-key");
        Assert.Equal((3, ""), (failed.ExitCode, failed.Printed));
        Assert.Equal(["mark.key"], Directory.EnumerateFileSystemEntries(_folder.Path).Select(Path.GetFileName));

        inTheWay.Delete();
        Assert.Equal(0, Run([], "make-key").ExitCode);
    }

    private void OnlyItsOwnKeyAndTextFit(string use, string otherUse, string text, string[] others)
    {
        var keys = built.MakeKeys(_folder.Path);
        var strangers = built.MakeKeys(Path.Combine(_folder.Path, "other"));
        var signature = built.Sign(_folder.Path, use, text);
        var id = Built.IdOf(keys[use == "yes" ? 0 : 1]);
        Assert.Equal(id, built.Verify(use, text, signature, keys));
        Assert.Equal(id, built.Verify(use, text, signature, [.. strangers, .. keys]));
        Assert.All(others, other => Assert.Null(built.Verify(use, other, signature, keys)));
        Assert.Null(built.Verify(otherUse, text, signature, keys));
        Assert.Null(built.Verify(use, text, built.Sign(_folder.Path, otherUse, text), keys));
        Assert.Null(built.Verify(use, text, signature, strangers));
        Assert.Null(built.Verify(use, text, signature));
        Assert.Null(built.Verify(use, text, "no signature", keys));
    }

    private string ProposalFile(string id) => Path.Combine(_folder.Path, "proposals", id + ".json");

    private string Propose(string question = Question, string[]? needs = null) => Write(new JsonObject
    {
        ["question"] = question,
        ["needs"] = new JsonArray([.. (needs ?? ["change rules:git", "add decisions:D-1200"]).Select(need => JsonValue.Create(need))]),
    });

    /// <summary>The proposal written under the name its content gives, counted here a second way: its id stands last, and the file without it ends in a comma and the bracket.</summary>
    private string Write(JsonObject content)
    {
        var rest = content.ToJsonString()[..^1] + ",";
        var id = "P-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rest + "}")))[..12];
        var file = ProposalFile(id);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"{rest}\"id\":\"{id}\"}}");
        return id;
    }

    /// <summary>A made record of a call with one question, in the form of Claude Code's own: the result has the answers and the questions again. QUESTION and ANSWER are filled in.</summary>
    private const string OneQuestion = """
        {
          "hook_event_name": "PostToolUse",
          "tool_name": "AskUserQuestion",
          "tool_input": {
            "questions": [
              { "header": "Core", "multiSelect": false, "options": [
                { "description": "Nothing is written.", "label": "No, leave it as it is" },
                { "description": "The change is written as shown.", "label": "Yes, make this change" } ], "question": "QUESTION" } ]
          },
          "tool_response": {
            "answers": { "QUESTION": "ANSWER" },
            "questions": [
              { "header": "Core", "multiSelect": false, "options": [
                { "description": "Nothing is written.", "label": "No, leave it as it is" },
                { "description": "The change is written as shown.", "label": "Yes, make this change" } ], "question": "QUESTION" } ]
          }
        }
        """;

    /// <summary>The same with a question of another matter before ours.</summary>
    private const string TwoQuestions = """
        {
          "hook_event_name": "PostToolUse",
          "tool_name": "AskUserQuestion",
          "tool_input": {
            "questions": [
              { "header": "Colour", "multiSelect": false, "options": [
                { "description": "Choose red", "label": "Red" },
                { "description": "Choose blue", "label": "Blue" } ], "question": "Which colour do you prefer?" },
              { "header": "Core", "multiSelect": false, "options": [
                { "description": "Nothing is written.", "label": "No, leave it as it is" },
                { "description": "The change is written as shown.", "label": "Yes, make this change" } ], "question": "QUESTION" } ]
          },
          "tool_response": {
            "answers": { "Which colour do you prefer?": "Red", "QUESTION": "ANSWER" },
            "questions": [
              { "header": "Colour", "multiSelect": false, "options": [
                { "description": "Choose red", "label": "Red" },
                { "description": "Choose blue", "label": "Blue" } ], "question": "Which colour do you prefer?" },
              { "header": "Core", "multiSelect": false, "options": [
                { "description": "Nothing is written.", "label": "No, leave it as it is" },
                { "description": "The change is written as shown.", "label": "Yes, make this change" } ], "question": "QUESTION" } ]
          }
        }
        """;

    private static JsonObject Call(string question, string answer) => Filled(OneQuestion, question, answer);

    private static JsonObject Filled(string record, string question, string answer) => JsonNode.Parse(record
        .Replace("\"QUESTION\"", JsonSerializer.Serialize(question), StringComparison.Ordinal)
        .Replace("\"ANSWER\"", JsonSerializer.Serialize(answer), StringComparison.Ordinal))!.AsObject();

    /// <summary>The input of the question tool's call, as a fixture recorded it.</summary>
    private static JsonNode RecordedInput(string fixture) =>
        File.ReadLines(Path.Combine(Root, "tests", "fixtures", "streams", fixture))
            .Select(line => JsonNode.Parse(line)!)
            .Single(line => (string?)line["k"] == "ask" && (string?)line["tool"] == "AskUserQuestion")["input"]!.DeepClone();

    private static void Junction(string link, string target)
    {
        var made = ProcessRun.Run(new ProcessStartInfo("cmd.exe", $"/d /c mklink /J \"{link}\" \"{target}\""), [], ScriptLimit.ForOneStart);
        Assert.True(made.ExitCode == 0, made.Printed + made.Error);
    }

    private ProcessResult Hook(JsonObject call) => Run([call.ToJsonString()], "yes-hook");

    private ProcessResult Run(IReadOnlyList<string> input, string word) => RunIn(_folder.Path, input, word);

    private ProcessResult RunIn(string folder, IReadOnlyList<string> input, string word) => Ended(new ProcessStartInfo(built.Program), input, word, "--folder", folder);

    private static ProcessResult Ended(ProcessStartInfo start, IReadOnlyList<string> input, params string[] arguments)
    {
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, input, ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the writer of the core did not end");
        return result;
    }

    private JsonObject? Kept(string id)
    {
        var file = Path.Combine(_folder.Path, "yes", id + ".json");
        return File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file))!.AsObject() : null;
    }

    private void ItIsANo(string id) => Assert.Equal($$"""{"id":"{{id}}","answer":"no"}""", Kept(id)!.ToJsonString());

    private void NothingIsKept() => Assert.True(!Directory.Exists(Path.Combine(_folder.Path, "yes")) || !Directory.EnumerateFileSystemEntries(Path.Combine(_folder.Path, "yes")).Any());

    private static void Recorded(ProcessResult result) => Assert.Equal((0, "", ""), (result.ExitCode, result.Printed, result.Error));

    private static void IsOfAnother(ProcessResult result, string kind) =>
        Assert.Equal((2, "", $"Another proposal is at fault: {kind}."), (result.ExitCode, result.Printed, result.Error.Trim()));

    private static void IsAFault(ProcessResult result, string kind) =>
        Assert.Equal((2, "", $"The yes was not recorded: {kind}."), (result.ExitCode, result.Printed, result.Error.Trim()));
}
