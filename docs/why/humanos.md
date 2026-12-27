# humanOS: the maintainer and the agents change their tools together

axKit is built by AI agents with tools I build for them, and the tools change as the work shows what is missing or
hard. This page names that process and states how it runs, as of 2026-12-27.

## The name

1. humanOS stands for Humanistic Ultrastable Mutual Aid Networks Of Support. The name is my choice, of 2026-12-27.
2. **Humanistic**: the system serves a person's goals: I set them, and what only I decide is in
   [the working process](../axKit/working-process.md), section 4.
3. **Ultrastable**: the system stays within fixed bounds by changing its own structure when a disturbance pushes it
   out of them.
4. **Mutual aid**: support runs in both directions between the participants.
5. **Networks**: the participants are joined by shared files and tools: the repository, the units, the reports and
   the records.
6. **Of support**: what passes through the network is tools, words and checks that let each participant finish its
   work.
7. I chose the word ultrastable for structures that stay stable while they keep changing, inside a wider world that
   changes around them.

## Ultrastable: Ashby's word

1. The word is W. Ross Ashby's, from *Design for a Brain* (1952) and *An Introduction to Cybernetics* (1956). See
   [Sources](sources.md).
2. In Ashby's account, an ultrastable system keeps its essential variables within bounds. When a disturbance pushes
   one of them out, the system changes its own structure until they are back within bounds.
3. Ashby's system has two loops: an ordinary feedback loop that acts all the time, and a second loop that changes
   the first only when an essential variable leaves its bounds.
4. Materials science uses the same word for glasses whose slow deposition makes them unusually stable.
5. Applied: when a tool or a protocol fails an agent, the failure is recorded; the tool, the words or the protocol
   are changed; and the system settles again.
6. The bounds stay where they are: the guard, the tests, the hand-back and my decisions. What changes is the
   structure inside them: the tools, the standing words and the protocols between the participants.
7. The ordinary loop is the work of each unit with the tools as they are. The second loop is the friction review
   and the changes it leads to.

## The loop as it runs

1. A contributor is an AI agent with no shell. It works in a worktree of its own, through the tools of the
   development server alone, each tool one script ([the development MCP](../axKit/dev-mcp.md)).
2. It takes a unit from the queue (`next_assignment`): a brief, the files it may change, the tests that must pass
   and a "Done when" line.
3. When a step is awkward, repeated or brittle, or wants a tool that is not there, it flags the step in one call,
   `flag_friction`, with the steps it took, and goes on; it builds no tool or helper of its own.
4. Related work it finds goes into its report. The coordinator, not the contributor, writes the priorities list and
   the plan.
5. It hands back through `hand_back`, which checks every condition and names what to mend.
6. The coordinator, the AI assistant in the main session, reads the report, the flags and the diff, and brings the
   unit into the repository. No contributor commits or pushes.
7. The coordinator decides what each flag becomes: a tool of the development server or of the coordinator's
   server, a check, a row of a table, or a change of the standing words every agent is given
   ([the working process](../axKit/working-process.md), section 3); or it drops the flag with its reason.
8. The friction review counts the frictions at fixed moments, never by a count or by time elapsed: at each phase's
   close, and at the two pilot rounds of the development sprint. Its table is
   [frictions.json](../axKit/frictions.json); its moments, [inventories.json](../axKit/inventories.json).
9. The review reads the coordinator's own records as well as the agents', and the coordinator's tools are changed
   by it too. Both sides change.

## Pilot round one

1. Pilot round one ran on 2026-12-27, the first instance of this loop with a contributor.
2. One contributor, a Sonnet model, did a real unit through the development server alone.
3. It flagged that a long hand-back gave no output while it ran, and that its client dropped the call.
4. It flagged that a shared list it had to add a line to was not named in its brief.
5. Both were mended: the first with progress notices while a long call runs, the second in the standing words the
   agents are given.

## Mutual aid

1. [The agents page](agents.md) applies the models of disability to the agents. This page adds that the support
   runs both ways: I build tools for the agents so that they can build tools for me.
2. A tool built from one agent's flag serves the agents that come after it.
3. The network is held stable by its limits, not by any one participant. No agent, the coordinator included, moves
   a limit alone: a change to the guard or to the table of the roles is asked of me.

## Limits

1. The network is small: one maintainer, one coordinator, up to ten agents at once, one repository.
2. No claim is made here about what an agent experiences.

Next: [Sources](sources.md).
