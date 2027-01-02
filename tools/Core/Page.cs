using System.Text;
using Core.Read;

namespace Core;

/// <summary>docs/axKit/core-graph.md, written from the tables. It holds no count, so that it changes only when a table does.</summary>
public static class Page
{
    public const string Name = "core-graph.md";

    private const string Top = """
        # The core as one graph

        Written by `tools/Core/core-graph.ps1` from the tables of `tools/Core`. Do not edit.

        The core is what axKit stands on: the decisions, the words, the contract tables, the rules, the practices and the checks.
        `tools/Core` reads them from their files at each run as one graph, holds them to the laws below, and writes the graph
        nowhere. It is a program of its own, which references nothing and which nothing references. It reads files, makes no
        request of a network, and starts no program but git.

        ## What it proves, and what it does not

        - It proves structure: that nothing is unlinked, lost, circular or unheld, but for what waits by name.
        - It does not prove that a sentence says what its decision meant. A second reader does that at a change.
        - It holds against slips and drift, and it makes tampering visible. It does not hold against code that already runs as
          the user (D-965): such code can change the files, this tool and git's record alike.
        - A change of a decision the maintainer approved needs their yes, in a question that shows the old words and the new
          ones. That rests on the coordinator's honest record of the answer, which the kept conversation can be compared with.
          The tool sees that the words did not change, that an approved decision stays approved or is replaced, and that its
          weight did not fall. It does not see that the maintainer was asked: no tool keeps that answer with the row yet (the
          proposal u152-a-changed-decision-was-asked).

        ## The commands

        Each from the repository's top, after `dotnet run --project tools\Core -c Release --`.

        - `check`: every law over the whole core, and a line for each thing that does not hold. `check --mend` takes the lines
          out of `waiting.json` that name what holds now, and refuses when more than one line and more than a third of a law's
          would go at once, since a reader that sees nothing looks the same; no command puts one in.
        - `break-in`: every known damage, planted alone in a copy in memory, with `refused, by` its law or `got through`; then
          each walk whole, which every law must let through. `break-in --walked <folder>` writes the files a walk changes, as it
          leaves them, so that they can be built.
        - `inventory`: what was read of each kind, each law with what it looked at, what falls if one check is taken out, the
          decisions of weight high that come to no check, and the digest of each file the checker is made of, with what changed. `inventory --graph <file>` writes the whole graph as
          GraphML, so that any other program can compute the same as a second opinion.
        - `inventory --page` writes this page, `suite.md` (every app with what each table says of it) and the rows of the apps in
          `map.json`, which come from `AppTable`.
        - `--since <commit>` names the trusted commit. Without it, it is the last one shared with origin/main. `--root <folder>`
          judges another checkout, and `--tables <folder>` by the kinds and laws of another: an earlier judge over newer files.

        The laws that compare with the trusted commit are the methods accounted and same, but for read-whole. They are not
        judged, and the check says so of each, where the trusted commit is HEAD and no file differs from it, and where there is
        no origin/main and no `--since`. GitHub's build is such a place: it has the pushed commit alone. So these laws hold on
        this computer, where `tools\pages.ps1 -Check` runs the check before a commit and before a push, and not on GitHub until
        its workflow gives the commit before the push (the proposal u152-earlier-judge).

        The exit code is 0 when all holds, 1 when something does not, 2 when the call is wrong, and 3 when the core could not be
        judged, which is never a pass. A law about what is not in this repository says "not judged here", and never that it passed.

        ## How an answer is known to be right

        Every method walks the whole graph: no sample, no estimate, no threshold. Each answer carries its evidence, and a second,
        small piece of code (`Proof.cs`), which shares only the reading of the files, checks that evidence by itself. Where it
        does not agree the tool stops, and nothing it said counts.

        - **link**: a link that leads nowhere is looked for again under every name of every node. Whether two places have one name,
          end in the name of their top folder or have a dot is read off the names, and has no second checker.
        - **reach**: for what is reached the path; for what is not, the closed set that no link leaves.
        - **circle**: strongly connected components, each that is a knot with one circle of it; for a circle its links, for none an order of all nodes in which every link
          goes forward.
        - **alone**: one walk from the node with the most links, in both directions; for an island the closed set.
        - **one-check**: each check taken out in turn and the walk made again, compared with a cut computed by flow; for a weak
          point the path to its one check, and the closed set that is left without it.
        - **accounted**: the names of the trusted commit against those of now, and the fewest of each kind, and that an app
          that was planned and is open to programs now has a decision that says so, which no second checker counts; the rows of a
          contract table are counted a second time as plain lines.
        - **same**: the words of the trusted commit against those of now.

        The tests run the walks, the circles and the cut, each beside its second checker, on graphs whose answer is known by hand and
        on every graph of up to four nodes, against a plain count by force (`CoreGraphTests`).

        ## The tables, and how each grows

        - `kinds.json`: what the core is made of. A new table of the core is one row; a reader is written only for a new form.
        - `laws.json`: what must hold. A row needs its decision and its break-in.
        - `break-ins.json`: the known damages. What the maintainer names stays for good. A walk in it is a change made in steps:
          all of them together hold, and a break-in leaves each one out.
        - `waiting.json`: what does not hold yet, by name, with its reason and its item. It only shrinks: a new line stands under
          a reason of its own, written in the same commit.
        - `map.json`: the map of the repository, a row for each place. The rows of the apps in it are written, never typed.

        The tables are read into the graph as its own nodes, so that the locks answer to the same laws as the core. A new method,
        or another table, needs the maintainer's yes. A row does not.
        """;

    public static string Of(Tables tables)
    {
        var page = new StringBuilder(Top.ReplaceLineEndings("\n")).Append('\n');
        page.Append("\n## The laws\n");
        foreach (var law in tables.Laws)
        {
            page.Append($"\n- **{law.Id}** ({law.Method}, {law.Decision}): {law.Says}{(law.MayWait ? " What does not hold yet waits by name." : "")} Proven by: {string.Join(", ", law.BreakIns)}.");
        }

        page.Append("\n\n## The break-ins\n");
        foreach (var one in tables.BreakIns)
        {
            page.Append($"\n- **{one.Id}**: {one.Says} {one.Law} refuses it. Named by {one.By}.");
        }

        page.Append("\n\n## The kinds\n");
        foreach (var kind in tables.Kinds)
        {
            page.Append($"\n- **{kind.Kind}**: {kind.Says}, from {string.Join(", ", kind.From.Select(from => $"`{from}`"))}{(kind.WhenNamed ? "; only what something names" : "")}.");
            foreach (var link in kind.Links)
            {
                page.Append($" Its {link.Member} leads to {string.Join(" or ", link.To)}{(link.Back.Count > 0 ? $", named back by {string.Join(" and ", link.Back)}" : "")}.");
            }
        }

        return page.Append('\n').ToString();
    }
}
