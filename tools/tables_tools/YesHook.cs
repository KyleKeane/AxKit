using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tables;

/// <summary>
/// Records the maintainer's yes. Claude Code runs it after a tool and gives the record of the call as JSON: tool_name,
/// tool_input with the questions, tool_response with the same questions and the answers, an object from a question's
/// text to its answer. The answer is read from tool_response alone: the assistant writes tool_input, and could write a
/// yes there itself. A yes counts only for the one proposal whose question was asked whole in the form below and
/// alone in its call. The answer's own words are never written and never printed.
/// </summary>
public static class YesHook
{
    public const string Header = "Core";
    public const string NoLabel = "No, leave it as it is";
    public const string NoDescription = "Nothing is written.";
    public const string YesLabel = "Yes, make this change";
    public const string YesDescription = "The change is written as shown.";

    /// <summary>The most signs a question has.</summary>
    public const int LongestQuestion = 4000;

    private const string QuestionTool = "AskUserQuestion";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>A proposal that asks for a yes and was not written yet.</summary>
    private sealed record Waiting(string Id, byte[] Bytes, JsonElement Content, string Question);

    /// <summary>
    /// Reads the record and writes yes\P-....json for the proposal it answers. A yes that no change was written by yet
    /// counts only until the next question, whatever that asks. <paramref name="time"/> is the clock, the system's
    /// when none is given.
    /// </summary>
    public static void Run(Stream input, string folder, TimeProvider? time = null)
    {
        var record = ReadJson(ReadAll(input)) ?? throw new Fault("the record is not JSON");
        var tool = Text(Member(record, "tool_name")) ?? throw new Fault("the record names no tool");
        if (tool != QuestionTool)
        {
            return;
        }

        Links.Refuse(folder);
        TakeBack(folder);
        var proposals = Path.Combine(folder, "proposals");
        if (!Directory.Exists(proposals))
        {
            return;
        }

        if (Member(Member(record, "tool_input"), "questions") is not { ValueKind: JsonValueKind.Array } questions)
        {
            throw new Fault("the record holds no questions");
        }

        // A proposal at fault never keeps the answer to another from being recorded: the first is said at the end.
        var back = Member(Member(record, "tool_response"), "questions");
        var ofOurs = false;
        Fault? first = null;
        var waiting = new List<Waiting>();
        foreach (var file in Directory.EnumerateFiles(proposals, "P-*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                if (Read(file, folder) is { } one)
                {
                    waiting.Add(one);
                }
            }
            catch (Fault fault)
            {
                first ??= fault;
                ofOurs |= IsAsked(questions, file) || IsAsked(back, file);
            }
        }

        // A fault of Record is always of the question that was asked, so it goes straight out.
        var recorded = false;
        foreach (var same in waiting.GroupBy(one => one.Question, StringComparer.Ordinal))
        {
            recorded |= Record([.. same], questions, record, folder, time ?? TimeProvider.System);
        }

        if (first is not null)
        {
            throw new Fault(first.Message) { OfAnother = recorded || !ofOurs };
        }
    }

    /// <summary>Deletes every yes, and every no, that no change was written by yet.</summary>
    private static void TakeBack(string folder)
    {
        var answers = Path.Combine(folder, "yes");
        if (!Directory.Exists(answers))
        {
            return;
        }

        var left = false;
        foreach (var file in Directory.GetFiles(answers, "P-*.json").Where(file => !File.Exists(Path.Combine(folder, "used", Path.GetFileName(file)))))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception held) when (held is IOException or UnauthorizedAccessException)
            {
                left = true;
            }
        }

        if (left)
        {
            throw new Fault("an older yes could not be taken back");
        }
    }

    /// <summary>Whether a proposal at fault may be the one asked about: a question has its words, or our header where the file cannot say which.</summary>
    private static bool IsAsked(JsonElement? questions, string file)
    {
        var words = Text(Member(ReadJson(File.ReadAllBytes(file)), "question"));
        return questions is { ValueKind: JsonValueKind.Array } list
            && list.EnumerateArray().Any(one => Text(Member(one, "question")) is { } asked && (asked == words || Text(Member(one, "header")) == Header));
    }

    /// <summary>The proposal in the file; null when it asks for no yes, or its yes is used. A used yes has its file in used, written when the change is.</summary>
    private static Waiting? Read(string file, string folder)
    {
        var bytes = File.ReadAllBytes(file);
        var content = ReadJson(bytes) ?? throw new Fault("a proposal is not JSON");
        var id = ProposalName.Of(bytes);
        if (id is null || Path.GetFileName(file) != id + ".json" || Text(Member(content, "id")) != id)
        {
            throw new Fault("a proposal does not fit its name");
        }

        if (Text(Member(content, "question")) is not { } question || File.Exists(Path.Combine(folder, "used", id + ".json")))
        {
            return null;
        }

        if (question.Any(sign => sign is not ('\n' or (>= ' ' and <= '~'))))
        {
            throw new Fault("the question holds signs that are not allowed");
        }

        return question.Length <= LongestQuestion ? new Waiting(id, bytes, content, question) : throw new Fault("the question is too long");
    }

    /// <summary>Records the answer to one question, which the proposals given all ask; false when it was not asked.</summary>
    private static bool Record(Waiting[] proposals, JsonElement questions, JsonElement record, string folder, TimeProvider time)
    {
        var question = proposals[0].Question;
        var response = Member(record, "tool_response");
        var back = Member(response, "questions") is { ValueKind: JsonValueKind.Array } given ? given : default(JsonElement?);
        var asked = Asked(questions, question);
        var answered = back is { } list ? Asked(list, question) : [];
        if (asked.Length == 0 && answered.Length == 0)
        {
            return false;
        }

        if (proposals.Length > 1)
        {
            throw new Fault("two proposals ask the same question");
        }

        if (questions.GetArrayLength() != 1 || back?.GetArrayLength() > 1)
        {
            throw new Fault("the question was not asked alone");
        }

        var whole = Whole(question);
        if (asked.Length == 1 && !JsonElement.DeepEquals(asked[0], whole))
        {
            throw new Fault("the question was asked in another form");
        }

        if (asked.Length != 1 || answered.Length != 1 || !JsonElement.DeepEquals(answered[0], whole))
        {
            throw new Fault("the question answered is not the question asked");
        }

        var answer = Member(Member(response, "answers"), question) ?? throw new Fault("the record holds no answer to the question");
        var proposal = proposals[0];
        var noted = HoldsSomething(Member(response, "annotations")) || HoldsSomething(Member(Member(record, "tool_input"), "annotations"));

        Write(Path.Combine(folder, "yes", proposal.Id + ".json"),
            Text(answer) == YesLabel && !noted ? Yes(proposal, folder, time) : new JsonObject { ["id"] = proposal.Id, ["answer"] = "no" });
        return true;
    }

    private static JsonObject Yes(Waiting proposal, string folder, TimeProvider time)
    {
        if (Member(proposal.Content, "needs") is not { ValueKind: JsonValueKind.Array } needs || needs.GetArrayLength() == 0
            || needs.EnumerateArray().Any(need => string.IsNullOrWhiteSpace(Text(need))))
        {
            throw new Fault("the proposal does not say what it opens");
        }

        var opened = needs.EnumerateArray().Select(need => need.GetString()!).Order(StringComparer.Ordinal).ToArray();
        var id = "Y" + proposal.Id[1..];
        var digest = Digest.Of(proposal.Bytes);
        var date = time.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var signature = new Keys(folder).Sign(Keys.ForYes, Signed.Yes(id, proposal.Id, digest, date, opened));
        return new JsonObject
        {
            ["id"] = id,
            ["proposal"] = proposal.Id,
            ["digest"] = digest,
            ["date"] = date,
            ["opened"] = new JsonArray([.. opened.Select(one => JsonValue.Create(one))]),
            ["answer"] = "yes",
            ["signature"] = signature,
        };
    }

    /// <summary>The one form a proposal's question is asked in; a member more or less, or another sign, is another form.</summary>
    private static JsonElement Whole(string question) => JsonSerializer.SerializeToElement(new JsonObject
    {
        ["question"] = question,
        ["header"] = Header,
        ["multiSelect"] = false,
        ["options"] = new JsonArray(
            new JsonObject { ["label"] = NoLabel, ["description"] = NoDescription },
            new JsonObject { ["label"] = YesLabel, ["description"] = YesDescription }),
    });

    /// <summary>The questions with this text, sign for sign.</summary>
    private static JsonElement[] Asked(JsonElement questions, string question) =>
        [.. questions.EnumerateArray().Where(one => Text(Member(one, "question")) == question)];

    /// <summary>Whether a member is there and is more than an empty one: a note beside the answer can say anything, so it is no plain yes.</summary>
    private static bool HoldsSomething(JsonElement? member) => member is { } there && there.ValueKind switch
    {
        JsonValueKind.Null => false,
        JsonValueKind.Object => there.EnumerateObject().Any(),
        JsonValueKind.Array => there.GetArrayLength() > 0,
        JsonValueKind.String => there.GetString()!.Length > 0,
        _ => true,
    };

    /// <summary>Written whole beside its place and then moved there, so that half a yes is never read.</summary>
    private static void Write(string file, JsonObject content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".new", content.ToJsonString(Indented) + "\n");
        File.Move(file + ".new", file, overwrite: true);
    }

    private static byte[] ReadAll(Stream input)
    {
        using var bytes = new MemoryStream();
        input.CopyTo(bytes);
        return bytes.ToArray();
    }

    /// <summary>The JSON, a byte order mark before it allowed; null when it is none. The reader's own message quotes the text, so it goes no further.</summary>
    private static JsonElement? ReadJson(byte[] bytes)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes.AsMemory(bytes is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0));
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static JsonElement? Member(JsonElement? of, string name) =>
        of is { ValueKind: JsonValueKind.Object } whole && whole.TryGetProperty(name, out var member) ? member : null;

    private static string? Text(JsonElement? element) => element is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;
}
