using AxChatLocal.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>The router's preset, written by axKit from the user's choices (<see cref="ModelPreset"/>, SPEC.md CH-10.4): its text, what can never enter it, the model files of a folder.</summary>
public sealed class ModelPresetTests
{
    [Fact]
    public void The_chat_model_is_a_section_named_as_the_router_names_its_file_loaded_at_the_start_with_its_context_and_one_slot()
    {
        var (text, problem) = ModelPreset.Text([new PresetModel("qwen2.5-0.5b-instruct-q4_k_m", @"C:\models\qwen2.5-0.5b-instruct-q4_k_m.gguf")], 8192);

        Assert.Null(problem);
        Assert.Equal(
            "; Written by axChatLocal from your choices (Session, Models); every start writes it again.\n" +
            "version = 1\n" +
            "\n[qwen2.5-0.5b-instruct-q4_k_m]\n" +
            "model = C:\\models\\qwen2.5-0.5b-instruct-q4_k_m.gguf\n" +
            "load-on-startup = true\n" +
            "ctx-size = 8192\n" +
            "parallel = 1\n",
            text);
    }

    [Fact]
    public void No_preset_is_empty_of_its_version()
    {
        Assert.EndsWith("version = 1\n", ModelPreset.Text([], 8192).Text);
    }

    [Theory]
    [InlineData(1023)]
    [InlineData(262145)]
    [InlineData(0)]
    [InlineData(-8192)]
    public void A_context_size_out_of_bounds_is_never_written(int size)
    {
        var (text, problem) = ModelPreset.Text([new PresetModel("a", @"C:\m\a.gguf")], size);

        Assert.Null(text);
        Assert.Equal("Type the context size as a number from 1024 to 262144, or leave it empty for 8192", problem);
    }

    [Theory]
    [InlineData("", null, 8192)]
    [InlineData("  ", null, 8192)]
    [InlineData("1024", null, 1024)]
    [InlineData(" 16384 ", null, 16384)]
    [InlineData("262144", null, 262144)]
    [InlineData("1023", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("262145", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("99999999999", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("8k", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("8 192", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("-2048", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("+2048", ModelPreset.ContextSizeWords, 8192)]
    [InlineData("\u0668\u0661\u0669\u0662", ModelPreset.ContextSizeWords, 8192)]
    public void The_context_size_typed_on_the_page_is_digits_alone_within_the_bounds(string typed, string? problem, int size)
    {
        Assert.Equal(problem, ModelPreset.ContextSizeProblem(typed));
        Assert.Equal(size, ModelPreset.ContextSizeOf(typed));
    }

    [Theory]
    [InlineData("a]\n[evil", @"C:\models\a.gguf")]
    [InlineData("name = value", @"C:\models\a.gguf")]
    [InlineData("a", "C:\\models\\a.gguf\nhf-repo = someone/model")]
    [InlineData(" a", @"C:\models\a.gguf")]
    public void A_name_or_file_that_would_make_a_line_of_its_own_is_refused(string name, string file)
    {
        var (text, problem) = ModelPreset.Text([new PresetModel(name, file)], 8192);

        Assert.Null(text);
        Assert.NotNull(problem);
    }

    [Fact]
    public void Only_five_keys_are_ever_written()
    {
        // Every key of the preset is an option of the server: nothing but these may enter it (local-system.md D2).
        var (text, _) = ModelPreset.Text([new PresetModel("a", @"C:\m\a.gguf"), new PresetModel("b", @"C:\m\b.gguf")], 4096);
        var keys = text!.Split('\n').Where(line => line.Contains(" = ")).Select(line => line[..line.IndexOf(" = ", StringComparison.Ordinal)]).ToHashSet();

        Assert.Equal(["ctx-size", "load-on-startup", "model", "parallel", "version"], keys.Order(StringComparer.Ordinal));
        Assert.Equal(2, text.Split('\n').Count(line => line == "ctx-size = 4096"));
        Assert.Equal(2, text.Split('\n').Count(line => line == "parallel = 1"));
    }

    [Fact]
    public void The_chat_model_is_taken_from_the_files_of_the_folder()
    {
        string[] files = [@"C:\m\a.gguf", @"C:\m\Qwen.gguf"];

        Assert.Equal([new PresetModel("Qwen", @"C:\m\Qwen.gguf")], ModelPreset.FromChoices(files, "qwen"));
        Assert.Empty(ModelPreset.FromChoices(files, "gone"));
        Assert.Empty(ModelPreset.FromChoices(files, string.Empty));
    }

    [Fact]
    public void The_model_files_of_a_folder_leave_out_the_projectors_and_other_files()
    {
        using var temp = new TempFolder("axChatLocal");
        foreach (var name in new[] { "b.gguf", "A.gguf", "mmproj-b.gguf", "notes.txt" })
        {
            File.WriteAllText(Path.Combine(temp.Path, name), "x");
        }

        Assert.Equal(["A.gguf", "b.gguf"], ModelPreset.FilesIn(temp.Path).Select(Path.GetFileName));
        Assert.Empty(ModelPreset.FilesIn(Path.Combine(temp.Path, "gone")));
    }
}
