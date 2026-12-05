using System.Text;

namespace AxChatLocal.Core;

/// <summary>One model of the preset, the chat model: its name (the file's name without <c>.gguf</c>, the name the router gives a file of the model folder) and its file.</summary>
public sealed record PresetModel(string Name, string File);

/// <summary>
/// The preset file of llama.cpp's router (<c>--models-preset</c>, an INI file), written by axKit from the user's
/// choices and never edited by hand (docs/axChatLocal/local-system.md section 4; SPEC.md CH-10.4). Pure: the text from the
/// models, and the GGUF files of a folder. A section is named as the router names the file in the model folder, so
/// that the router takes it as that model's settings and lists the model once (the recording
/// <c>models-startup.http</c>): the chat model, loaded at the server's start (<c>load-on-startup</c>), with the
/// connection's context size (<c>ctx-size</c>) and one slot (<c>parallel = 1</c>: one user, one conversation; with
/// none named, llama-server fitted a context to the memory with four slots, and the model process took 6.4 GB of a
/// computer of 7 GB, 2.5 GB with 8192 and one slot, measured on 2026-12-05). Only the keys <c>version</c>,
/// <c>model</c>, <c>load-on-startup</c>, <c>ctx-size</c> and <c>parallel</c> are ever written, each value written by
/// this code (a number for the last two): a key of the preset is an option of the server, and no download option
/// enters by it.
/// </summary>
public static class ModelPreset
{
    /// <summary>The preset's file name, in axChatLocal's own folder of settings.</summary>
    public const string FileName = "axChatLocal-models.ini";

    /// <summary>The model file's ending the router reads.</summary>
    public const string Extension = ".gguf";

    /// <summary>The context size of a connection that names none, a connection saved before it was kept among them: 8192 tokens, roughly six thousand words.</summary>
    public const int DefaultContextSize = 8192;

    /// <summary>The smallest context size the page takes.</summary>
    public const int LeastContextSize = 1024;

    /// <summary>The largest context size the page takes.</summary>
    public const int MostContextSize = 262144;

    /// <summary>The refusal of a context size the page does not take, naming the bounds.</summary>
    public const string ContextSizeWords = "Type the context size as a number from 1024 to 262144, or leave it empty for 8192";

    /// <summary>
    /// The text of the preset for <paramref name="models"/> with the context size <paramref name="contextSize"/>, or why
    /// it cannot be written: a name or a file with a character an INI line cannot hold, or a context size out of bounds.
    /// </summary>
    public static (string? Text, string? Problem) Text(IReadOnlyList<PresetModel> models, int contextSize)
    {
        if (!ContextSizeTaken(contextSize))
        {
            return (null, ContextSizeWords);
        }

        var size = contextSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var text = new StringBuilder();
        text.Append("; Written by axChatLocal from your choices (Session, Models); every start writes it again.\n");
        text.Append("version = 1\n");
        foreach (var model in models)
        {
            if (Problem(model) is { } problem)
            {
                return (null, problem);
            }

            text.Append('\n').Append('[').Append(model.Name).Append("]\n");
            text.Append("model = ").Append(model.File).Append('\n');
            text.Append("load-on-startup = true\n");
            text.Append("ctx-size = ").Append(size).Append('\n');
            text.Append("parallel = 1\n");
        }

        return (text.ToString(), null);
    }

    /// <summary>Whether a context size is within <see cref="LeastContextSize"/> and <see cref="MostContextSize"/>.</summary>
    public static bool ContextSizeTaken(int contextSize) => contextSize is >= LeastContextSize and <= MostContextSize;

    /// <summary>
    /// Why the context size typed on the page of llama.cpp cannot be taken, or null (CH-2.1): empty is
    /// <see cref="DefaultContextSize"/>; anything else must be digits alone, ASCII, within the bounds.
    /// </summary>
    public static string? ContextSizeProblem(string text)
    {
        var typed = text.Trim();
        if (typed.Length == 0)
        {
            return null;
        }

        return typed.All(char.IsAsciiDigit) && typed.Length <= 6 && ContextSizeTaken(int.Parse(typed, System.Globalization.CultureInfo.InvariantCulture)) ? null : ContextSizeWords;
    }

    /// <summary>The context size typed on the page: <see cref="DefaultContextSize"/> when empty or not taken (<see cref="ContextSizeProblem"/> refuses that before a save).</summary>
    public static int ContextSizeOf(string text) =>
        text.Trim() is { Length: > 0 } typed && ContextSizeProblem(typed) is null ? int.Parse(typed, System.Globalization.CultureInfo.InvariantCulture) : DefaultContextSize;

    /// <summary>Why a model cannot stand in the preset, or null: a name with a bracket, an equals sign or a semicolon, or a name or a file with a line end or another control character, which would make a line or a section of its own.</summary>
    public static string? Problem(PresetModel model)
    {
        if (model.Name.Trim().Length == 0 || model.Name != model.Name.Trim() || model.Name.IndexOfAny(['[', ']', '=', ';', '#']) >= 0 || model.Name.Any(char.IsControl))
        {
            return $"The model's name cannot be written into the preset: {model.Name.Trim()}";
        }

        if (model.File.Trim().Length == 0 || model.File.Any(char.IsControl))
        {
            return "The model's file cannot be written into the preset";
        }

        return null;
    }

    /// <summary>The name the router gives a model file of the folder: its name without <c>.gguf</c>.</summary>
    public static string NameOf(string file) => Path.GetFileNameWithoutExtension(file);

    /// <summary>The GGUF model files directly in the folder, by name, without the projectors of a model of pictures (whose names start with <c>mmproj</c>); empty when the folder cannot be read.</summary>
    public static IReadOnlyList<string> FilesIn(string folder)
    {
        try
        {
            return [.. Directory.GetFiles(folder, "*" + Extension)
                .Where(file => !Path.GetFileName(file).StartsWith("mmproj", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return [];
        }
    }

    /// <summary>The preset's models from the user's choices: the chat model, when its file is in the folder.</summary>
    public static IReadOnlyList<PresetModel> FromChoices(IReadOnlyList<string> files, string chatModel) =>
        [.. files.Where(file => chatModel.Length > 0 && string.Equals(NameOf(file), chatModel, StringComparison.OrdinalIgnoreCase))
            .Take(1).Select(file => new PresetModel(NameOf(file), file))];
}
