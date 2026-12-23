using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Transcript;

namespace AxChatLocal.Tests;

/// <summary>
/// axChatLocal's smaller pure pieces (docs/axChatLocal/SPEC.md): the conversation resent each request (CH-5.1), the model
/// after Go (CH-2.2), the presets (CH-3.2), the kept key (CH-7.3), the settings (CH-8.3), the caution's words (CH-6.1).
/// </summary>
public sealed class ChatTests : IDisposable
{
    private readonly TempFolder _temp = new("axChatLocal");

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
    public void A_reply_asked_before_a_kept_conversation_was_opened_is_not_its_own()
    {
        // A message sent, then a kept conversation opened in its place while the reply came, then the reply's end. The
        // window adds a reply only while its conversation is still the one shown.
        var conversation = new Conversation();
        conversation.AddMessage("Name three colours.", 1);
        var askedIn = conversation.Identity;

        conversation.Clear();
        conversation.Load([new Turn(Role.User, "kept question"), new Turn(Role.Assistant, "kept answer")]);

        Assert.False(conversation.IsStill(askedIn));
        Assert.Equal(["kept question", "kept answer"], conversation.Turns.Select(turn => turn.Text));

        // A load alone (no clear before it) is another conversation too, and so is a new one after Ctrl+N.
        var opened = conversation.Identity;
        conversation.Load([new Turn(Role.User, "kept question"), new Turn(Role.Assistant, "kept answer")]);
        Assert.False(conversation.IsStill(opened));
        var again = conversation.Identity;
        conversation.Clear();
        Assert.False(conversation.IsStill(again));

        // A reply in the same conversation is its own.
        conversation.AddMessage("one more", 1);
        var same = conversation.Identity;
        conversation.AddReply("an answer");
        Assert.True(conversation.IsStill(same));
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
    public void The_caution_names_the_model_as_said_or_the_servers_model_for_none()
    {
        // One rule for every caution, the kept conversation's among them (CH-6.1).
        Assert.Equal("llama-3", ModelChoice.CautionWho("/models/llama-3.gguf"));
        Assert.Equal(ModelChoice.ServersModel, ModelChoice.CautionWho(""));
        Assert.Equal(ModelChoice.ServersModel, ModelChoice.CautionWho(null));
        Assert.Equal(ModelChoice.ServersModel, ModelChoice.CautionWho(" "));
        Assert.Equal(ModelChoice.NoModel, ModelChoice.Shown(null));
    }

    [Fact]
    public void The_presets_speak_openai_chat_and_llama_cpp_is_at_its_default_port()
    {
        Assert.Equal(["llama.cpp server", "OpenAI-compatible server"], Dialects.Presets.Select(dialect => dialect.Name));
        Assert.All(Dialects.Presets, dialect => Assert.Equal(OpenAiChat.Name, dialect.Protocol));
        Assert.Equal("http://127.0.0.1:9931", Dialects.LlamaCpp.DefaultAddress);
        Assert.NotNull(AddressRule.Check(Dialects.LlamaCpp.DefaultAddress).Address);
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
    public void A_key_is_refused_by_401_and_403_alone()
    {
        Assert.True(ChatKeys.Refused(401));
        Assert.True(ChatKeys.Refused(403));
        Assert.False(ChatKeys.Refused(400));
        Assert.False(ChatKeys.Refused(0));
    }

    [Fact]
    public void A_kept_key_is_read_back_by_its_address_and_a_blob_of_another_purpose_is_none()
    {
        var folder = Path.Combine(Folder, "keys");
        var address = AddressRule.Check("http://127.0.0.1:9931").Address!;
        var other = AddressRule.Check("http://127.0.0.1:9932").Address!;
        Assert.Null(ChatKeys.Read(folder, address));

        Assert.True(ChatKeys.Keep(folder, address, "fixture-key-not-secret"));
        // A blob of this account's protected for no purpose, or for another, is no key.
        File.WriteAllText(ChatKeys.FileFor(folder, other), UserSecret.Protect("fixture-key-not-secret"));

        Assert.Equal("fixture-key-not-secret", ChatKeys.Read(folder, address));
        Assert.Null(ChatKeys.Read(folder, other));
        Assert.Equal(ChatKeys.FileFor(folder, address), Path.Combine(folder, ChatKeys.NameFor(address)));
    }

    [Fact]
    public void The_settings_keep_the_connection_without_a_key_and_drop_one_whose_address_the_page_would_refuse()
    {
        var path = Path.Combine(Folder, "axChatLocal.json");
        var settings = ChatSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(ReplySpeechMode.All, settings.ReplySpeech);
        Assert.False(settings.ShowThinking);

        Assert.True(settings.Change(path, changed =>
            ((ChatSettings)changed).Connections = [new KeptConnection { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", Model = "qwen" }]));
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("key", text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("http://127.0.0.1:9931", Assert.Single(ChatSettings.Load(path, out _).Connections).Address);

        File.WriteAllText(path, text.Replace("http://127.0.0.1:9931", "ftp://127.0.0.1", StringComparison.Ordinal));
        Assert.Empty(ChatSettings.Load(path, out _).Connections);
        // An address outside this computer and the local network is not offered again either.
        File.WriteAllText(path, text.Replace("http://127.0.0.1:9931", "https://93.184.216.34", StringComparison.Ordinal));
        Assert.Empty(ChatSettings.Load(path, out _).Connections);
    }

    [Fact]
    public void The_options_start_as_the_window_was_before_they_had_switches()
    {
        // CH-8.1: the chimes, the music while a reply is on its way, Done and Queued said, every line spoken.
        var settings = ChatSettings.Load(Path.Combine(Folder, "none.json"), out var error);
        Assert.Null(error);
        Assert.True(settings.SoundOnBell);
        Assert.True(settings.WorkingMusic);
        Assert.False(settings.BackgroundAlert);
        Assert.True(settings.AnnounceDone);
        Assert.True(settings.AnnounceQueued);
        Assert.Equal(ReplySpeechMode.All, settings.ReplySpeech);
    }

    [Theory]
    [InlineData("false", ReplySpeechMode.None)]
    [InlineData("true", ReplySpeechMode.All)]
    public void A_file_with_the_old_speak_replies_switch_keeps_its_choice_and_loses_the_old_member(string speakReplies, ReplySpeechMode expected)
    {
        // CH-8.3: Speak replies was a switch (speakReplies); its off is the choice none, and the next change writes
        // the choice under replySpeech and the old member no more. The file's other values stay.
        var path = Path.Combine(Folder, "old-" + speakReplies + ".json");
        File.WriteAllText(path, "{\"speakReplies\": " + speakReplies + ", \"showThinking\": true, \"soundOnBell\": false, \"lastConnection\": \"\"}");

        var settings = ChatSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(expected, settings.ReplySpeech);
        Assert.True(settings.ShowThinking);
        Assert.False(settings.SoundOnBell);

        Assert.True(settings.Change(path, changed => ((ChatSettings)changed).AnnounceDone = false));
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("speakReplies", text, StringComparison.OrdinalIgnoreCase);
        var again = ChatSettings.Load(path, out _);
        Assert.Equal(expected, again.ReplySpeech);
        Assert.True(again.ShowThinking);
        Assert.False(again.SoundOnBell);
        Assert.False(again.AnnounceDone);
    }

    [Fact]
    public void The_caution_says_who_wrote_it_that_it_can_be_wrong_that_nothing_was_checked_or_run_and_whose_choice_it_is()
    {
        var words = AiCaution.Replies("qwen");
        Assert.Contains("written by qwen, an AI model", words, StringComparison.Ordinal);
        Assert.Contains("It can be wrong", words, StringComparison.Ordinal);
        Assert.Contains("axKit has checked none of it", words, StringComparison.Ordinal);
        Assert.Contains("axChatLocal runs nothing a reply holds", words, StringComparison.Ordinal);
        Assert.Contains("your own choice", words, StringComparison.Ordinal);
        Assert.Contains(ChatTranscript.AiLabel, words, StringComparison.Ordinal);
    }
}
