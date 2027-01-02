namespace AxKit.Core;

/// <summary>The class of what an app's window holds; the class decides the rules (docs/axKit/road-to-6.md section 4, decision 4 of the afternoon).</summary>
public enum DataClass
{
    /// <summary>Content that is or may be a secret: unlocked by a secret the user typed, or kept in memory alone. The sensitive apps.</summary>
    Secret,

    /// <summary>The user's own documents and records, and what a program under an access layer shows: files, a shell's output, a repository, a conversation Claude Code holds.</summary>
    Personal,

    /// <summary>What the user wrote for the app itself: lists, templates, workflows.</summary>
    UserContent,

    /// <summary>The app's own settings alone.</summary>
    Settings,

    /// <summary>Nothing the user wrote or keeps.</summary>
    NothingPersonal,
}
