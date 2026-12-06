using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxChatLocal.Core;

/// <summary>
/// Everything axChatLocal remembers between runs (SPEC.md CH-8.3), in <c>%APPDATA%\AxKit\axChatLocal.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the window base's settings; the sounds and the signals the conversation window
/// shares with axChatCloud (<see cref="SignalSettings"/>, CH-8.1, 2026-12-05); the saved connections by title (CH-2.4),
/// each with everything its page shows, the server program and the model folder of the server axChatLocal starts among
/// them, and the one used last (CH-1.3); how many models the server axChatLocal starts may hold (CH-10); and the
/// options, Keep conversations and how long among them. Never a key (CH-7.3:
/// <see cref="ChatKeys"/>) and never a message or a reply: a kept conversation is a file of its own, encrypted
/// (<see cref="KeptConversations"/>, CH-5.3). A connection's system prompt is kept with it here, encrypted for the
/// Windows account (<see cref="KeptConnection.SealedSystemPrompt"/>).
/// </summary>
public sealed class ChatSettings : SignalSettings
{
    /// <summary>The longest address kept; a longer one is no address a person typed.</summary>
    public const int MaxAddressLength = 2048;

    /// <summary>The switch Options, Speech held until 2026-12-05 (on or off), read once in place of <see cref="ReplySpeech"/>'s none and then retired (<see cref="Sanitize"/>).</summary>
    private const string SpeakRepliesMember = "speakReplies";

    /// <summary>
    /// The defaults keep what axChatLocal did before its sounds had switches (2026-12-05): the working music plays while
    /// a reply is on its way (<see cref="SignalSettings.WorkingMusic"/>, which the console windows leave off at first).
    /// A file that exists keeps what it holds.
    /// </summary>
    public ChatSettings()
    {
        WorkingMusic = true;
    }

    public static string DefaultPath => AppPaths.SettingsFile("axChatLocal");

    /// <summary>
    /// Options, Speech (CH-4.4): how much of a reply is spoken as it arrives, axChatCloud's three choices; every line at
    /// first. Until 2026-12-05 the switch Speak replies, <c>speakReplies</c>, whose off a file still holding it reads as
    /// none (<see cref="Sanitize"/>).
    /// </summary>
    public ReplySpeechMode ReplySpeech { get; set; } = ReplySpeechMode.All;

    /// <summary>Options, Announcements (CH-4.1a): "Queued" said after a message that waits its turn. On at first.</summary>
    public bool AnnounceQueued { get; set; } = true;

    /// <summary>Options, When the reply is done (CH-4.4): the word "Done" said at a reply's end. On at first.</summary>
    public bool AnnounceDone { get; set; } = true;

    /// <summary>Options, Conversations, Show the model's thinking (CH-4.3). Off at first.</summary>
    public bool ShowThinking { get; set; }

    /// <summary>Options, Conversations, Keep conversations (CH-5.3; decided 2026-11-25: off at first): while on, each conversation is kept encrypted in <see cref="KeptConversations"/>; while off, nothing of one is written.</summary>
    public bool KeepConversations { get; set; }

    /// <summary>
    /// Options, Conversations, Keep conversations for (CH-5.3, local-system.md D4): kept files older than this are removed at
    /// axChatLocal's start. A month at first. A value the file holds that this version does not understand (a number of
    /// no kind, a name it lacks) is read as no value at all (<see cref="KeepForReader"/>), never dropped for the
    /// default, and is then until removed (<see cref="Sanitize"/>), the one value that deletes nothing, so that what a
    /// later change writes back keeps every file (the closing look at b7f4b8ba, L).
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(KeepForReader))]
    public KeepFor KeepConversationsFor { get; set; } = KeepFor.Month;

    /// <summary>The saved connections (CH-2.4), each a title, a dialect, an address or a server program and a model folder, a model and a system prompt; never a key.</summary>
    public List<KeptConnection> Connections { get; set; } = [];

    /// <summary>The title of the saved connection used last, which a start with no argument opens (CH-1.3); empty for none.</summary>
    public string LastConnection { get; set; } = string.Empty;

    /// <summary>How many models the server axChatLocal starts may have loaded at once (<c>--models-max</c>; CH-10.1).</summary>
    public int ModelsMax { get; set; } = LlamaServer.DefaultModelsMax;

    /// <summary>
    /// The file read and put in order. A retention the file holds that this version does not understand (a number of no
    /// kind, <c>9</c>, or a name it lacks) reads without the reader's error and is set to until removed by
    /// <see cref="Sanitize"/>, so it is named here as a value not understood (<see cref="SettingsFile.NotUnderstood"/>),
    /// unless the load gave an error already: with the error, nothing is removed by age at this start
    /// (<see cref="KeptConversations.Expired"/>; the closing look at 95773473).
    /// </summary>
    public static ChatSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ChatSettings>(path, out error);
        if (!Enum.IsDefined(settings.KeepConversationsFor))
        {
            error ??= $"{path}: {SettingsFile.NotUnderstood}: keepConversationsFor.";
        }

        settings.Sanitize();
        return settings;
    }

    /// <summary>Every change of the settings file (CH-8.3), each connection's system prompt encrypted before the write.</summary>
    // Data written, the settings: every change of the window's settings goes through here (CH-8.3).
    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<ChatSettings>(path, settings =>
    {
        settings.Sanitize();
        change(settings);
        foreach (var connection in settings.Connections)
        {
            connection.Seal();
        }
    });

    private void Sanitize()
    {
        SanitizeWindow();
        // The switch before the three choices (until 2026-12-05): its off is none, its on leaves the choice as it is,
        // and the member is not written back.
        if (OtherMembers?.FirstOrDefault(member => string.Equals(member.Key, SpeakRepliesMember, StringComparison.OrdinalIgnoreCase)) is { Value.ValueKind: System.Text.Json.JsonValueKind.False })
        {
            ReplySpeech = ReplySpeechMode.None;
        }

        Retire(SpeakRepliesMember);
        ReplySpeech = Enum.IsDefined(ReplySpeech) ? ReplySpeech : ReplySpeechMode.All;
        Connections = AxChatLocal.Core.Connections.Sound(Connections);
        LastConnection = LastConnection is { } last && AxChatLocal.Core.Connections.Find(Connections, last) is not null ? last : string.Empty;
        // Never 0, which the router reads as no limit.
        ModelsMax = Math.Clamp(ModelsMax, 1, LlamaServer.MostModelsMax);
        // A retention not understood deletes nothing: until removed, which is what a change then writes back (the
        // closing look at b7f4b8ba, L; a month until then, which the next start applied).
        KeepConversationsFor = Enum.IsDefined(KeepConversationsFor) ? KeepConversationsFor : KeepFor.UntilRemoved;
    }
}

/// <summary>
/// The retention as the file holds it (<see cref="ChatSettings.KeepConversationsFor"/>): its name in any case, or its
/// number; anything else, a name this version lacks among them, is a value of no kind, which the settings name as not
/// understood and make until removed, instead of the reader's error, which would drop the member for the default, a
/// month. Written as the bundle writes an enumeration, its name in camel case.
/// </summary>
public sealed class KeepForReader : System.Text.Json.Serialization.JsonConverter<KeepFor>
{
    /// <summary>The value of no kind a retention not understood reads as.</summary>
    private const KeepFor NotUnderstood = (KeepFor)(-1);

    public override KeepFor Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
    {
        if (reader.TokenType == System.Text.Json.JsonTokenType.Number)
        {
            return reader.TryGetInt32(out var number) ? (KeepFor)number : NotUnderstood;
        }

        if (reader.TokenType == System.Text.Json.JsonTokenType.String)
        {
            var text = reader.GetString();
            foreach (var keep in Enum.GetValues<KeepFor>())
            {
                if (string.Equals(keep.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    return keep;
                }
            }

            return NotUnderstood;
        }

        // An object or a list: passed over whole, read as of no kind.
        reader.Skip();
        return NotUnderstood;
    }

    public override void Write(System.Text.Json.Utf8JsonWriter writer, KeepFor value, System.Text.Json.JsonSerializerOptions options) =>
        writer.WriteStringValue(System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));
}
