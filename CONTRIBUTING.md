# Contributing to axKit

axKit is built for people who use a screen reader, and every change is judged by how it sounds under NVDA. These are the rules the repository already follows; `CLAUDE.md` has them in full, with the reasons.

## Before you change anything

- Read the app's specification, `docs/<app>/SPEC.md`, and the bundle's, `docs/axKit/SPEC.md`. They are the source of truth: a change of behaviour changes the specification in the same commit.
- Set the tools up as `docs/axKit/development-environment.md` says: the .NET SDK, Git, the GitHub CLI, NVDA with the `axkitCapture` add-on, and what each is for here.
- The repository takes no outside contributions: pull requests can be opened by collaborators only, and issues are off. An idea or a bug is reported with F4 in any axKit window (`docs/axKit/reports.md`). What follows is how the maintainer's own changes are made.

## How a change is made

- **One app, one set of folders.** An app never references another app; shared code lives in `AxKit.Core` and `AxKit.Forms` and moves there on its second use (`LayoutTests` checks the references).
- **Plain code.** .NET 10 and WinForms, no NuGet packages in the apps (`StackTests` checks the project files), no dependency injection, no interfaces with one implementation. A smaller model, or a new contributor, should be able to change one app with only that app's folders in view.
- **Accessibility first** (AX-7): every control has an accessible name, everything works without a mouse, the caret moves only on the user's own command, and the result of a command is one announcement. Questions and errors are notices inside the window, never a second window (`SecondWindowTests`).
- **Keys** live in one table per window, or in `BundleKeys` when they mean the same everywhere; a test fails on a collision; every F1 text lists every key of its window, made from the window's commands (AX-7.2a), and a key name typed by hand in the code is held by `HandKeyTests`.
- **No personal data and no secrets**: no e-mail address, no path with an account name in it, no token and no private key, anywhere in the repository (`PrivacyTests`).
- **Scripts** are ASCII, name no local variable like one of their parameters, and sort a page with `Sort-Ordinal` (`tools/ordinal.ps1`), never `Sort-Object` (`tools/script-lint.ps1`, one of the quick checks, says why).

## Before you open a pull request

1. `.\test.ps1 <App>` for each app you changed (`.\test.ps1` alone after a change to shared code: every test project, in Release, without the slow set), and `tools\pages.ps1 -Check`, the quick checks (the generated pages, the menu paths the documents name, the scripts). The Build workflow is the full run: it runs the quick checks, builds and tests the whole solution, the slow set, the program and the tools among it, and builds the Store package as well.
2. The steps of `docs/<app>/nvda-test-plan.md` that the change touches, with NVDA running, on the files `.\manual_tests\prepare.ps1` makes. Write the pass into `docs/axKit/nvda-test-record.md`, or list the steps in the pull request as not yet run.
3. A bullet in `CHANGELOG.md` under `## Unreleased`, starting with its app or apps, `- axFile: `, `- axDown, axJSON: `, `- axKit: ` for the bundle, or with `- For developers: ` (`ChangelogTests` holds every bullet to the form the release reads).
4. The F1 text (`HelpText`), the user guide and the test plan saying the same as the specification.

Small commits with imperative subject lines; `main` is released only from a build that passed, and larger work runs on a branch until its checks pass. When each test, check and pass runs is one file, `docs/axKit/process.json` (`tools\process.ps1` prints it).

## Licence of contributions, review and conduct

- **The contributor licence.** By opening a pull request, or sending a change any other way, you agree to these terms
  for that contribution:
  1. You license it under the project's licence, the GNU Affero General Public License version 3 only (`LICENSE`),
     with the additional terms in `NOTICE.md`.
  2. You also grant Dr. Kyle Keane, the copyright holder, and anyone he passes the project on to, a perpetual,
     worldwide, non-exclusive, no-charge, royalty-free, irrevocable licence to use, copy, modify, publish, distribute,
     sublicense and relicense the contribution, under these or any other terms, including in a product or service
     offered for a fee. You keep your copyright.
  3. You have the right to give it: it is your own work, or work under a licence compatible with the AGPL that is
     named in the pull request and added to `THIRD-PARTY-NOTICES.md`; your employer, if it could claim the work, has
     agreed.
  4. You give it "as is", without warranty or support.
  These terms let the project be offered later in other forms, such as a service, without asking every contributor
  again. A pull request whose author does not agree is not merged.
- **A contribution is a person's own.** It is taken from its contributor as an individual. It makes no employer or
  university a party to axKit, the contributor's or the maintainer's, and brings no funding or sponsorship with it;
  item 3 asks only that an employer who could claim the work has agreed to its being given. Who stands behind axKit:
  `GOVERNANCE.md`, Independence and funding.
- No third-party package, no binary and no code whose licence is not open source enters the repository.
- Every change from someone other than the maintainer is reviewed before it is merged; the roles are in
  `GOVERNANCE.md`.
- A change that makes axKit contact anything new over the network, or start a program it did not start before,
  updates `PRIVACY.md` in the same pull request, gives the line that makes the call its `Outside call, <kind>, <what is
  reached>:` comment, and runs `tools/outside-calls.ps1` so that `docs/axKit/outside-calls.md` lists it (bundle SPEC
  B-17); the build fails otherwise.
- Everyone here follows `CODE_OF_CONDUCT.md`.

## Releases

Releases are made by the maintainer with `release.ps1` (README, Release). The version is one number for the whole bundle.

The practices that keep the repository stable over the years, and the yearly check, are `docs/axKit/longevity.md`.
