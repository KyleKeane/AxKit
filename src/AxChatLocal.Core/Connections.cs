using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// A saved connection (SPEC.md CH-2.4), kept by its title in the settings: everything its page shows (CH-2.1), the
/// dialect's name, the address, the system prompt (CH-5.1), encrypted, and for the llama.cpp server axChatLocal starts
/// itself (<see cref="Started"/>, CH-10) the server program and the model folder; the model last used on it; never a
/// key (CH-7.3: <see cref="ChatKeys"/>) and never a message. The address of a started server is a new port at every
/// start and so is not kept.
/// </summary>
public sealed class KeptConnection
{
    /// <summary>The title, which Session, Saved connections shows and a start names (CH-1.3).</summary>
    public string Name { get; set; } = string.Empty;

    public string Dialect { get; set; } = string.Empty;

    /// <summary>The address as <see cref="AddressRule"/> made it plain; empty for the server axChatLocal starts.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>The model, its id as the server gave it; empty for none. For the server axChatLocal starts, the chat model of its preset (CH-10.4).</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>The connection to the llama.cpp server axChatLocal starts itself.</summary>
    public bool Started { get; set; }

    /// <summary>The user's llama-server.exe, for the server axChatLocal starts (CH-10.1); empty otherwise.</summary>
    public string ServerProgram { get; set; } = string.Empty;

    /// <summary>The user's model folder, which the server axChatLocal starts serves (CH-10.1); empty otherwise.</summary>
    public string ModelsFolder { get; set; } = string.Empty;

    /// <summary>
    /// The context size in tokens the server axChatLocal starts gives its chat model (CH-10.4, the preset's
    /// <c>ctx-size</c>), from 1024 to 262144; 8192 for a connection saved before it was kept and for every other kind.
    /// </summary>
    public int ContextSize { get; set; } = ModelPreset.DefaultContextSize;

    /// <summary>
    /// The system prompt sent before every conversation on this connection (CH-5.1; its page), empty for none; a new
    /// connection's page starts with <see cref="Connections.DefaultSystemPrompt"/>. In memory alone: the settings file holds it only encrypted, as <see cref="SealedSystemPrompt"/>.
    /// </summary>
    [JsonIgnore]
    public string SystemPrompt
    {
        get => _systemPrompt;
        set => _systemPrompt = value ?? string.Empty;
    }

    /// <summary>
    /// The system prompt as the settings file holds it: encrypted for this Windows account and <see cref="PromptPurpose"/>
    /// (DPAPI through <see cref="UserSecret"/>), as base64; null for none. Written by <see cref="Seal"/> at each save,
    /// read by <see cref="Unseal"/> at the load; never plain text on disk, so never in a <c>.bad</c> copy either.
    /// </summary>
    public string? SealedSystemPrompt { get; set; }

    /// <summary>The purpose the system prompt is protected for (DPAPI's extra entropy).</summary>
    public const string PromptPurpose = "axChatLocal system prompt";

    private string _systemPrompt = string.Empty;

    /// <summary>The text <see cref="SealedSystemPrompt"/> holds, so that a change of the settings seals again only a prompt that changed.</summary>
    private string? _sealedText;

    /// <summary>
    /// A copy, its prompt and its sealed form with it: a change is made on copies beside the window's own list and set
    /// whole only once the settings take it, so that a refused change leaves the window's connections as they were.
    /// </summary>
    public KeptConnection Duplicate() => new()
    {
        Name = Name,
        Dialect = Dialect,
        Address = Address,
        Model = Model,
        Started = Started,
        ServerProgram = ServerProgram,
        ModelsFolder = ModelsFolder,
        ContextSize = ContextSize,
        SealedSystemPrompt = SealedSystemPrompt,
        _systemPrompt = _systemPrompt,
        _sealedText = _sealedText,
    };

    /// <summary>
    /// The system prompt encrypted into <see cref="SealedSystemPrompt"/> before a save: none for an empty prompt; the
    /// blob as it was while the prompt is unchanged.
    /// </summary>
    public void Seal()
    {
        if (_systemPrompt.Length == 0)
        {
            SealedSystemPrompt = null;
            _sealedText = null;
            return;
        }

        if (SealedSystemPrompt is null || _sealedText != _systemPrompt)
        {
            // Security rule SR-88: What axChatLocal keeps on disk of a secret (a server's key, a kept conversation, a system prompt) is encrypted for the Windows account with a purpose of its own.
            // Data written, the settings: the system prompt encrypted for this Windows account before the settings are saved.
            SealedSystemPrompt = UserSecret.Protect(_systemPrompt, PromptPurpose);
            _sealedText = _systemPrompt;
        }
    }

    /// <summary>
    /// The system prompt read from the file at the load: decrypted from <see cref="SealedSystemPrompt"/>; one this
    /// account cannot read, or one too long, is none, and is not written again.
    /// </summary>
    public void Unseal()
    {
        var text = SealedSystemPrompt is { } sealedText ? UserSecret.Unprotect(sealedText, PromptPurpose) : null;
        if (text is null || Connections.SystemPromptProblem(text) is not null)
        {
            _systemPrompt = string.Empty;
            SealedSystemPrompt = null;
            _sealedText = null;
            return;
        }

        _systemPrompt = text;
        _sealedText = SealedSystemPrompt is null ? null : text;
    }
}

/// <summary>
/// The saved connections (SPEC.md CH-2.1, CH-2.4, CH-2.5, CH-1.3), pure: a new connection of a kind
/// (<see cref="ConnectionKinds"/>) under a title no other has, filled from a saved one, a connection saved from its page
/// (a new one added, one of the same title replaced), the values Restore puts back, the model last used kept, a
/// connection removed and found by its title, and a list read from a settings file made sound. The list is the settings' own (<see cref="ChatSettings.Connections"/>).
/// </summary>
public static class Connections
{
    /// <summary>The longest title kept.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The longest system prompt kept; a longer one from a settings file is dropped.</summary>
    public const int MaxSystemPromptLength = 32 * 1024;

    /// <summary>Why a system prompt cannot be kept, or null: one too long.</summary>
    public static string? SystemPromptProblem(string prompt) =>
        prompt.Length > MaxSystemPromptLength ? $"The system prompt is too long: {MaxSystemPromptLength} characters at most" : null;

    /// <summary>The words when no saved connection has the title <paramref name="name"/> (CH-1.3, CH-2.1).</summary>
    public static string NoneTitled(string name) => $"No connection is titled {name}";

    /// <summary>The kept connection of that name (any case), or null.</summary>
    public static KeptConnection? Find(IReadOnlyList<KeptConnection> kept, string name) =>
        kept.FirstOrDefault(connection => string.Equals(connection.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary><paramref name="first"/>, or with the first number after it that no saved connection has: "llama.cpp on this computer 2".</summary>
    public static string FreeName(IReadOnlyList<KeptConnection> kept, string first)
    {
        var name = first;
        for (var number = 2; Find(kept, name) is not null; number++)
        {
            name = $"{first} {number}";
        }

        return name;
    }

    /// <summary>
    /// The system prompt a new connection's page starts with (CH-5.1): one plain instruction, with no date, no product
    /// and no model's name, since a model sent no system prompt at all may add its maker's long one from its template.
    /// Only the field's first value: what the page saves is kept, an emptied field none.
    /// </summary>
    public const string DefaultSystemPrompt = "You are a helpful assistant. Answer in plain text, briefly and exactly.";

    /// <summary>A new connection of <paramref name="kind"/> (CH-2.1): the kind's defaults and <see cref="DefaultSystemPrompt"/>, under its title or the first free one after it. Not added to the list.</summary>
    public static KeptConnection Blank(IReadOnlyList<KeptConnection> kept, ConnectionKind kind) => new()
    {
        Name = FreeName(kept, kind.Title),
        Dialect = kind.Dialect,
        Address = kind.Address,
        Started = kind.Started,
        SystemPrompt = DefaultSystemPrompt,
    };

    /// <summary>
    /// The values the page's Restore the saved values puts back (CH-2.1): a copy of the saved connection titled
    /// <paramref name="name"/>, or, for one no longer kept, the kind's defaults.
    /// </summary>
    public static KeptConnection Restored(IReadOnlyList<KeptConnection> kept, string name, ConnectionKind kind) =>
        Find(kept, name) is { } saved ? saved.Duplicate() : Blank(kept, kind);

    /// <summary>
    /// A new connection's page filled from a saved one (CH-2.1, Fill from a saved connection): every value of
    /// <paramref name="saved"/>, its model with them, under the title <paramref name="title"/> the page has.
    /// </summary>
    public static KeptConnection FilledFrom(KeptConnection saved, string title)
    {
        var filled = saved.Duplicate();
        filled.Name = title;
        return filled;
    }

    /// <summary>
    /// A connection saved from its page (CH-2.1), on its button's press, before the start or the Go: the saved one of the
    /// same title (any case) is replaced by <paramref name="values"/>, in its place in the list; else they are added. A
    /// title is a connection's identity and never changes: a page either makes a new one, or replaces one after the
    /// user's word, or saves the one it shows. A started one keeps no address, another no server program or model
    /// folder. Null when done, else why not, and nothing is changed.
    /// </summary>
    public static string? Save(List<KeptConnection> kept, KeptConnection values)
    {
        if (SaveProblem(values) is { } problem)
        {
            return problem;
        }

        var saved = values.Duplicate();
        saved.Name = values.Name.Trim();
        if (saved.Started)
        {
            saved.Address = string.Empty;
        }
        else
        {
            saved.ServerProgram = string.Empty;
            saved.ModelsFolder = string.Empty;
            saved.ContextSize = ModelPreset.DefaultContextSize;
        }

        var at = Find(kept, saved.Name) is { } same ? kept.IndexOf(same) : -1;
        if (at >= 0)
        {
            kept[at] = saved;
        }
        else
        {
            kept.Add(saved);
        }

        return null;
    }

    /// <summary>Why <see cref="Save"/> would refuse <paramref name="values"/>, or null: asked before a change of the settings, so that the change itself cannot fail.</summary>
    public static string? SaveProblem(KeptConnection values) => TitleProblem(values.Name) ?? SystemPromptProblem(values.SystemPrompt);

    /// <summary>
    /// A connection saved into one side of a change of the settings (the window's own or the file's as it is now): by
    /// its title, into that side's own list, so that a connection another window saved meanwhile stays (a list set
    /// whole from one window's copies would drop it). <see cref="SaveProblem"/> is asked first.
    /// </summary>
    public static void SaveTo(ChatSettings settings, KeptConnection values) => Save(settings.Connections, values);

    /// <summary>A connection removed from one side of a change of the settings, by its title, and the one used last with it when it was that one.</summary>
    public static void RemoveFrom(ChatSettings settings, string name)
    {
        Remove(settings.Connections, name);
        if (string.Equals(settings.LastConnection, name.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            settings.LastConnection = string.Empty;
        }
    }

    /// <summary>The connection that answered kept on one side of a change of the settings: its model, and it is the one used last; nothing on a side that no longer has it.</summary>
    public static void UsedIn(ChatSettings settings, string name, string model)
    {
        if (Used(settings.Connections, name, model))
        {
            settings.LastConnection = Find(settings.Connections, name)!.Name;
        }
    }

    /// <summary>
    /// The address whose kept key nothing reaches any more once <paramref name="before"/> is deleted or replaced
    /// (CH-7.3): its address, when it was a running server's and no connection of <paramref name="after"/> has that
    /// address; null otherwise.
    /// </summary>
    public static Uri? KeyLeftBehind(KeptConnection? before, IReadOnlyList<KeptConnection> after)
    {
        if (before is null || before.Started || AddressRule.Check(before.Address).Address is not { } address)
        {
            return null;
        }

        return after.Any(connection => !connection.Started && AddressRule.Check(connection.Address).Address == address) ? null : address;
    }

    /// <summary>
    /// The server program Session, Safety and Block the server's traffic name (CH-10.6): <paramref name="running"/>, the
    /// program of the server running, whatever has become of its connection since; with none running, the program of
    /// the connection used last when it is llama.cpp's, else of the first llama.cpp one; empty for none.
    /// </summary>
    public static string ProgramNamed(string? running, IReadOnlyList<KeptConnection> kept, string last) =>
        running ?? ((Find(kept, last) is { Started: true } used ? used : kept.FirstOrDefault(connection => connection.Started))?.ServerProgram ?? string.Empty);

    /// <summary>Whether the saved connection <paramref name="kept"/> would start its server with another program, model folder or context size than the server running was started with (CH-10.1).</summary>
    public static bool StartedDifferently(KeptConnection kept, string program, string folder, int contextSize) =>
        !string.Equals(kept.ServerProgram, program, StringComparison.OrdinalIgnoreCase)
        || !string.Equals(kept.ModelsFolder, folder, StringComparison.OrdinalIgnoreCase)
        || kept.ContextSize != contextSize;

    /// <summary>Why a new connection cannot take <paramref name="title"/>, or null: an empty title, one too long, or one with a character a title cannot have. A title a saved connection has is asked about, not refused (CH-2.1).</summary>
    public static string? TitleProblem(string title)
    {
        title = title.Trim();
        if (title.Length == 0)
        {
            return "Type a title for this connection";
        }

        if (title.Length > MaxNameLength || title.Any(char.IsControl))
        {
            return "The title is too long or holds a character a title cannot have";
        }

        return null;
    }

    /// <summary>
    /// Whether a saved connection's change reaches what a connection made with it, or a server started for it, was
    /// made with (CH-2.1, Save): the kind of server, the address, the server program, the model folder or the context
    /// size. The system prompt is not among them: it goes from the next message.
    /// </summary>
    public static bool ReachesDifferently(KeptConnection before, KeptConnection after) =>
        !string.Equals(before.Dialect, after.Dialect, StringComparison.Ordinal)
        || !string.Equals(before.Address, after.Address, StringComparison.Ordinal)
        || !string.Equals(before.ServerProgram, after.ServerProgram, StringComparison.Ordinal)
        || !string.Equals(before.ModelsFolder, after.ModelsFolder, StringComparison.Ordinal)
        || before.ContextSize != after.ContextSize;

    /// <summary>The model last used on a saved connection kept with it (CH-2.4, CH-10.4): the next opening takes it when the server lists it. False when none has that title.</summary>
    public static bool Used(List<KeptConnection> kept, string name, string model)
    {
        if (Find(kept, name) is not { } saved)
        {
            return false;
        }

        saved.Model = model;
        return true;
    }

    /// <summary>Removes a kept connection; true when one had that name.</summary>
    public static bool Remove(List<KeptConnection> kept, string name) =>
        Find(kept, name) is { } connection && kept.Remove(connection);

    /// <summary>
    /// The list of a settings file made sound: an entry without a title, with a title taken before it, a title too long,
    /// or an address the page would refuse, is left out; a started one keeps no address, another no server program or
    /// model folder, and a path too long is none; a context size the page would refuse, or one of another kind, is
    /// 8192, as for a connection saved before it was kept.
    /// </summary>
    public static List<KeptConnection> Sound(IEnumerable<KeptConnection?>? kept)
    {
        var sound = new List<KeptConnection>();
        foreach (var connection in kept ?? [])
        {
            if (connection is null)
            {
                continue;
            }

            connection.Name = (connection.Name ?? string.Empty).Trim();
            connection.Dialect ??= string.Empty;
            connection.Address ??= string.Empty;
            connection.Model ??= string.Empty;
            connection.ServerProgram = connection.Started && connection.ServerProgram is { Length: <= ChatSettings.MaxAddressLength } program ? program : string.Empty;
            connection.ModelsFolder = connection.Started && connection.ModelsFolder is { Length: <= ChatSettings.MaxAddressLength } folder ? folder : string.Empty;
            connection.ContextSize = connection.Started && ModelPreset.ContextSizeTaken(connection.ContextSize) ? connection.ContextSize : ModelPreset.DefaultContextSize;
            if (connection.SealedSystemPrompt is not null || connection.SystemPrompt.Length == 0)
            {
                // A file's connection: its prompt decrypted.
                connection.Unseal();
            }
            else if (SystemPromptProblem(connection.SystemPrompt) is not null)
            {
                connection.SystemPrompt = string.Empty;
            }

            var bad = connection.Name.Length == 0 || connection.Name.Length > MaxNameLength || connection.Name.Any(char.IsControl)
                || Find(sound, connection.Name) is not null
                || connection.Model.Length > ChatSettings.MaxAddressLength
                || (!connection.Started && (AddressRule.Check(connection.Address).Address is null || connection.Address.Length > ChatSettings.MaxAddressLength));
            if (!bad)
            {
                if (connection.Started)
                {
                    connection.Address = string.Empty;
                }

                sound.Add(connection);
            }
        }

        return sound;
    }
}
