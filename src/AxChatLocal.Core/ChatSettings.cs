using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// Everything axChatLocal remembers between runs (SPEC.md CH-8.3), in <c>%APPDATA%\AxKit\axChatLocal.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the window base's settings; the last connection that answered, its dialect's
/// name, its address and its model, which the connection form starts with; the kept connections by name (CH-2.4) and
/// the one used last (CH-1.3); the server axChatLocal starts, its program, its model folder, its chat model and how many
/// models it may hold (CH-10); and the options, Keep conversations and how long among them. Never a key (CH-7.3:
/// <see cref="ChatKeys"/>) and never a message or a reply: a kept conversation is a file of its own, encrypted
/// (<see cref="KeptConversations"/>, CH-5.3). A connection's system prompt is kept with it here, encrypted for the
/// Windows account (<see cref="KeptConnection.SealedSystemPrompt"/>).
/// </summary>
public sealed class ChatSettings : WindowSettings
{
    /// <summary>The longest address kept; a longer one is no address a person typed.</summary>
    public const int MaxAddressLength = 2048;

    public static string DefaultPath => AppPaths.SettingsFile("axChatLocal");

    /// <summary>The dialect's name of the last connection that answered; empty before the first.</summary>
    public string Dialect { get; set; } = string.Empty;

    /// <summary>The address of the last connection that answered, as <see cref="AddressRule"/> made it plain; empty before the first.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>The model of the last connection, its id as the server gave it; empty for none.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>Options, Speak replies (CH-4.4): the reply spoken a sentence at a time as it arrives. On at first.</summary>
    public bool SpeakReplies { get; set; } = true;

    /// <summary>Options, Show the model's thinking (CH-4.3). Off at first.</summary>
    public bool ShowThinking { get; set; }

    /// <summary>Options, Keep conversations (CH-5.3; decided 2026-11-25: off at first): while on, each conversation is kept encrypted in <see cref="KeptConversations"/>; while off, nothing of one is written.</summary>
    public bool KeepConversations { get; set; }

    /// <summary>
    /// Options, Keep conversations for (CH-5.3, local-system.md D4): kept files older than this are removed at
    /// axChatLocal's start. A month at first. A value the file holds that this version does not understand (a number of
    /// no kind, a name it lacks) is read as no value at all (<see cref="KeepForReader"/>), never dropped for the
    /// default, and is then until removed (<see cref="Sanitize"/>), the one value that deletes nothing, so that what a
    /// later change writes back keeps every file (the closing look at b7f4b8ba, L).
    /// </summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(KeepForReader))]
    public KeepFor KeepConversationsFor { get; set; } = KeepFor.Month;

    /// <summary>The kept connections (CH-2.4), each a name, a dialect, an address, a model and a system prompt; never a key.</summary>
    public List<KeptConnection> Connections { get; set; } = [];

    /// <summary>The name of the kept connection used last, which a start with no argument opens (CH-1.3); empty for none.</summary>
    public string LastConnection { get; set; } = string.Empty;

    /// <summary>The user's llama-server.exe (Session, Choose the server program; CH-10.1); empty until chosen.</summary>
    public string ServerProgram { get; set; } = string.Empty;

    /// <summary>The user's model folder, which the server axChatLocal starts serves (Session, Choose the model folder; CH-10.1); empty until chosen.</summary>
    public string ModelsFolder { get; set; } = string.Empty;

    /// <summary>The chat model of the preset (CH-10.4): the name of a file of the model folder, loaded at the server's start; the model last chosen on the server axChatLocal started.</summary>
    public string ChatModel { get; set; } = string.Empty;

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
        Dialect ??= string.Empty;
        Model ??= string.Empty;
        Address ??= string.Empty;
        if (Address.Length > MaxAddressLength || (Address.Length > 0 && AddressRule.Check(Address).Address is null))
        {
            // An address the form would refuse is not offered again.
            Address = string.Empty;
        }

        if (Model.Length > MaxAddressLength)
        {
            Model = string.Empty;
        }

        Connections = AxChatLocal.Core.Connections.Sound(Connections);
        LastConnection = LastConnection is { } last && AxChatLocal.Core.Connections.Find(Connections, last) is not null ? last : string.Empty;
        ServerProgram = ServerProgram is { Length: <= MaxAddressLength } program ? program : string.Empty;
        ModelsFolder = ModelsFolder is { Length: <= MaxAddressLength } folder ? folder : string.Empty;
        ChatModel = ChatModel is { Length: <= MaxAddressLength } chat ? chat : string.Empty;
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
