# axKit in the Microsoft Store: MSIX, the Store and winget

How axKit ships through the Microsoft Store and winget, and what the Store's copy does differently; the rules are
`SPEC.md` AX-13, and the Store account's runbook is `store-setup.md`. Built: the MSIX package (`publish.ps1 -Msix`,
section 3), the listing (`store-listing.md`), and the Store's copy, which Microsoft signs, installs and updates. Every
release's package is uploaded in Partner Center's website by the assistant through `tools/EdgeDrive`, after the
maintainer's sign-in and his go (`store-setup.md` sections 5 and 6). Section 4 lists the maintainer's decisions; section 7 what was measured and what is still open.

Withdrawn: the command-line route (the tenant, the Microsoft Entra application, the Store Developer CLI, the
submission API; section 2). The account is an Individual account, to which Partner Center opens none of it, and the
maintainer gave the route up (the maintainer's decision, 2026-11-13); the repository holds nothing of it.

## 1. Why, in one paragraph

axKit's GitHub release is a zip with `install.ps1` and an updater of its own (AX-2, AX-3). Windows 11's Smart App
Control blocks a program file that carries no Authenticode signature, so every update is a risk on such a computer.
Azure Artifact Signing is retired (4.4). The Microsoft Store removes the problem at the root: the Store re-signs every
package with Microsoft's own certificate after certification, so a Store copy of axKit passes Smart App Control with no certificate of ours; the Store installs,
updates and uninstalls it; and Windows Package Manager's `msstore` source makes `winget install` the command-line
path, with no manifest of ours to keep. The price: axKit ships as an MSIX package, which changes how it is installed
and what it may write where (section 3), and the first publication goes through Partner Center's website by hand
(section 2).

## 2. What runs from the command line and what does not

Withdrawn: the command-line side. It is closed to the account (`store-setup.md` section 2), and every submission goes
through the website (section 5 there).

Partner Center's programmatic side, the Microsoft Store submission API and the Microsoft Store Developer CLI
(`msstore`) built on it, authenticates only as a Microsoft Entra application: a tenant ID, a client ID and a key, with
the application given the Manager role in Partner Center. Neither accepts a personal Microsoft account's sign-in; the
CLI's documentation says so in as many words ("don't use your MSA"). The account axKit publishes from is a personal
Microsoft account, so it is the sign-in for Partner Center's website and nothing else: it never goes into a file, a
script or a session.

By hand, in Partner Center's website, signed in with that account:

- The product name is reserved under Apps and games, New product, MSIX or PWA app, name axKit (the CLI cannot create
  an app), and the package identity is read from the product's Product management, Product identity (View app identity
  details): Package/Identity/Name, Package/Identity/Publisher and PublisherDisplayName. These are not secrets; they
  go into the manifest, letter for letter (the Store compares them case-sensitively). The values are 3.0's.
- The first publication must go through Partner Center (the CLI's documentation says so), with the age ratings
  questionnaire answered; the uploads, the questionnaire and the Submit button are clicks in the browser, and every
  later submission goes the same way: the assistant uploads a release's package through `tools/EdgeDrive`, after the
  maintainer's sign-in and his go.

No tenant, Entra application, key or ID of Partner Center exists for axKit, and none is in a secret of the
repository.

## 3. The shape of the Store build

### 3.0 The product's identity

Package/Identity/Name `axKit.axKit`; Package/Identity/Publisher `CN=F1B55F68-5EAE-4338-B94B-73044EAE40DA`;
Package/Properties/PublisherDisplayName `axKit` (the account's public publisher name, so the Store shows axKit as the
publisher, not a person); Store ID `9PK01L2K5000`. Hence the Store page `ms-windows-store://pdp/?productid=9PK01L2K5000`,
the web page https://apps.microsoft.com/detail/9PK01L2K5000 and the install line `winget install 9PK01L2K5000 -s msstore`.
None of these is a secret; they are in the package, where everyone reads them.

### 3.1 One package

`publish\AxKit-<version>.msix`, x64, made by `publish.ps1 -Msix` from a folder publish into `publish\msix\package`
(every file of the self-contained app as a file; the package is the single file) by `makeappx pack /h SHA256` from
the Windows SDK, which the GitHub runners have (this computer uses the tools `tools/get-sdk-tools.ps1` fetches into
`tools\sdk`). Identity Name and
Publisher come from Partner Center; the version is `<Version>` of `AxKit.csproj` with `.0` appended, since the Store
reserves the fourth part and requires 0; PublisherDisplayName as Partner Center shows it. `TargetDeviceFamily
Windows.Desktop`, minimum `10.0.19041.0` (Windows 10 version 2004, May 2020: the `uap10` manifest namespace the
per-app parameters need; the unpackaged build keeps 1809, SPEC 5.4). Capabilities: `runFullTrust` alone, the one every
packaged desktop app declares. The package is uploaded unsigned; the Store signs it after certification. The manifest,
`AppxManifest.xml`, is written at each build by `tools/make-manifest.ps1` from `apps.json`, the list of apps
`publish.ps1` writes next to the exe for `install.ps1`, so the apps are declared in one place (B-10); no manifest is
kept in the repository. Beside `AxKit.exe` the package carries the licence and the notices, as the zip and the
installed folder do: `LICENSE`, `NOTICE.md`, `PRIVACY.md` and `THIRD-PARTY-NOTICES.md`, copied into the package
folder before makeappx packs it from the one list both kinds of `publish.ps1` copy (`$notices`, SPEC AX-2.1;
`InstallScriptTests` holds the zip, the installation and the package to it). A local test registers the folder as the package with Developer Mode on
(`Add-AppxPackage -Register publish\msix\package\AppxManifest.xml`; `Remove-AppxPackage` removes it, with no Start entry and no alias left, measured 2026-11-08).

### 3.2 Eight entries (the Store's limit, found 2026-11-09)

The Store's package validation allows at most eight entries per package, and a hidden entry
(`AppListEntry="none"`) is a "headless app" that needs a waiver; it refused a package that gave every app its own
`<Application>` and three hidden ones. So the package has eight entries, the apps marked `StoreEntry` in
`Dispatch.Apps` (axChatCloud, axDown, axFile, axTerminal, axList, axOpen, axClipboard, axHelp; axHelp's
place is the user's choice of 2026-11-11, AX-13.2), each running `AxKit.exe`, named as the Start menu entries
(AX-2.2),
with its own icon as PNG assets (44 and 150, and the 50 by 50 store logo) made by `tools/make-icon.ps1`. The axChatCloud
entry is first, with the id `AxKit` and no parameters: it starts axChatCloud as a bare `AxKit.exe` does, and it carries
every app's console command and the file types of the apps without an entry; the other seven carry their verb as
parameters. (Decided on the night of 2026-12-25 and not built: from phase 3's layer c the first entry, with no
parameters, opens the main app, axHome, as a bare `AxKit.exe` will, and axChatCloud's entry carries its verb as
parameters like the others; SPEC B-8.) The apps without an entry (SPEC AX-13.2 names them) are reached by their command, by a file of their kind,
by the axKit menu's Apps and Access layers and from axFile. SPEC AX-13.2 has the whole (`DispatchTests` keeps the
eight; `InstallScriptTests` runs `tools/make-manifest.ps1`).

### 3.3 Extensions

- File types, per app, as `install.ps1` registers them (axDown `.md`, `.markdown`, `.txt`; axJSON `.json`;
  axMedia the sound and video types; axPass `.kdbx`; from `apps.json`), so that Windows' Open with lists the app on
  them. A package declares a file type once (makeappx refuses a second, found 2026-11-08), so a type belongs to the
  first app of the list that has it, and axRead, whose Open with says every file, declares none: Windows has no
  package form of "every file", and the files part of File Explorer's Open with axKit submenu (AX-2.3, which showed
  axDown and axRead on any file) has none either. axRead is reached from axFile (Shift+Enter), from a window's
  Show in submenu and from a shell (`axread <file>`).
- Folders: the submenu on a folder and a folder's background has no plain manifest equivalent. A packaged app's
  entries there (`desktop4:FileExplorerContextMenus`) need a COM server, an `IExplorerCommand` DLL, which is not
  built (section 8). In the Store build a folder is opened from axFile, from axOpen's search, or from a
  shell with `axkit chatcloud <folder>`.
- The console commands as app execution aliases on PATH, in place of the `.cmd` shims in `%USERPROFILE%\.local\bin`
  (AX-2.4): `axKit.exe` and one per app (`axDown.exe`), all on the first entry, since Windows gives the started
  process the command's own path as the first word of its command line (measured 2026-11-09:
  `"…\WindowsApps\axDown.exe"`), which `Dispatch.VerbOfProgramName` reads the app off; measured on 2026-11-08,
  `axDown.exe <file>` opens the file in axDown and `axKit.exe read <file>` in axRead.
- Startup tasks (`windows.startupTask`) for the apps with `AtSignIn` and an entry (axOpen, axClipboard, axHelp), in place
  of the Run key values `SignInStart` writes: a packaged process's writes under HKCU go to a private hive, so a Run
  value written from inside the package would never run. Windows lists the tasks under Settings, Apps, Startup, where
  the user turns them on and off; the Store build's own Start with Windows item opens that page
  (`ms-settings:startupapps`) and says so (`HotkeyForm.StartWithWindowsItem`). The Store allows no hidden entry, so
  each task sits on its app's own entry with `<verb> --hidden` as the task's own parameters (`uap10:Parameters` on the
  extension, which makeappx's schema accepts); whether Windows passes them at sign-in is the Store copy's pass
  (section 7). SPEC AX-13.4 to AX-13.4c say how the background apps start right after the install and after an update:
  after an update, the first app opened starts each whose task Windows holds as on, read from the state Windows keeps
  for the task under the package's family name in the user's registry (AX-13.4c, `StartupTaskState`), the task's id
  being the app's project name as the manifest gives it.

What the start at sign-in needs in release 6, from SPEC AX-13.4 to 13.4c (each a fact of today's Store copy):

- Windows runs a package's startup tasks at a sign-in, and only after an app of the package was started once. So the
  first start of any app of the Store's copy starts the background process itself, hidden, once an install. A marker file
  in the package's private folder says it was done and goes with an uninstall.
- After that first start Windows' Startup apps page alone decides: what the user turned off there axKit never starts. None
  of it happens in a test run.
- What runs in the background without an entry of the package has no startup task and no line on Windows' page. axKit
  starts it itself, hidden, at the first start after the install, at the first start after an update (the marker holds the
  version it was written for) and whenever a startup task starts its app hidden. Its own setting then turns it off.
- The Store ends the package's processes to update it, and startup tasks run only at a sign-in. The background process
  therefore registers with Windows to be started again after an update alone (`RegisterApplicationRestart`, with the
  hidden start; not after a crash, a hang or a restart), in the Store's copy only and never in a test run. Windows starts
  again only what was running, and only a process that had registered before the update. So the first app opened after an
  update, told by the marker's version, also starts it, hidden, where Windows holds its startup task as on.
- Each road that brings it back after an update writes one line in the log, and a road not taken says why. None of these
  lines names a path.

### 3.4 Virtualization, accepted

A packaged desktop app's new files and folders under AppData Local and Roaming are redirected to a private folder of
the package; its writes under HKCU are copied to a private hive; its package folder is read-only. Hence:

- axKit's own files (`AxKit.Core/AppPaths`: settings, logs, reports, the MCP key and audit) land in the private
  folder, which Windows removes with the package (policy 10.2.7, clean uninstall); what the user made, in
  `Documents\axKit` (SPEC AX-5.11), is never redirected and stays. The zip's uninstall keeps both AppData folders
  unless its own switch asks (`install.cmd -Uninstall -RemoveSettings`, SPEC AX-2.1a); the Store's copy has no such
  switch, since Windows' uninstall already removes what the package made. Files that already exist under
  `%APPDATA%\AxKit` from an unpackaged install stay readable and modifiable from the package; new files are private.
  A development copy and the Store copy on one computer therefore share what existed before the Store copy's first
  start and diverge in new files. Acceptable; written into AX-5.
- The capability that turns virtualization off, `unvirtualizedResources`, is restricted and, in Microsoft's words,
  designed for certain desktop PC games published by Microsoft and its partners. axKit does not use it.
- The programs axKit starts behave as they do outside axKit, without any code for it. Measured on 2026-11-08 with a
  probe that Windows started as an entry of the package (section 7): a child it created by `CreateProcess`, by .NET's
  `Process.Start` and through the shell each ran with no package identity, and their writes under `%LOCALAPPDATA%`
  and `%APPDATA%` landed in the user's folders, not in the package's. That is Windows' default for the children of a
  packaged desktop app (the `PROC_THREAD_ATTRIBUTE_DESKTOP_APP_POLICY` attribute exists to change it, and is not
  needed). So the shells of axTerminal, Claude Code in axChatCloud, git, KeePassXC's tool, winget and the installers, the
  programs the user starts from axOpen and axFile, and the browser all keep their own files where they always were.
  A child that runs a program file of the package keeps the identity (measured the same way), which is what New
  window and the window start of axKit Tools rely on.
- A file the package writes for a program outside it to read goes where both see the same folder. Measured with a
  windowless probe started as an entry of a loosely registered scratch package, by its console command: of the files
  it wrote, a child outside the package saw none in a new folder under `%APPDATA%` or `%LOCALAPPDATA%` (they were in
  the package's `LocalCache`), and saw every one in a folder of `%LOCALAPPDATA%` that existed before, in the temporary
  folder (`%TEMP%`, a new folder or a file directly in it) and in Documents. A process the outside child started by the
  package's console command ran with the package's identity, had the environment the child gave it, and connected to a
  named pipe the probe served. So the files Claude Code reads at its start (that of axKit Tools, AI help's settings)
  are written in `AxKit` in the temporary folder in every copy (`AppPaths.ClaudeCodeFilesFolder`), and they name the
  console command; a window script of axChatCloud over the stream, run against the registered package by its console
  command, asked and answered a tool call through the relay of that time (retired on 2026-12-16: the questions now
  come on Claude Code's stream itself, which needs no file) and listed its window through the server of axKit Tools
  (docs/axChatCloud/stream-mode.md SM-9.6).
- `Environment.ProcessPath` lies under `C:\Program Files\WindowsApps\<package>\` and changes with every update, so
  whatever records the exe's path for later use records the alias `%LOCALAPPDATA%\Microsoft\WindowsApps\axKit.exe`
  in the Store build (`PackageIdentity.ProgramPath`): the MCP command line written into Claude Code's settings
  (`AxKitToolsSetup.cs`). `SignInStart` writes nothing in that copy (3.3).

### 3.5 What the Store build turns off

A process with package identity (`PackageIdentity.IsPackaged`: `GetCurrentPackageFullName` succeeds; one P/Invoke,
listed in SPEC 5.4) makes no update check at start, has no Check for updates at start setting, downloads nothing and
never offers Update to. Check for updates (Help menu) still asks GitHub for the latest release (the same one request as the GitHub copy's,
a GET to api.github.com's releases/latest of this repository, `UpdateCheck.FetchLatestAsync`), so that the notice
says where this copy stands; the notice says that the Microsoft Store installs updates by itself and offers to open
axKit's Store page (`ms-windows-store://pdp/?productid=<Store ID>`: a program start, with its Outside call comment
and a row in `tools/outside-calls.ps1`, B-17) and, when GitHub has a release, the release page
(`UpdateFlow.ShowStoreUpdateNotice`, AX-13.3); when GitHub cannot be reached, the notice offers the releases page
alone. The installer, the Run key, the File
Explorer registry keys, the shims and the Settings, Apps entry are not written: the package provides all of them. The
release key's check of the zip is not needed. Everything else is the same code at the same version; About names the
Store as where this copy came from.

### 3.6 The listing

Name axKit; category Developer tools; price Free; every market; visibility "Make this product available and
discoverable in the Microsoft Store", which the winget path needs. The description begins with the dependencies
(policy 10.2.4: a dependency on software that is not integrated is disclosed at the beginning of the description;
10.2.3 forbids offering to install software that does not enhance the product, and Claude Code, KeePassXC, PowerShell 7 and
Git for Git Bash are what axChatCloud, axPass and axTerminal exist for, each offered from its maker only when it is
missing, AX-2.9), then `README.md`'s first paragraph, then one line per app under features, then a sentence that
axChatCloud shows the output of Claude Code, a live generative AI (policy 11.16 asks for the disclosure in the listing, a
note in the submission and a means to report content: the F4 report, AX-12). Privacy policy: `PRIVACY.md` on GitHub,
required for every desktop app (10.5.1). Website www.kylekeane.com; support contact the reports repository's issues
page. Screenshots: PNG, 1366 by 768 or larger, up to ten: six windows, eight with `-WithAccessLayers`, made by
`tools/store-screenshots.ps1` (phase 5), captions under 200 characters. Store logo 300 by 300 (one page calls it
mandatory, another strongly recommended: provided). Age ratings: the IARC questionnaire answered truthfully; axTerminal
and axChatCloud reach the internet without a filter, so a rating above 3+ is likely and does not matter for a developer
tool. Additional licence terms: AGPL-3.0-only with its link. The texts live in `docs/axKit/store-listing.md`, the
source of truth the listing is pasted from.

### 3.7 winget

The listing is live: `winget search axKit -s msstore` shows the Store ID and `winget install 9PK01L2K5000 -s
msstore` installs; the exact line is in `README.md`, and the Store page's link in the update notice of the Store's
copy (3.5). Microsoft's pages do not state the conditions under which a Store app appears in the `msstore` source;
the catalogue as read on 2026-11-08 suggests free, publicly listed apps;
`winget show --id 9PK01L2K5000 -s msstore` found the listing by 2026-11-10. Later: a manifest in the
community repository `winget-pkgs` (`KyleKeane.axKit`), a second path for computers where the Store source is
disabled (section 8).

### 3.8 The GitHub path

GitHub releases stay: the tag, the notes, the source, and the zip with `install.ps1` as the developer's and the
Store-less computer's path, with its updater (AX-3). The Store copy is the one offered to users: `README.md`
leads with winget and the Store. The code signing of the exe: decision 4.4.

## 4. Decisions for the maintainer

The maintainer asked for the simplest way and took the recommended option of every one (the maintainer's decision,
2026-11-08); 4.4 is his later decision.

- 4.1 One path for users. The Store (and winget) is the install path `README.md` offers; the zip stays as the
  developer's and the fallback path. Taken.
- 4.2 Virtualization accepted; the children run outside the package by Windows' default, measured (3.4), so neither
  the breakaway attribute nor `unvirtualizedResources` is needed. Settled by measurement.
- 4.3 The folder context menu is absent from the Store build (3.3). Taken; the COM server is section 8.
- 4.4 Azure Artifact Signing retired on 2026-11-09, before the first Store release was checked, on the user's
  decision ("we will use the Windows Store for signing"): the Store's signature is the one, and the zip's `AxKit.exe`
  stays unsigned, as it always was, its notes pointing here. Settled; nothing of the signing set-up remains on Azure.
- 4.5 Start at sign-in in the Store build is Windows' own Startup page (3.3), built as `HotkeyForm.StartWithWindowsItem`.
  Taken.
- 4.6 A release's package is uploaded in Partner Center by the assistant through `tools/EdgeDrive`, after the maintainer's sign-in and his go (phases 6 and 7; `store-setup.md` sections 3, 5 and 6). Taken.
- 4.7 The publisher display name is public on the listing; the account's is axKit (3.0), settled.

## 5. The steps, in order

Phases 1 to 4 are done: the name and identity (3.0), the specification (SPEC AX-13 and its cross-references), the
packaging (`publish.ps1 -Msix`, `tools/make-manifest.ps1`, `tools/make-icon.ps1 -Png`; `build.yml` builds the package
on every push and `release.yml` attaches it to the draft release) and the code (`PackageIdentity`, `StoreListing`,
`Dispatch.WithApplicationVerb`, the Store copy's Check for updates, About and Start with Windows). What stays to do is
phase 6's step 3 and phase 8.

### Phase 5: Listing materials

`docs/axKit/store-listing.md` holds every text of 3.6; the logo is `publish\msix\StoreLogo-300.png`, and the
screenshots go into `publish\store\` (ignored by git except the page), taken by `tools/store-screenshots.ps1` while
the maintainer is away from the keyboard (the windows open in front and take the focus). The files they show are in a
demo folder under the Public profile, never under the maintainer's own, so that no screenshot shows his folder path;
axTerminal's comes with `-WithAccessLayers` once he has connected it on this computer, and axChatCloud's
by hand, since it would start a Claude Code session on his account.

### Phase 6: The first submission

1. A submission holds the release's package from GitHub, the texts of `store-listing.md`, the six screenshots with
   captions and the 300 pixel logo, the properties and declarations (3.6; the `runFullTrust` reason on the Submission
   options page, the live generative AI in the notes for certification) and the age ratings (3+) (`store-setup.md`
   sections 3 and 8). The maintainer signs in and gives his go; the assistant uploads the package and does the rest
   through `tools/EdgeDrive` (store-setup.md section 6), since the account has no API route (section 2 there).
2. Certification usually takes hours, up to three business days (the overview page says so); a rejection comes with
   the policy number, I fix the text or the package and the resubmission goes the same way. The listing is live:
   `winget show --id 9PK01L2K5000 -s msstore` finds it.
3. Owed: on this computer, `winget install 9PK01L2K5000 -s msstore` next to the development copy; the NVDA pass of
   every app's plan on the Store copy, plus the Store items (Start menu entries, Windows search, the alias, the
   startup tasks after a sign-in, the file verbs, Check for updates, where the settings landed), recorded in
   `docs/axKit/nvda-test-record.md`.

### Phase 7: The release process

`release.yml` builds the package beside the zip and attaches it to the draft; `release.ps1` publishes; the
release's attested `AxKit-<version>.msix`, never a rebuild, is then uploaded in Partner Center's website as a new
submission, by the assistant through `tools/EdgeDrive` and `tools/store-submit.ps1`, after the maintainer's
sign-in and his go (`store-setup.md` sections 5 and 6).
`docs/axKit/store-setup.md` records the account and the runbook as `reports-setup.md` does for the reports.

No workflow and no script of the repository submits through the submission API (the maintainer's decision,
2026-11-13), since Partner Center offers an Individual account neither the tenant nor the application
(`store-setup.md` section 2).

### Phase 8: Later

arm64 in a bundle with x64; the community winget manifest; the folder context menu's COM server; retiring
`install.ps1` once the Store path has carried a few releases.

## 6. Risks and what is done about them

- Certification rejects on a policy: the usual ones are the privacy policy, the dependency sentence, the AI
  disclosure and the restricted capability note, all covered in 3.6; each resubmission costs days, so a submission
  is checked against the policy list before it goes.
- A manifest feature does not do what the package assumes (the parameters, the startup task's arguments, the alias):
  section 7 says what was measured in the loose package and what is still the Store copy's pass.
- A child program misbehaves inside the package: the children run outside it by Windows' default (3.4, measured);
  the last resort is the restricted capability of 4.2.
- Two copies on the development computer: a development axMedia and a Store axMedia both answer an `AppMessage`
  hand-over. Acceptable on that computer only; the plans test one copy at a time.
- The Store copy needs Windows 10 version 2004; the zip keeps 1809. Stated in the listing and in SPEC 5.4.

## 7. To verify (the documentation does not say)

What was measured, in the loose package registered with Developer Mode on (2026-11-08) and in the first submission
(2026-11-09):

- makeappx's schema accepts `uap10:Parameters` on an Application element, and a file type is declared once per
  package (3.3).
- An entry starts its app from the package (measured on one); the aliases `axKit.exe`, `axDown.exe` and the rest are on the PATH
  under `%LOCALAPPDATA%\Microsoft\WindowsApps`; `axDown.exe <file>` opened the file in axDown and
  `axKit.exe read <file>` in axRead.
- Every declared file type carries the package's progid under its Open with list (`.md`, `.txt`, `.markdown` axDown's,
  `.json` axJSON's, `.mp3` axMedia's, `.kdbx` axPass's).
- A process placed inside the package from outside (`Invoke-CommandInDesktopPackage`) is virtualized, which is not
  how the apps run; the apps themselves wrote their logs into the user's existing `%LOCALAPPDATA%\AxKit\logs` files
  in place, as 3.4 expects of existing files.
- A small windowless program, `BreakawayProbe`, started as Windows starts an entry (`shell:AppsFolder`), ran with the
  package's identity and received the entry's `uap10:Parameters` as its command line; the children it created by
  `CreateProcess`, by `Process.Start` and through the shell each had no package identity (`GetPackageFullName`
  empty) and wrote their marker files into the user's AppData folders; a child that ran a program file of the
  package kept the identity. So no breakaway code is needed (3.4).
- `GetCurrentPackageFullName` returns the package full name in the package and error 15700 unpackaged. Package
  detection and the entry's id give the right app in every start, whether Windows passes the entry's parameters or
  not; the two cannot be told apart from outside and need not be (`Dispatch.WithApplicationVerb`).
- The Store's package validation allows eight entries per package and no hidden one (3.2).
- Windows gives a process started through a console command the command's own path as its command line's first
  word, which .NET's `GetCommandLineArgs` hides, so `PackageIdentity.CommandLineProgram` reads `GetCommandLineW`
  (measured: without it a bare `axCalc.exe` opened axChatCloud).
- A Start menu entry starts its app in Windows' System32 folder, so axChatCloud never takes Windows' own folders
  for a project (FR-8.1).
- The App Certification Kit is not run: the Store's own validation is the check that counts, and it runs on every
  submission.
- The Submission options page asks for the reason behind `runFullTrust` in a box of its own (Restricted
  capabilities, 500 characters) and stays Incomplete without it (2026-11-08), so the sentence is in
  `store-listing.md`; and Edge treats every page as hidden while the computer's session is locked, which makes the
  website's uploads, deletes and saves land minutes late and several at once unless Edge is started with occlusion
  tracking and background throttling off (the switches in store-setup.md section 6).

Still open, the Store copy's pass (phase 6, step 3):

- Whether Windows lists the startup tasks (declared `Enabled="true"`) under Settings, Apps, Startup and runs them,
  with their parameters (`<verb> --hidden`), at sign-in once the app has run.
- File type verbs with `%1` appear in the classic menu (Shift+F10, Show more options) and in Windows 11's menu.
- Settings across the development copy and the Store copy behave as 3.4 says.

## 8. Not built

The folder context menu's COM server (`desktop4:FileExplorerContextMenus` with an `IExplorerCommand` server, in C#
through NativeAOT or in C++, either a new kind of project), arm64, the community winget manifest, a Store copy with
`unvirtualizedResources`, and any paid listing.

## 9. Sources, read 2026-11-08

- Microsoft Store Developer CLI: https://learn.microsoft.com/windows/apps/publish/msstore-dev-cli/overview and
  https://learn.microsoft.com/windows/apps/publish/msstore-dev-cli/commands
- The submission API: https://learn.microsoft.com/windows/uwp/monetize/create-and-manage-submissions-using-windows-store-services
- Tenants and applications in Partner Center:
  https://learn.microsoft.com/windows/apps/publish/partner-center/associate-existing-azure-ad-tenant-with-partner-center-account
  and https://learn.microsoft.com/windows/apps/publish/partner-center/manage-azure-ad-applications-in-partner-center
- Packaging a desktop app by hand: https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-manual-conversion,
  https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-behind-the-scenes,
  https://learn.microsoft.com/windows/msix/package/create-app-package-with-makeappx-tool,
  https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-application,
  https://learn.microsoft.com/windows/apps/package-and-deploy/app-capability-declarations
- Package requirements of the Store: https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/app-package-requirements
- The submission and its listing: https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/create-app-submission,
  https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/screenshots-and-images,
  https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/age-ratings
- Store policies, version 7.20 of 2026-09-15: https://learn.microsoft.com/windows/apps/publish/store-policies
- The developer account: https://learn.microsoft.com/windows/apps/publish/partner-center/open-a-developer-account
- winget: https://learn.microsoft.com/windows/package-manager/winget/install and
  https://learn.microsoft.com/windows/package-manager/winget/source
- The desktop app policy attribute: `UpdateProcThreadAttribute`,
  https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute
