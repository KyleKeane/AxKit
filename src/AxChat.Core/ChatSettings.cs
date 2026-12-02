using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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

    /// <summary>
    /// The seal (AX-5.6, <see cref="SettingsSeal"/>; batch C5) over the certificates the user trusted for his
    /// connections (<see cref="KeptConnection.Certificate"/>, each with its address): a pin written into the file by
    /// another program is not used, and each connection asks again.
    /// </summary>
    public string Seal { get; set; } = string.Empty;

    /// <summary>The words of a load whose trusted certificates did not check (they hold the seal's <c>ChangedOutside</c>).</summary>
    public const string TrustNotUsedWords = "The certificates trusted for axChat's connections were changed outside axKit and are not used: each connection asks again";

    /// <summary>The sealed fields: the address and the trusted fingerprint of each connection that has one, in their order.</summary>
    private string SealedText() =>
        SettingsSeal.Text((Connections ?? []).Where(connection => connection is { Certificate.Length: > 0 }).SelectMany(connection => new[] { connection!.Address, connection.Certificate }));

    /// <summary>
    /// The words of a load whose file holds trusted certificates without a seal (the second look at 3923521d, L4): the
    /// pins came with the seal, so a file that has pins and no seal was written by another program; they are not used.
    /// </summary>
    public const string UnsealedTrustWords = "The certificates trusted for axChat's connections are in the settings without axKit's seal, so they were changed outside axKit and are not used: each connection asks again";

    /// <summary>The words of a load where two connections to one server trusted different certificates (M3): neither is used.</summary>
    public const string DisagreeingTrustWords = "Two connections to one server trusted different certificates, so they were changed outside axKit and are not used: the next connection to that server asks again";

    public static ChatSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ChatSettings>(path, out error);
        var unsealed = string.IsNullOrEmpty(settings.Seal) && settings.SealedText() != new ChatSettings().SealedText();
        if (unsealed || !SettingsSeal.Checks(path, settings.Seal, settings.SealedText(), new ChatSettings().SealedText()))
        {
            foreach (var connection in settings.Connections ?? [])
            {
                if (connection is not null)
                {
                    connection.Certificate = string.Empty;
                }
            }

            // A file that was never sealed is accepted once by the seal, but never with pins in it (L4).
            error = unsealed ? Joined(UnsealedTrustWords, error) : SettingsSeal.Refused(error, TrustNotUsedWords);
        }

        settings.Sanitize();
        if (!PlainPromptsOutOfBadCopy(path) && error is not null)
        {
            error += " " + BadCopyRemovedWords;
        }

        // One pin per server's host and port (M3): connections that disagree keep none, and the next connection asks.
        if (settings.Connections is { } kept && AxChat.Core.Connections.UseNoDisagreeing(kept))
        {
            error = Joined(DisagreeingTrustWords, error);
        }

        return settings;
    }

    /// <summary>A sentence of the load put before what the load said already, if anything.</summary>
    private static string Joined(string sentence, string? error)
    {
        Log.Error(sentence);
        return error is null ? sentence : sentence + "\n" + error;
    }

    /// <summary>What a load's error adds when the <c>.bad</c> copy was removed since it held a plain system prompt it could not be cleaned of (L-b).</summary>
    public const string BadCopyRemovedWords = "The copy held a system prompt in plain text and could not be cleaned of it, so it was removed.";

    /// <summary>A plain system prompt's member, as batch C4 wrote it, in a settings file's text.</summary>
    private static readonly Regex PlainPromptMember = new("\"systemPrompt\"\\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// The second look at C4b, L-b: the <c>.bad</c> copy the bundle keeps of a settings file that did not read whole
    /// (<see cref="SettingsFile"/>) is kept for mending, but never with a plain system prompt of batch C4 (never
    /// released): every member named <c>systemPrompt</c> is taken out of it; a copy that is no JSON and still names one
    /// is removed. False when the copy was removed; true otherwise, also when there is none or it cannot be read.
    /// </summary>
    public static bool PlainPromptsOutOfBadCopy(string path)
    {
        var bad = path + ".bad";
        try
        {
            if (!File.Exists(bad))
            {
                return true;
            }

            var text = File.ReadAllText(bad);
            if (!PlainPromptMember.IsMatch(text))
            {
                return true;
            }

            JsonNode? root;
            try
            {
                // A name written twice is no JSON here either (JsonText): such a copy is removed.
                root = JsonText.Parse(text, lenient: true);
            }
            catch (JsonException)
            {
                root = null;
            }

            if (root is null)
            {
                // Data written, the settings: a .bad copy that is no JSON and names a plain system prompt, removed (L-b).
                File.Delete(bad);
                return false;
            }

            RemovePlainPrompts(root);
            // Data written, the settings: the .bad copy written again without a plain system prompt (L-b).
            SafeFile.WriteAllText(bad, root.ToJsonString(SettingsFile.JsonOptions));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static void RemovePlainPrompts(JsonNode node)
    {
        if (node is JsonObject item)
        {
            foreach (var name in item.Select(member => member.Key).Where(key => key.Equals("systemPrompt", StringComparison.OrdinalIgnoreCase)).ToList())
            {
                item.Remove(name);
            }

            foreach (var (_, value) in item)
            {
                if (value is not null)
                {
                    RemovePlainPrompts(value);
                }
            }
        }
        else if (node is JsonArray list)
        {
            foreach (var value in list.Where(value => value is not null))
            {
                RemovePlainPrompts(value!);
            }
        }
    }

    /// <summary>Every save of the window's settings (CH-8.3), each connection's system prompt encrypted first (H2).</summary>
    public override void Save(string path)
    {
        foreach (var connection in Connections)
        {
            connection.Seal();
        }

        Seal = SettingsSeal.Of(path, SealedText());
        // Data written, the settings: every save of the window's settings goes through here (CH-8.3); what another
        // window saved meanwhile is kept from a file whose seal checks, and sealed anew (C5).
        if (SettingsFile.Save(path, this,
            file => SettingsSeal.Checks(path, file.Seal, file.SealedText(), new ChatSettings().SealedText()),
            merged => merged.Seal = SettingsSeal.Of(path, merged.SealedText())))
        {
            SettingsSeal.Remember(path);
        }
    }

    private void Sanitize()
    {
        SanitizeWindow();
        Dialect ??= string.Empty;
        Model ??= string.Empty;
        Address ??= string.Empty;
        if (Address.Length > MaxAddressLength || (Address.Length > 0 && AddressRule.Read(Address).Address is null))
        {
            // An address that is no address is not offered again; a plain http one of an earlier version is, and the
            // form refuses it with why (C5).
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
