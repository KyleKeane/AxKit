using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// Everything axChat remembers between runs (SPEC.md CH-8.3), in <c>%APPDATA%\AxKit\axChat.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the window base's settings; the last connection that answered, its dialect's
/// name, its address and its model, which the connection form starts with (the small part of CH-2.4 in this version;
/// named connections come later); and the options. Never a key (CH-7.3: <see cref="ChatKeys"/>) and never a
/// message or a reply: conversations are not kept in this version (CH-5.3, off until turned on).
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

    public static ChatSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<ChatSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override void Save(string path) => SettingsFile.Save(path, this);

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
    }
}
