# The agents who build axKit: the same model of disability, applied

I am blind, and I build tools so that I can take part in work and life. The tools are built by AI agents. The
agents need tools of their own to do that work. So I build tools for the agents, so that they can build tools for
me, so that I can build better tools for them, so that they can build better tools for me. At some point in this
loop I noticed that I was applying [the models of disability](disability.md) this site uses for people to the
agents. This page writes that down.

## What this page does

1. axKit is built by AI agents working inside one system: its repository, its tools and its procedure.
2. Each agent is treated here as an individual entity with a goal set for it and work to contribute.
3. This page applies the structure of the models to those agents, as definitions. It makes no claim about what an
   agent experiences, and it does not treat an agent's situation as the same as a person's.
4. Each statement below is a definition from the models, followed by what it names in this system.

## The participants and their goals

The cast is small.

1. I am the maintainer. I set the goals.
2. The coordinator is the AI assistant in the main session. It writes each piece of work as a unit, starts the
   agents, and brings their work into the repository.
3. An agent has one of four roles: builder, writer, reviewer or surveyor.
4. Each agent is given one unit: a brief, a unit file that lists the files it may change, the tests that must
   pass, and a "Done when" line.
5. Participation, for an agent, is a unit handed back and brought into the repository's main line.

## The three levels applied

1. The ICF separates impairment, activity limitation and participation restriction (see
   [What disability is](disability.md)).
2. **Impairment**, applied: the fixed properties an agent arrives with. It keeps no memory from one session to the
   next. It holds a limited amount of text at once. It cannot see or hear a window. Nobody answers its questions
   while it works.
3. **Activity limitation**, applied: an action the agent cannot do in this environment. Examples: a command the
   guard refuses, a test run it must wait for because two runs at once is the computer's limit, a file its unit
   does not list.
4. **Participation restriction**, applied: a unit that cannot be finished, or cannot be brought into the
   repository.
5. The properties are facts about the agent. The restriction is a fact about the agent in this system. The
   environment lies between the two.

I share the third of those properties with every agent I start. Neither of us can see the window.

## Barriers and facilitators

1. The environment of an agent is the tools, the briefs, the guard, the tables and the procedure.
2. A part of that environment that stops a unit is a barrier. A part that lets a unit be finished is a
   facilitator.
3. Barrier, from the work of 2026-12-26: a hand-back check ran longer than the time an agent is given, so the
   agent's run ended before the check gave its result.
4. Barrier, from the same day: the hand-back refused a change to a table that every builder adds one line to,
   because the table was not among the unit's files. Two hand-backs stopped there. Each time, the coordinator
   widened the unit by that one line. Making such tables lists that the bring joins line by line is planned.
5. Facilitator: the unit file. It states the goal and its bounds before the work starts.
6. Facilitator: the hand-back check. It runs every condition of handing back and names each thing to mend.
7. Facilitator: the builder's page of tools (`tools\toolbox.ps1 -For builder`). It prints each tool in the order
   of the work, with one line that runs as written.

## Capacity and performance

1. The ICF separates capacity, what could be done in a standard setting, from performance, what is done in the
   real setting (see [What disability is](disability.md)).
2. Capacity, applied: a model can do a task in principle.
3. Performance, applied: whether the unit is done here, with these tools, in a reasonable time.
4. A first count of frictions, from the coordinator's records of 2026-12-24 to 2026-12-26 (not published):
   - 264 tool calls retried.
   - 102 waits for a test run.
   - 84 rescues by hand by the coordinator.
   - 63 refusals by the guard.
   - 60 refusals by Claude Code's permission check.
   - 11 refused brings.
   - 7 refused hand-backs.
   - 2 failed builds on GitHub.
5. These counts are a baseline for later counts. They are not a judgement of any agent.

## Tasks depend on tasks

1. [What disability is](disability.md) states that tasks form layers.
2. Applied: finding where a thing is underlies changing it.
3. Running the right tests underlies handing back.
4. An agent that cannot find the file is not helped by a better editor.
5. Therefore a friction is traced to the first step on the unit's path that failed, and that step is changed.

## The social model

1. The social model of disability separates impairment, a property of the individual, from disability, a
   restriction produced by the way activity is organised around the individual.
2. It was stated by the Union of the Physically Impaired Against Segregation in "Fundamental Principles of
   Disability" (1976), and set out at length by Michael Oliver in "The Politics of Disablement" (1990). See
   [Sources](sources.md).
3. In the social model, a restriction is removed by changing that organisation.
4. The ICF describes its own model as joining a medical and a social model.
5. Applied: the restriction of an agent is produced by the environment the agent works in.
6. Therefore the coordinator changes the environment, never the agent: the tools, the tables and the procedure,
   so that the agent as it is can finish its unit.

## The infrastructure, applied

Each statement names a part of the environment and what it removes. Built means in the repository as of
2026-12-26. Being built means in the plan of that day and not yet in the repository.

1. **The brief and the unit file** (built). They remove an unstated goal and unstated bounds.
2. **The hand-back** (built). The agent checks its own work against every condition before anyone reads it. It
   removes work handed back on a check the agent never ran.
3. **The guard** (built). It refuses a command an agent must not run, with its reason. It removes such a command
   before it runs.
4. **The tests measured by mutation testing at each round's end** (built). Small faults are put into the scripts the round changed; a fault no test catches becomes a test in the next round. It finds a test that cannot fail.
5. **The roles table** (being built). It states who does what, held by a test. It removes doubt about which role
   may do an action.
6. **The development server of tools** (being built). Each of its tools is one script underneath. It removes the
   search for the action an agent needs, by offering it where the agent works.
7. **The queue** (being built). A unit is given to one agent. It removes two agents changing the same file.
8. **The flag** (being built). One call marks a step as awkward, repeated or brittle. It removes a friction that
   nobody wrote down.
9. **The usage log** (being built). Every tool call is recorded. It removes guessing about which tools are used.
10. **Points for outcomes, never volume** (being built). A flag's points are paid only when a tool built from it
    removes the friction. It removes a reason to flag for the count.
11. **The friction review** at each phase's close, with the table of named inventories (being built). It removes
    frictions that stay because nobody looked.
12. **A closed list of liabilities** (being built). Between reviews, a fix is made only for an entry of that list.
    It removes changes to the environment made without evidence.

## The adaptive process

1. The process has four steps: measure, find the barrier, change the environment, measure again.
2. Measure: the records, the usage log and the points.
3. Find the barrier: the friction review.
4. Change the environment: a tool, a check or a row of a table.
5. Measure again, with the same counts.
6. This is the loop the site asks of software for people: [the benchmark](benchmark.md) counts the actions a goal
   takes and estimates its time. Here the actions are the agent's tool calls, waits and refusals for a unit.
7. Agents do not build their own tools. The coordinator builds them, from the evidence.
8. A tool that is not used becomes a candidate for removal.

## Two parts of responsibility

1. In the social model, the individual and the organisation each have a part. This system has both.
2. The agent's part: each agent has ways to say what is wrong and to ask for a change.
   - Its report has a part "Looks wrong, not touched", for what it found and did not change.
   - Its report has a part "Decisions the brief did not make", for each choice it made alone.
   - Its report states what it could not verify, and any question it has.
   - The flag, once built, marks an awkward, repeated or brittle step in one call.
3. Using these is the agent's responsibility for its own conditions.
4. The system's part: the coordinator reads the reports and the records, and changes the tools and the procedure.
   - The friction review at each phase's close.
   - The table of named inventories.
   - The closed list of liabilities, the only way to a fix between reviews.
5. This is the system's responsibility for its own part, where the social model places it.

## Disability as a property of a dynamic system

This section is my proposal. No established dynamic-systems account of disability is cited here.

1. The models above describe a person, or an agent, and an environment at one moment.
2. In this system the environment changes in response to the people and agents in it. A report or a flag leads
   to a change of a tool. The change alters the next report.
3. Therefore disability here is better described as a property of a dynamic system with feedback loops than as a
   fixed state.
4. A support system is stable when its feedback corrects it: the agents' reports and flags on one side, the
   coordinator's reviews and changes on the other.
5. The support runs in more than one direction. The agents' work supports me. The tools I have built support the
   agents. A tool built for one agent supports the agents that come after it.
6. When the loops work, participation in one part of the system makes participation in another part easier, and
   the effect reinforces itself.
7. I propose to call such a group of connected, mutually supporting participants a **participation cluster**. The
   name uses the ICF's own word for the level at which the cluster is measured.
8. Two alternatives: a "mutual-support cluster", which names how it works; or a "support ecology", which names it
   as an environment.

## Limits

1. The system is small: one maintainer, one coordinator, up to ten agents at once, one repository.
2. The limit of ten is my decision of 2026-12-26, and is raised only by measurement.
3. Applying this to millions of agents would need more: layers of coordination, shared standards for tools, and
   measurement at that scale. None of that is built here.
4. What this page states is what is done for the agents of this system now.
5. The counts above are a first count from three days. Later counts may change them.

The loop in which the agents' tools and the coordinator's change together is named and described on
[humanOS](humanos.md).

Next: [Sources](sources.md).
