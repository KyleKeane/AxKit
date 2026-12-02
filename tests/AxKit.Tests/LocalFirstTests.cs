namespace AxKit.Tests;

/// <summary>
/// Local first (root CLAUDE.md rule 8; docs/axKit/SPEC.md G6, B-15, AX-11.11): axKit's own code makes network requests
/// in three places, the updater, the report sender and axChatLocal's requests to the chat server the user names (since
/// 2026-11-30, docs/axChatLocal/SPEC.md CH-7, its file of requests and, since batch C2, the one of llama.cpp's router, CH-10.3, to the same server), and nowhere else; an access layer reaches the network only
/// through the program it runs. tools/outside-calls.ps1 -Check already refuses a network call without its
/// "Outside call, network" comment; this test holds where such a comment may stand, so that a standalone app, or any
/// other code, cannot start talking to the network unseen (the maintainer, 2026-11-22: standalone apps "should be as
/// barebones functional as possible and avoid any network requests"; 2026-11-16: every policy a mechanical check).
/// </summary>
public sealed class LocalFirstTests
{
    /// <summary>
    /// The three places (axChatLocal's in its two files of requests and, since 2026-12-02, its address rule, which asks
    /// Windows' resolver for a server's name so that only local addresses are connected to, CH-7.2), and the one HTTP
    /// client they share, from the repository's root.
    /// </summary>
    private static readonly string[] NetworkPlaces = ["src/AxKit.Core/Updates/", "src/AxKit.Core/Reports/", "src/AxKit.Core/AxKitHttp.cs", "src/AxChatLocal.Core/ChatRun.cs", "src/AxChatLocal.Core/RouterRun.cs", "src/AxChatLocal.Core/AddressRule.cs"];

    [Fact]
    public void Only_the_updater_the_report_sender_and_axChatLocal_reach_the_network()
    {
        var root = SourceTexts.RepositoryRoot();
        var outside = new List<string>();
        var inside = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (!line.Contains("Outside call, network", StringComparison.Ordinal))
                {
                    continue;
                }

                if (NetworkPlaces.Any(place => relative.StartsWith(place, StringComparison.Ordinal)))
                {
                    inside++;
                }
                else
                {
                    outside.Add($"{relative}:{number}");
                }
            }
        }

        Assert.True(outside.Count == 0, "A network request outside the updater, the report sender and axChatLocal's requests (rule 8): " + string.Join(", ", outside));
        // The comments are there to be found: a reading that found none would hold nothing.
        Assert.True(inside > 0, "No \"Outside call, network\" comment found in the updater and the report sender.");
    }
}
