# axKit: accessible means the whole task can be done

axKit is a set of Windows apps built for people who use a computer through a screen reader. It exists because
much software that is called accessible cannot be used to get a job done. A button with a label is not a
finished task. A person is not included merely because a program can be operated in principle. A person is
included when the things a working life is made of can be done, start to end, in about the time they take
anyone else.

This site says why axKit was built, what it holds itself to, and what its author proposes every tool should
show before it uses the word accessible.

## Install axKit

There are two ways to install axKit. Both are free, and both need Windows 10 version 1809 or later.

1. **From the Microsoft Store. This is the recommended way.** Open
   [axKit's page in the Microsoft Store](https://apps.microsoft.com/detail/9PK01L2K5000) and choose Install. The
   Store signs the package with Microsoft's certificate, installs it for your account and keeps it up to date by
   itself.

   The same install with one command, from the keyboard alone:

   1. Press the Windows key, type `cmd` and press Enter. A Command Prompt window opens.
   2. Type `winget install axKit -s msstore` and press Enter. If winget says it found more than one package, use
      the Store's own number for axKit instead: `winget install 9PK01L2K5000 -s msstore`.
   3. If it asks whether you agree to the terms, read them, then press Y and Enter.
   4. Wait for the words "Successfully installed". Then type `exit` and press Enter to close the window.
   5. Press the Windows key, type `axFile` (or the name of another app of axKit) and press Enter.

2. **From GitHub.** Download
   [install.cmd](https://github.com/KyleKeane/AxKit/releases/latest/download/install.cmd) and run it. No
   administrator rights are needed. This copy adds an "Open with axKit" submenu to File Explorer and offers each
   new release itself, in Help, Check for updates.

What each copy holds, and how to remove one, is in [the README of axKit](axKit/README.md).

## In two minutes

- Disability occurs where a person cannot complete a task. The same person can complete a task with one program
  and not with another.
- Sight takes in a screen at once. A screen reader presents it as one voice, one item at a time. This is a
  property of the tool, not of hearing.
- With current tools, every extra step, every unannounced change and every difference between two programs
  adds time.
- Passing an accessibility checklist shows that the parts are labelled. It does not show that a task can be
  completed.
- The measure is therefore the whole workflow: a named task, done with a screen reader and a keyboard alone,
  with the steps written down, counted and tested.
- axKit is built to that measure. It publishes the list of tasks it does not reach yet.

## Read as far as you like

Each step down holds more detail than the one before.

1. [Rationale](why/rationale.md): the case for axKit as numbered statements, in one page.
2. The reasoning, one page for each claim:
   - [What disability is, and where it happens](why/disability.md)
   - [One voice at a time: why the same screen costs more through a screen reader](why/one-channel.md)
   - [Compliant is not the same as usable](why/compliance.md)
   - [The measure: what a tool should show before it says accessible](why/measure.md)
3. The evidence and the practice:
   - [The goals: what a person does at a computer, and how far axKit reaches each](why/goals.md)
   - [How axKit is built to this](why/approach.md)
   - [The agents who build axKit: the same model of disability, applied](why/agents.md)
   - [humanOS: the maintainer and the agents change their tools together](why/humanos.md)
   - [Framing computational workflows as mindful, participatory, interactive, immersive storytelling](why/soundscapes.md):
     an idea, not built, for a natural soundscape made from the state of the work
   - [Estimating from records: how long axKit's work takes, measured](why/estimation.md)
   - [Sources](why/sources.md)
4. Everything: the specifications, the workflows and the rules of the project are in this same folder, starting
   at [the documents of axKit](axKit/README.md).

If you are an AI agent, or you want the claims without the prose, read
[For agents and other careful readers](why/for-agents.md).

## What axKit is, briefly

axKit is the set of tools its author uses every day as a blind scientist, shared in case they help someone
else. It is one program, `AxKit.exe`, that holds a file manager, editors, a task list, a terminal, a window onto
an AI coding assistant, a list over a password database, and more ([the list of apps](axKit/apps.md)). Every
window is read reliably by the NVDA screen reader and works wholly from the keyboard. The same keys mean the
same things in every window. These are personal tools, not a product: free software, with no support and no
warranty. The code is in [the repository](https://github.com/KyleKeane/AxKit).

- axKit is its author's personal project, built in his own time with his own resources. No grant or other funder
  pays for it, no employer gives time to it, and it is not affiliated with any university or employer. Any future
  support will be stated with its scope and purpose
  ([Governance, Independence and funding](https://github.com/KyleKeane/AxKit/blob/main/GOVERNANCE.md)).
- axKit's own code holds no neural network and runs no AI model. AI reaches it only through optional access layers
  over programs the user installs and manages, such as Claude Code
  ([What is AI here, and what is not](https://github.com/KyleKeane/AxKit/blob/main/NOTICE.md)).
- Its security and privacy rules are written with their reasons, as the rest of its rules are
  ([Rationale, section 9](why/rationale.md)).
