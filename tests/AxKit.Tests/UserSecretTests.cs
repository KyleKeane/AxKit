using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The user's secret store (DPAPI; axChatLocal's keys and kept conversations, the reports key): a text comes back for the same account, and nonsense is null, never an exception.</summary>
public sealed class UserSecretTests
{
    [Fact]
    public void A_protected_text_comes_back_and_nonsense_is_null()
    {
        var kept = UserSecret.Protect("a token of the user's");
        Assert.NotEqual("a token of the user's", kept);
        Assert.Equal("a token of the user's", UserSecret.Unprotect(kept));
        Assert.Null(UserSecret.Unprotect("not base64!"));
        Assert.Null(UserSecret.Unprotect(Convert.ToBase64String([1, 2, 3])));
    }

    [Fact]
    public void A_text_protected_for_a_purpose_comes_back_only_for_that_purpose()
    {
        var kept = UserSecret.Protect("a conversation", AxChatLocal.Core.KeptConversations.Purpose);

        Assert.Equal("a conversation", UserSecret.Unprotect(kept, AxChatLocal.Core.KeptConversations.Purpose));
        Assert.Null(UserSecret.Unprotect(kept, AxChatLocal.Core.ChatKeys.Purpose));
        Assert.Null(UserSecret.Unprotect(kept, AxChatLocal.Core.KeptConnection.PromptPurpose));
        Assert.Equal(["axChatLocal conversation", "axChatLocal key", "axChatLocal system prompt"], [AxChatLocal.Core.KeptConversations.Purpose, AxChatLocal.Core.ChatKeys.Purpose, AxChatLocal.Core.KeptConnection.PromptPurpose]);
        Assert.Null(UserSecret.Unprotect(kept));
        // One without a purpose is read without one, and not for a purpose.
        var plain = UserSecret.Protect("a token");
        Assert.Equal("a token", UserSecret.Unprotect(plain, null));
        Assert.Null(UserSecret.Unprotect(plain, AxChatLocal.Core.ChatKeys.Purpose));
    }
}