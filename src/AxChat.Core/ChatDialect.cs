namespace AxChat.Core;

/// <summary>
/// A dialect (SPEC.md CH-3.2): a named preset over a protocol, plain data. Its name as the Dialect list shows it, the
/// protocol it speaks (<see cref="OpenAiChat.Name"/> in this version), the address the form starts with (empty for
/// none), the model taken when the server lists none (empty for none), and a sentence for the user about what it is
/// for. Nothing in a dialect is ever run, and a dialect names no program (CH-3.3).
/// </summary>
public sealed record ChatDialect(string Name, string Protocol, string DefaultAddress, string DefaultModel, string About);

/// <summary>
/// The dialects that ship in the program (CH-3.2). This version has the two over the OpenAI-compatible protocol;
/// Ollama, Anthropic and the user's own files come in later stages (SPEC.md section 8).
/// </summary>
public static class Dialects
{
    /// <summary>
    /// llama.cpp's server on this computer, at the default port of llama-server b12810, the build tested
    /// (docs/axChat/local-system.md section 4; tests/fixtures/chat).
    /// </summary>
    public static readonly ChatDialect LlamaCpp = new(
        "llama.cpp server", OpenAiChat.Name, "https://127.0.0.1:9931", string.Empty,
        "llama.cpp's llama-server on this computer, at its default port 9931, started with its certificate (https); a key only when the server was started with one.");

    /// <summary>Any server of the OpenAI-compatible chat API: LM Studio, vLLM, a service on the internet; its address and key are the user's.</summary>
    public static readonly ChatDialect OpenAiCompatible = new(
        "OpenAI-compatible server", OpenAiChat.Name, string.Empty, string.Empty,
        "Any server that speaks the OpenAI-compatible chat API: its address as its maker gives it, and its key when it needs one.");

    /// <summary>The Dialect list, in its order: the first is the form's default.</summary>
    public static readonly IReadOnlyList<ChatDialect> Presets = [LlamaCpp, OpenAiCompatible];

    /// <summary>The dialect of that name, or the first when none has it (a settings file of an older or a later version).</summary>
    public static ChatDialect Find(string? name) =>
        Presets.FirstOrDefault(dialect => string.Equals(dialect.Name, name, StringComparison.OrdinalIgnoreCase)) ?? Presets[0];
}
