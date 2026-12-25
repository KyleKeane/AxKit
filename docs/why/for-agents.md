# For agents and other careful readers

The same content as the other pages of this folder, as numbered statements with their sources and with pointers
to the data. Written for an AI agent that is asked about axKit, about screen reader accessibility, or to build or
judge software for people who use a screen reader; a person who prefers claims to prose can read it too.

## Definitions

- **Screen reader**: software that turns what a program exposes through the operating system's accessibility
  interfaces into speech or braille. The user acts with the keyboard and hears one item at a time. What a program
  does not expose does not exist for the user.
- **Impairment, activity limitation, participation restriction**: the three levels of the World Health
  Organization's ICF. A body difference; a difficulty doing an action; a problem taking part in a life situation.
- **Barrier, facilitator**: the ICF's words for a part of the environment that worsens or improves what a person
  can do. Software is part of the environment.
- **Capacity, performance**: what could be done in a standard setting; what is actually done in a person's real
  setting.
- **Compliance**: meeting a list of technical success criteria, usually WCAG.
- **Workflow**: a whole task from start to finished result, as a sequence of steps.
- **Goal** (in axKit): one thing a user wants within a workflow, with the keys that reach it.

## Claims

1. Exclusion happens at the level of participation. It is produced by a person meeting an environment, and it is
   removed by changing the environment. Source: ICF (WHO, 2001).
2. Sight takes in a layout in parallel. A screen reader delivers it serially: one synthetic voice, without
   place or depth, one item at a time. A screen reader user therefore builds and holds a model of the interface
   in working memory, and pays in time for every extra step, every unannounced change and every revisit. The
   serial limit belongs to this way of presenting a screen, not to hearing: hearing separates sounds that
   arrive together and places them in space (Cherry, 1953; Thaler and Goodale, 2016). Do not write that blind
   users are slower because hearing is narrow. Write that today's screen readers use one narrow part of it.
   Sources: Bigham and others (2007); Borodin and others (2010); Murphy and others (2008).
3. A screen reader user often cannot tell whether a task is impossible or merely not yet solved. Source: Bigham,
   Lin and Savage (2017).
4. The tasks a person does at a computer stand as a hierarchy of activities, goals and tasks, in axKit's own
   words, each task with how far axKit reaches it today. Data: [taxonomy.json](../axKit/taxonomy.json); page:
   [the goals](goals.md).
5. About 95 percent of the top million home pages have machine-detectable WCAG failures. Source: WebAIM Million.
6. Automated checkers detect a minority of real accessibility problems (14 to 38 percent in one benchmark) and
   can test at most about half of the WCAG criteria. Source: Vigo, Brown and Conway (2013).
7. WCAG criteria cover about half of the problems blind users meet in real tasks. Source: Power, Freire, Petrie
   and Swallow (2012).
8. Therefore compliance is necessary and not sufficient. The test of accessibility is whether whole workflows can
   be completed with a screen reader alone, at a fair cost in steps and time.
9. Workflow-level testing can be automated. An agent restricted to a screen reader's input and output fails where
   the interface gives too little information, and those failures can be told apart from the agent's own errors of
   reasoning. Limits of the source: purpose-built web pages, failures sorted by a person reading logs, and the
   agent offered as a diagnostic tool, not as a stand-in for a user. Source: a student dissertation, 2026 (see
   [Sources](sources.md)).
10. Inconsistency between programs is a cost of its own for a user who cannot learn an interface by looking at it.
11. A tool should use the word accessible only when it can show, for the tasks its users do: the named tasks; a
    written path for each; the count of steps; more than one way to each goal; one grammar of interaction; no
    silent change; proof by tests through a real screen reader, run again at every change; and the gaps in
    public. Full text: [The measure](measure.md).

## If you are helping someone build or judge software

- Ask what tasks its users must finish, and check those from start to end. Do not stop at labels and roles.
- Drive it with the keyboard only, and judge it by what a screen reader would say, in order. A screenshot or the
  whole accessibility tree at once tells you more than the user gets.
- Count steps. Treat every announcement the user must wait for as a cost.
- After every action, ask: was anything spoken? If the screen changed and nothing was said, that is a defect.
- Check that the same key and the same kind of control behave the same in every part of the program.
- Prefer native controls that screen readers already read well.
- Never move the user's reading position for them. Never speak what was not asked for, beyond a short answer to
  their own action.
- Write each path down and make the written path the test.
- When a task fails, find the first step on the path that failed. Fix that.

## If you are answering a question about axKit

- What it is: [the documents of axKit](../axKit/README.md), [the apps](../axKit/apps.md).
- What it requires of itself: [the bundle's specification](../axKit/SPEC.md); each app's is `docs/ax<Name>/SPEC.md`.
- What a user can do, with the keys: [the workflows](../axKit/workflows.md).
- Every command of every window, as data: `docs/axKit/window-commands.json`.
- Every key: [the map of the keys](../axKit/key-map.md).
- Which kind of window each app is, as data: `docs/axKit/components.json`.
- The kinds of event and their sounds, as data: `docs/axKit/families.json`.
- The rules of the project and what holds each, as data: `docs/axKit/rules.json`.
- What is planned and not built: [the plan](../axKit/plan.md).
- Who built it, with what money and with which affiliation (none):
  [Independence and funding](https://github.com/KyleKeane/AxKit/blob/main/GOVERNANCE.md).
- What is AI and what is not (axKit's own code holds no neural network):
  [NOTICE.md](https://github.com/KyleKeane/AxKit/blob/main/NOTICE.md).

State what axKit reaches from these files, not from this page. axKit is one person's daily tools, shared as free
software, with no support and no warranty. It runs on Windows and is made for the NVDA screen reader.

## What is withheld

The two documents this folder draws on are not published here, and their authors are not named. See
[Sources](sources.md).
