using AxChat.Core;
using AxKit.Core;

namespace AxChat.Tests;

/// <summary>
/// axChat's smaller pure pieces (docs/axChat/SPEC.md): the conversation resent each request (CH-5.1), the model
/// after Go (CH-2.2), the presets (CH-3.2), the kept key (CH-7.3), the settings (CH-8.3), the caution's words (CH-6.1).
/// </summary>
public sealed class ChatTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    private string Folder => _temp.Path;

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void The_conversation_alternates_and_a_message_without_a_reply_is_taken_back()
    {
        var conversation = new Conversation();
        conversation.AddMessage("one");
        conversation.AddReply("   ");
        Assert.Empty(conversation.Turns);

        conversation.AddMessage("two");
        conversation.AddReply("reply");
        conversation.AddMessage("three");
        Assert.Equal("three", conversation.TakeBackMessage());
        Assert.Null(conversation.TakeBackMessage());
        Assert.Equal([new Turn(Role.User, "two"), new Turn(Role.Assistant, "reply")], conversation.Turns);

        conversation.SystemPrompt = "Be brief.";
        Assert.Equal(Role.System, conversation.ForRequest()[0].Role);
        conversation.Model = "m";
        conversation.Clear();
        Assert.Empty(conversation.Turns);
        Assert.Equal("m", conversation.Model);
    }

    [Fact]
    public void One_model_is_taken_several_are_offered_none_gives_the_default()
    {
        Assert.Equal(("a", (IReadOnlyList<string>)[], 0), ModelChoice.Of(["a"], ""));
        Assert.Equal(("dflt", (IReadOnlyList<string>)[], 0), ModelChoice.Of([], "dflt"));
        var (taken, offered, start) = ModelChoice.Of(["a", "b", "c"], "B");
        Assert.Null(taken);
        Assert.Equal(["a", "b", "c"], offered);
        Assert.Equal(1, start);
        Assert.Equal(0, ModelChoice.Of(["a", "b"], "z").Start);
    }

    [Theory]
    [InlineData("C:\\Temp\\axkit-tools\\models\\qwen2.5-0.5b-instruct-q4_k_m.gguf", "qwen2.5-0.5b-instruct-q4_k_m")]
    [InlineData("/models/llama-3.gguf", "llama-3")]
    [InlineData("gpt-4o-mini", "gpt-4o-mini")]
    [InlineData("", "none")]
    public void A_models_id_is_said_by_its_files_name(string id, string shown) => Assert.Equal(shown, ModelChoice.Shown(id));

    [Fact]
    public void The_presets_speak_openai_chat_and_llama_cpp_is_at_its_default_port()
    {
        Assert.Equal(["llama.cpp server", "OpenAI-compatible server"], Dialects.Presets.Select(dialect => dialect.Name));
        Assert.All(Dialects.Presets, dialect => Assert.Equal(OpenAiChat.Name, dialect.Protocol));
        Assert.Equal("https://127.0.0.1:9931", Dialects.LlamaCpp.DefaultAddress);
        Assert.Equal("", Dialects.OpenAiCompatible.DefaultAddress);
        Assert.Same(Dialects.OpenAiCompatible, Dialects.Find("openai-compatible server"));
        Assert.Same(Dialects.LlamaCpp, Dialects.Find("a dialect of a later version"));
    }

    [Fact]
    public void A_key_is_kept_protected_for_this_account_in_a_file_named_by_no_address()
    {
        var address = new Uri("http://127.0.0.1:9931");
        Assert.Null(ChatKeys.Read(Folder, address));
        Assert.True(ChatKeys.Keep(Folder, address, "fixture-key-not-secret"));

        var file = Assert.Single(Directory.GetFiles(Folder));
        var written = File.ReadAllText(file);
        Assert.DoesNotContain("fixture-key", written, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", file, StringComparison.Ordinal);
        Assert.Equal("fixture-key-not-secret", ChatKeys.Read(Folder, address));
        Assert.Null(ChatKeys.Read(Folder, new Uri("http://127.0.0.1:9932")));

        Assert.True(ChatKeys.Forget(Folder, address));
        Assert.False(ChatKeys.Forget(Folder, address));
        Assert.Null(ChatKeys.Read(Folder, address));
    }

    [Fact]
    public void The_settings_keep_the_connection_without_a_key_and_drop_an_address_the_form_would_refuse()
    {
        var path = Path.Combine(Folder, "axChat.json");
        var settings = ChatSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.SpeakReplies);
        Assert.False(settings.ShowThinking);

        settings.Dialect = "llama.cpp server";
        settings.Address = "https://127.0.0.1:9931";
        settings.Model = "qwen";
        settings.Save(path);
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("key", text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("https://127.0.0.1:9931", ChatSettings.Load(path, out _).Address);

        File.WriteAllText(path, text.Replace("https://127.0.0.1:9931", "ftp://api.example.com", StringComparison.Ordinal));
        Assert.Equal("", ChatSettings.Load(path, out _).Address);
        // C5: a plain http address of an earlier version is offered again, for the form to refuse with why.
        File.WriteAllText(path, text.Replace("https://127.0.0.1:9931", "http://127.0.0.1:9931", StringComparison.Ordinal));
        Assert.Equal("http://127.0.0.1:9931", ChatSettings.Load(path, out _).Address);
    }

    [Fact]
    public void The_caution_says_who_wrote_it_that_it_can_be_wrong_that_nothing_was_checked_or_run_and_whose_choice_it_is()
    {
        var words = AiCaution.Replies("qwen");
        Assert.Contains("written by qwen, an AI model", words, StringComparison.Ordinal);
        Assert.Contains("It can be wrong", words, StringComparison.Ordinal);
        Assert.Contains("axKit has checked none of it", words, StringComparison.Ordinal);
        Assert.Contains("axChat runs nothing a reply holds", words, StringComparison.Ordinal);
        Assert.Contains("your own choice", words, StringComparison.Ordinal);
        Assert.Contains(ChatTranscript.AiLabel, words, StringComparison.Ordinal);
    }
}
