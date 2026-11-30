using AxChat.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>The router's preset, written by axKit from the user's choices (<see cref="ModelPreset"/>, SPEC.md CH-10.4): its text, what can never enter it, the model files of a folder.</summary>
public sealed class ModelPresetTests
{
    [Fact]
    public void The_chat_model_is_a_section_named_as_the_router_names_its_file_loaded_at_the_start()
    {
        var (text, problem) = ModelPreset.Text([new PresetModel("qwen2.5-0.5b-instruct-q4_k_m", @"C:\models\qwen2.5-0.5b-instruct-q4_k_m.gguf", PresetRole.Chat)]);

        Assert.Null(problem);
        Assert.Equal(
            "; Written by axChat from your choices (Session, Models); every start writes it again.\n" +
            "version = 1\n" +
            "\n[qwen2.5-0.5b-instruct-q4_k_m]\n" +
            "model = C:\\models\\qwen2.5-0.5b-instruct-q4_k_m.gguf\n" +
            "load-on-startup = true\n",
            text);
    }

    [Fact]
    public void The_embedding_model_and_the_reranker_are_taken_as_data_now()
    {
        var (text, _) = ModelPreset.Text(
        [
            new PresetModel("nomic-embed-text-v1.5.Q8_0", @"C:\models\nomic-embed-text-v1.5.Q8_0.gguf", PresetRole.Embedding),
            new PresetModel("bge-reranker", @"C:\models\bge-reranker.gguf", PresetRole.Reranker),
        ]);

        Assert.Contains("[nomic-embed-text-v1.5.Q8_0]\nmodel = C:\\models\\nomic-embed-text-v1.5.Q8_0.gguf\nembedding = true\npooling = mean\n", text);
        Assert.Contains("[bge-reranker]\nmodel = C:\\models\\bge-reranker.gguf\nrerank = true\n", text);
        Assert.DoesNotContain("load-on-startup", text);
    }

    [Fact]
    public void No_preset_is_empty_of_its_version()
    {
        Assert.EndsWith("version = 1\n", ModelPreset.Text([]).Text);
    }

    [Theory]
    [InlineData("a]\n[evil", @"C:\models\a.gguf")]
    [InlineData("name = value", @"C:\models\a.gguf")]
    [InlineData("a", "C:\\models\\a.gguf\nhf-repo = someone/model")]
    [InlineData(" a", @"C:\models\a.gguf")]
    public void A_name_or_file_that_would_make_a_line_of_its_own_is_refused(string name, string file)
    {
        var (text, problem) = ModelPreset.Text([new PresetModel(name, file, PresetRole.Chat)]);

        Assert.Null(text);
        Assert.NotNull(problem);
    }

    [Fact]
    public void Only_the_keys_of_the_roles_are_ever_written()
    {
        // Every key of the preset is an option of the server: nothing but these may enter it (local-system.md D2).
        var (text, _) = ModelPreset.Text(
        [
            new PresetModel("a", @"C:\m\a.gguf", PresetRole.Chat),
            new PresetModel("b", @"C:\m\b.gguf", PresetRole.Embedding),
            new PresetModel("c", @"C:\m\c.gguf", PresetRole.Reranker),
        ]);
        var keys = text!.Split('\n').Where(line => line.Contains(" = ")).Select(line => line[..line.IndexOf(" = ", StringComparison.Ordinal)]).ToHashSet();

        Assert.Equal(["embedding", "load-on-startup", "model", "pooling", "rerank", "version"], keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_chat_model_is_taken_from_the_files_of_the_folder()
    {
        string[] files = [@"C:\m\a.gguf", @"C:\m\Qwen.gguf"];

        Assert.Equal([new PresetModel("Qwen", @"C:\m\Qwen.gguf", PresetRole.Chat)], ModelPreset.FromChoices(files, "qwen"));
        Assert.Empty(ModelPreset.FromChoices(files, "gone"));
        Assert.Empty(ModelPreset.FromChoices(files, string.Empty));
    }

    [Fact]
    public void The_model_files_of_a_folder_leave_out_the_projectors_and_other_files()
    {
        using var temp = new TempFolder("axChat");
        foreach (var name in new[] { "b.gguf", "A.gguf", "mmproj-b.gguf", "notes.txt" })
        {
            File.WriteAllText(Path.Combine(temp.Path, name), "x");
        }

        Assert.Equal(["A.gguf", "b.gguf"], ModelPreset.FilesIn(temp.Path).Select(Path.GetFileName));
        Assert.Empty(ModelPreset.FilesIn(Path.Combine(temp.Path, "gone")));
    }
}
