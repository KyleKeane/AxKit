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
7. The ordinary loop is the work of each unit with the tools as they are. The second loop is the change of a tool,
   a word or a protocol when a unit's report or a refusal shows it failing.

## The loop as it runs

1. A builder is an AI agent in a worktree of its own. It works one unit: a brief, the files it may change, the
   tests that must pass and a "Done when" line.
2. It hands back through `tools/hand-back.ps1`, which checks every condition and names what to mend.
3. Its report names what was hard, what it could not check and what looks wrong. The coordinator, not the builder,
   writes the priorities list and the plan.
4. The coordinator, the AI assistant in the main session, reads the report and the diff, and brings the unit into
   the repository. No builder commits or pushes.
5. The coordinator decides what each friction becomes: an item of the priorities list, a tool, a check, a row of a
   table, or a change of the standing words every agent is given
   ([the working process](../axKit/working-process.md), section 3); or it drops it with its reason.
6. The named inventories and their moments are one table, [inventories.json](../axKit/inventories.json).
7. The coordinator's own records are read as well as the agents', and the coordinator's tools are changed too. Both
   sides change.

## The contributor route, tried and left

1. A contributor route was tried in December 2026 and left on 2026-12-29: an agent with no shell worked a unit
   through a development server of its own, flagged each awkward step in one call, and the coordinator answered
   each flag at an intake before the bring; a friction review counted the flags at fixed moments.
2. Pilot round one ran on 2026-12-27. One contributor, a Sonnet model, did a real unit through the development
   server alone. It flagged that a long hand-back gave no output while it ran, and that a shared list it had to add
   a line to was not named in its brief. Both were mended.
3. The route was a second road to the same hand-back, and nothing used it after its pilot. It left with its server,
   its flags, the intake and the review.

## Mutual aid

1. [The agents page](agents.md) applies the models of disability to the agents. This page adds that the support
   runs both ways: I build tools for the agents so that they can build tools for me.
2. A tool built from one agent's report serves the agents that come after it.
3. The network is held stable by its limits, not by any one participant. No agent, the coordinator included, moves
   a limit alone: a change to the guard or to the table of the roles is asked of me.

## Limits

1. The network is small: one maintainer, one coordinator, up to ten agents at once, one repository.
2. No claim is made here about what an agent experiences.

Next: [Sources](sources.md).
