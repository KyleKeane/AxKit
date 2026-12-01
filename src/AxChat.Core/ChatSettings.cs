using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// Everything axChat remembers between runs (SPEC.md CH-8.3), in <c>%APPDATA%\AxKit\axChat.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the window base's settings; the last connection that answered, its dialect's
/// name, its address and its model, which the connection form starts with; the kept connections by name (CH-2.4) and
/// the one used last (CH-1.3); the server axChat starts, its program, its model folder, its chat model and how many
/// models it may hold (CH-10); and the options, Keep conversations and how long among them. Never a key (CH-7.3:
/// <see cref="ChatKeys"/>) and never a message or a reply: a kept conversation is a file of its own, encrypted
/// (<see cref="KeptConversations"/>, CH-5.3). A connection's system prompt is kept with it here, encrypted for the
/// Windows account (<see cref="KeptConnection.SealedSystemPrompt"/>; the second look at C4, H2).
/// </summary>
public sealed class ChatSettings : WindowSettings
{
    /// <summary>The longest address kept; a longer one is no address a person typed.</summary>
    public const int MaxAddressLength = 2048;

    public static string DefaultPath => AppPaths.SettingsFile("axChat");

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

    /// <summary>Options, Keep conversations for (CH-5.3, local-system.md D4): kept files older than this are removed at axChat's start. A month at first.</summary>
    public KeepFor KeepConversationsFor { get; set; } = KeepFor.Month;

    /// <summary>The kept connections (CH-2.4), each a name, a dialect, an address, a model and a system prompt; never a key.</summary>
    public List<KeptConnection> Connections { get; set; } = [];

    /// <summary>The name of the kept connection used last, which a start with no argument opens (CH-1.3); empty for none.</summary>
    public string LastConnection { get; set; } = string.Empty;

    /// <summary>The user's llama-server.exe (Session, Choose the server program; CH-10.1); empty until chosen.</summary>
    public string ServerProgram { get; set; } = string.Empty;

    /// <summary>
    /// The server's code the user approved when he chose the program or was asked (CH-10.6, <see cref="ProgramApproval"/>;
    /// the third look at C3, H-d): the program and every library in its folder, each by name and SHA-256, the program
    /// first; empty until approved. The settings of earlier versions kept the program's SHA-256 alone
    /// (<c>serverProgramSha256</c>), which approves nothing now: the first start asks again.
    /// </summary>
    public List<ServerFile> ServerFiles { get; set; } = [];

    /// <summary>The user's model folder, which the server axChat starts serves (Session, Choose the model folder; CH-10.1); empty until chosen.</summary>
    public string ModelsFolder { get; set; } = string.Empty;

    /// <summary>The chat model of the preset (CH-10.4): the name of a file of the model folder, loaded at the server's start; the model last chosen on the server axChat started.</summary>
    public string ChatModel { get; set; } = string.Empty;

    /// <summary>How many models the server axChat starts may have loaded at once (<c>--models-max</c>; CH-10.1).</summary>
    public int ModelsMax { get; set; } = LlamaServer.DefaultModelsMax;

    public static ChatSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ChatSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    /// <summary>Every save of the window's settings (CH-8.3), each connection's system prompt encrypted first (H2).</summary>
    public override void Save(string path)
    {
        foreach (var connection in Connections)
        {
            connection.Seal();
        }

        // Data written, the settings: every save of the window's settings goes through here (CH-8.3).
        SettingsFile.Save(path, this);
    }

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

        Connections = AxChat.Core.Connections.Sound(Connections);
        LastConnection = LastConnection is { } last && AxChat.Core.Connections.Find(Connections, last) is not null ? last : string.Empty;
        ServerProgram = ServerProgram is { Length: <= MaxAddressLength } program ? program : string.Empty;
        // Anything but a set as axChat writes it is no approval: the next start asks again.
        ServerFiles = ProgramApproval.IsSound(ServerFiles) ? ServerFiles : [];
        ModelsFolder = ModelsFolder is { Length: <= MaxAddressLength } folder ? folder : string.Empty;
        ChatModel = ChatModel is { Length: <= MaxAddressLength } chat ? chat : string.Empty;
        // Never 0, which the router reads as no limit (the second look at C2, L2).
        ModelsMax = Math.Clamp(ModelsMax, 1, LlamaServer.MostModelsMax);
        KeepConversationsFor = Enum.IsDefined(KeepConversationsFor) ? KeepConversationsFor : KeepFor.Month;
    }
}
