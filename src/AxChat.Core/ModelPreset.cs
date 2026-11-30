using System.Text;

namespace AxChat.Core;

/// <summary>What a model of the preset is for (docs/axChat/local-system.md section 4): the chat model, and the embedding model and the reranker the collections stage will name.</summary>
public enum PresetRole
{
    Chat,
    Embedding,
    Reranker,
}

/// <summary>One model of the preset: its name (the file's name without <c>.gguf</c>, the name the router gives a file of the model folder), its file and its role.</summary>
public sealed record PresetModel(string Name, string File, PresetRole Role);

/// <summary>
/// The preset file of llama.cpp's router (<c>--models-preset</c>, an INI file), written by axKit from the user's
/// choices and never edited by hand (docs/axChat/local-system.md section 4; SPEC.md CH-10.4). Pure: the text from the
/// models, and the GGUF files of a folder. A section is named as the router names the file in the model folder, so
/// that the router takes it as that model's settings and lists the model once (the recording
/// <c>models-startup.http</c>): the chat model is loaded at the server's start (<c>load-on-startup</c>); an embedding
/// model gets <c>embedding</c> and <c>pooling</c>, a reranker <c>rerank</c>. Only these keys are ever written: a key
/// of the preset is an option of the server, and no download option enters by it.
/// </summary>
public static class ModelPreset
{
    /// <summary>The preset's file name, in axChat's own folder of settings.</summary>
    public const string FileName = "axChat-models.ini";

    /// <summary>The model file's ending the router reads.</summary>
    public const string Extension = ".gguf";

    /// <summary>The text of the preset for <paramref name="models"/>, or why it cannot be written: a name or a file with a character an INI line cannot hold.</summary>
    public static (string? Text, string? Problem) Text(IReadOnlyList<PresetModel> models)
    {
        var text = new StringBuilder();
        text.Append("; Written by axChat from your choices (Session, Models); every start writes it again.\n");
        text.Append("version = 1\n");
        foreach (var model in models)
        {
            if (Problem(model) is { } problem)
            {
                return (null, problem);
            }

            text.Append('\n').Append('[').Append(model.Name).Append("]\n");
            text.Append("model = ").Append(model.File).Append('\n');
            switch (model.Role)
            {
                case PresetRole.Chat:
                    text.Append("load-on-startup = true\n");
                    break;
                case PresetRole.Embedding:
                    text.Append("embedding = true\n");
                    text.Append("pooling = mean\n");
                    break;
                case PresetRole.Reranker:
                    text.Append("rerank = true\n");
                    break;
            }
        }

        return (text.ToString(), null);
    }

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
            .Take(1).Select(file => new PresetModel(NameOf(file), file, PresetRole.Chat))];
}
