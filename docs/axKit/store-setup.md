# axKit's Microsoft Store account: the setup and the runbook

What exists on Partner Center for axKit, what the maintainer does there by hand, and how a release reaches the Store
through its website (how axKit ships through the Store is `store-distribution.md`; the rules are `SPEC.md` AX-13).
Sections 4 and 7 are not used: other files cite the sections by their numbers.
As `reports-setup.md` does for the reports: no secret is written here, only where each lives.

## 1. What exists

- A Partner Center developer account, an individual one on a personal Microsoft account (never written anywhere),
  with the publisher display name axKit. Its dashboard: https://partner.microsoft.com/dashboard
- The product axKit, Store ID 9PK01L2K5000, package identity `axKit.axKit`, publisher
  `CN=F1B55F68-5EAE-4338-B94B-73044EAE40DA` (`store-distribution.md` 3.0). Its Store page:
  https://apps.microsoft.com/detail/9PK01L2K5000; the install line `winget install 9PK01L2K5000 -s msstore`.
- No application, key or secret for Partner Center: nothing of the repository signs in there (section 2).

## 2. The API route: closed to this account, given up

Microsoft's submission API, and the Store Developer CLI on top of it, speak to Partner Center only as a Microsoft
Entra application with the Manager role on the account, added under Account settings, User management, Microsoft
Entra applications, after a tenant is associated under Account settings, Organization profile, Tenants. On
2026-11-09 the maintainer's Individual account showed no Tenants entry at all, and a report of October 2026 by another
developer with an Individual account (MicrosoftDocs/windows-dev-docs issue 6153, unanswered) shows the Microsoft Entra
applications tab and the developer-program roles missing even after a tenant was associated. Microsoft's pages say
Entra sign-in is for Company accounts and that an Individual account cannot be changed into one.

So the repository has no route through the API (no workflow on a published release, no script that posts the
package, no application's values kept on the maintainer's computer): the application it needs cannot be made, and the
maintainer gave the route up for good (the maintainer's decision, 2026-11-13). Every release reaches the Store as
section 5 says, by an upload on the website, which the assistant makes with the tool of section 6 after the
maintainer's sign-in and his go.

## 3. The first submission (the record of what a submission holds)

Microsoft requires the first publication to go through Partner Center's website, and every later one goes the same
way (section 5): the assistant uploads a release's package through section 6's tool, `tools/EdgeDrive`, after the
maintainer's sign-in and his go. A submission holds every section below. The texts
are `store-listing.md`; the files to upload are in the repository's `publish\store` folder (the six screenshots,
`1-axdown.png` to `6-axprocess.png`) and `publish\msix` (the logo `StoreLogo-300.png`).

1. In Partner Center open Apps and games, then axKit, then "Start your submission". The submission is a list of
   sections; each has a Save button, and the last page has the Submit button. They can be done in any order and over
   several days.
2. Pricing and availability: Markets, all; Visibility, "Make this product available and discoverable in the
   Microsoft Store"; Pricing, Free. Save.
3. Properties: Category, Developer tools. Privacy policy URL, website and support contact as `store-listing.md`
   says. Under Product declarations tick "This product has been tested to meet accessibility guidelines". Save.
4. Age ratings: start the questionnaire and answer truthfully (`store-listing.md`, Age ratings). Save.
5. Store listings, English (United States): Description; What's new in this version; Product features, one per
   field; Screenshots, the six files; Store logos, the 300 pixel file; Search terms; Copyright and trademark info;
   Additional license terms; Developed by. Save. (The texts come from me, field by field.)
6. Packages: upload the package file, the `AxKit-<version>.msix` of the release on GitHub (it carries the reporter
   token the local build lacks), downloaded into the repository's `publish\store` folder (the Store's validation
   refuses a package with more than eight entries or a hidden one: `store-distribution.md` 3.2). Save.
7. Submission options: Publishing hold options, "Publish this submission as soon as it passes certification"; under
   Restricted capabilities the page asks why the package needs `runFullTrust`: the sentence from `store-listing.md`,
   Submission options, in the box (500 characters at most; the section stays Incomplete without it). Save. The notes
   for certification are on the Additional Testing Information page (Supplemental info in the left list), saved by
   the floppy icon beside its title.
8. Press "Submit for certification" on the product's overview once every section says Complete. Certification takes
   from hours to three business days; the state is on the overview (section 8) and, if it fails, the policy it names
   is fixed and the next submission goes the same way.

## 5. How a release reaches the Store: the upload on the website

A release is `release.ps1 <version>`, and then five steps on the website, which take about five minutes: the release's
`AxKit-<version>.msix` downloaded from its GitHub page (I do that and name the path), then in Partner Center: Apps and games, axKit, "Start update"
(a new submission, a copy of the last one), Packages, the file uploaded, Save (the page marks the older package
itself once the new one has validated, and Save drops it: section 6); What's new in this version under Store
listings, the release's notes pasted (I put them on your clipboard); Submit to the Store. The Store does the rest:
certification takes its hours or days, and the Store updates every installed copy by itself afterwards. The
assistant makes these clicks through section 6's tool, after the maintainer's sign-in and his go, and one script does
the five steps with it,
`tools/store-submit.ps1 <version> -WhatsNew <file> [-Submit]` (`docs/axKit/commands.md`): it downloads the package
with gh and checks the provenance GitHub attested for it (this repository's release workflow built it) before it
uploads anything; it stops at a sign-in page, which is yours to answer in its Edge window, and at any step that does
not show what the submissions by hand showed, saying what it saw; without `-Submit` it leaves the update in draft for
Submit to the Store by hand. `-Rehearse` reads only (the package on GitHub, the overview's state and the submission's
pages) and presses nothing; it closes the Edge window only when it started it itself. The script's runs so far: the
rehearsal against 5.10.0 on 2026-11-24 stopped at the sign-in, as it should; on 2026-12-16, for 6.0.0, the rehearsal
in the window the maintainer had signed in to read the package and the overview and then closed that window, as it
did then, and the submission after it started a new Edge, which asked for the sign-in again with the maintainer
away: a new Edge window on the release profile asks for the sign-in each time (seen on 2026-12-15 and 2026-12-16),
so the window he signed in to is kept open until the submission is through. After his second sign-in the
submission of 6.0.0 went through the script up to its last step (section 8).

## 6. Automating the website: tools/EdgeDrive

The website is driven from this computer by `tools/EdgeDrive`, a small C# program with no package that speaks the
DevTools protocol to a Microsoft Edge window, one command per run (the commands are listed at the top of its
`Program.cs`: `targets`, `open`, `use`, `nav`, `text`, `find`, `click`, `clickxy`, `focus`, `type`, `press`,
`upload`, `dropxy`, `front`, `close`, `dialog`, `shot`, `wait`, `eval`, `evalfile`, and `call` for any other method of
the protocol with its parameters as JSON). The window is Edge started on a profile of its own, since Edge refuses
debugging on the everyday profile, with the switches that keep its pages awake:

    msedge.exe --user-data-dir="%LOCALAPPDATA%\AxKit-release\edge-profile" --remote-debugging-port=9222 --disable-features=CalculateNativeWinOcclusion,IntensiveWakeUpThrottling --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows https://partner.microsoft.com/dashboard

The switches matter: Edge treats every page as hidden while the computer's session is locked (the maintainer away
from the keyboard is exactly when the tool runs) and throttles its timers to one tick a minute, so uploads, deletes
and saves seem ignored and happen minutes later, in a heap; with the switches the page stays visible and acts at
once (found 2026-11-08). The maintainer signs in to Partner Center in that window once, with his own second factor;
the window keeps the session while it stays open (a new window on the profile asks for the sign-in again, section
5), and no password is ever handled by the tool. While the port is open, any program of
this account could drive that window, so it is opened for the work and closed after (`call Browser.close '{}'`; the
`close` command closes one tab, and closing the last tab ends Edge with it, which can cost a sign-in). What the
pages need, as the four submissions by hand of 2026-11-08 to 2026-11-18 found them:
Partner Center is an Angular application of web components (`he-button`, `he-select`, `he-checkbox`, `he-option`)
inside shadow roots, so every search of the page walks the shadow roots; a synthetic click serves most controls, but
state the page must register (the age ratings' radios, the IARC terms box) needs a real click (`clickxy`, a mouse
event at the control's place); a button's disabled attribute lags behind what the page shows, so a screenshot
(`shot`) decides; the age ratings questionnaire renders its follow-up questions ten to thirty seconds after an
answer, and loses every answer when the page is left before Save; a file set on the upload field is taken late or not at all, and a
file dropped on the "Drag your packages here" area (`dropxy`, drag events carrying the file's path, as a hand drags:
enter, moves, drop) uploads, so drop once and wait for the page's "Uploading" line before anything else, since every
drop that seems ignored uploads too and the same package then stands twice (the Store refuses a duplicate; Delete
the extra). The page's Delete link acts but shows the result only after a reload. A JavaScript confirm holds the page
and every evaluation until `dialog accept`. The Additional Testing Information page saves through the floppy icon
beside its title ("Save description"), which a script click presses. The package's validation runs for several
minutes after the upload and names its errors and warnings under the package. The Store listing page:
its text fields are plain Angular controls, set by a script (value, then an `input` event) from the texts of
`store-listing.md`; Product features grow one field per press of "Add more" (`feature-0` onwards); the screenshot
card's file input (the first `input[type=file]` of the page, under `clear-upload-card`) takes one file through
`upload` at once while the page is visible, and every uploaded image gets a file input of its own in front of it,
so the card's input is found again before each file; a file dropped with `dropxy` on that card lands three times and
opens in a tab of its own, which hides the listing page behind it, so screenshots go through the input, never a
drop; each image's caption is "Add image caption", a textarea `captionTextArea` and its OK; the keyword picker is an
`he-select` with `freeform` and `multiple`: a keyword typed into its inner input and Enter makes a chip, but the
page's form reads the picker only on its `he-blur` event, so a real click elsewhere (`clickxy` on another field)
after the last keyword is what saves them, a chip is removed by the remove button inside the chip's own shadow root
(removing the element from the page leaves the keyword in the form), and an unfinished word left in the input
glues itself to the next keyword, so the input is emptied first; the logo goes to the "1:1 App tile icon" input (the
file input whose card text says 300 x 300). The page's Save, and the Submission options' Save, land on the product's
overview when they succeed, so a saved page is reopened to check it. "Submit for certification" on the overview
needs every section Complete; it takes the submission to "In certification" at once and shows a satisfaction survey,
dismissed by its Cancel. A release's upload is section 5's five steps done with these commands, and
`tools/store-submit.ps1` (section 5) runs them.

An update: the overview's button is "Start update", and it makes "Product update: In draft (Submission <n>)". On the
Packages page the old package is not removed by hand: once the new one has validated, the page marks the older one
itself ("This package will be removed after you save this page because you have a higher-versioned package that
supports the same customers") and Save drops it. The display's scale matters for `dropxy` and `clickxy`: at 150 per
cent a place read off a screenshot is 1.5 times the tool's coordinates, and a drop that misses the drag area makes
Edge download the file into the Downloads folder instead (delete that copy). The English listing of an update is
reached through the overview's "Languages supported in packages", at `.../submissions/<id>/listings?languageid=4`;
"What's new in this version" takes 1500 characters. An update's sections read Unchanged or Updated, not Complete, and
Submit is enabled all the same. The warning under the package, "The following restricted capabilities require
approval before you can use them in your app: runFullTrust", comes with every submission and is answered
by the reason given in the submission options. Before any of it: Microsoft's sign-in may stop on an offer to set up
a passkey, which only the maintainer answers, in that Edge window.

A drop at the centre of the
"Drag your packages here" area lands on its "browse your files" link, and Edge then downloads the file instead of
uploading it; drop on the area's empty part (`eval` with `document.elementFromPoint(x, y)` should name the area's
`DIV`, not an `A`), which uploads at once. The support contact lives on Properties, under "Support info (optional)",
as the third text field after the privacy policy URL and the website; the Properties page's Save lands on the overview
like the others. The survey's Cancel is the
first `Cancel` that `find` lists (the second is "Cancel certification").

Three page scripts do the parts that go wrong by hand, in `tools/EdgeDrive/store` (each says how it is run). The
overview's content can take more than a minute to come in a minimized window: wait for "Store presence" before
anything, and reload once if it stays grey. Start update then takes about three minutes before "In draft" shows. A
synthetic click on the overview's "Packages" link opens a summary in place and not the page: `submission-pages.js`
reads the submission's number and its pages' addresses from the overview's links, and `nav` opens each. The element
that takes a dropped package is narrower than the row around it (a `DIV` with the attribute `libfilesdroped`, 678
CSS pixels wide in a row of 968): a drop on the row beside it makes Edge save the file into Downloads (delete that
copy), so `drop-point.js` gives a point inside that element and on no link, checked through the shadow roots, for
`dropxy` at once. Upload and validation took under a minute at the fourth submission (2026-11-18),
several minutes at the first. "What's new in this
version" is the text area `#releaseNotes`, set by `release-notes.template.js`, whose text holds "saved", so the
page's Save is the second that `find` lists; the listing is opened again after its Save and its text compared. The
survey after Submit is dismissed by its Cancel, and `call Browser.close '{}'` closes the window and its port.

## 8. Reading the state, and when something fails

- What every submission holds, every section Complete in the first and copied by each update: Free in all markets,
  Developer tools, the accessibility and generative AI declarations, 3+/Everyone, the English listing with six
  screenshots and their captions, seven keywords and the 300 pixel logo, publish as soon as certified, the
  `runFullTrust` reason; an update rewrites the listing's What's new for its version and leaves the rest unchanged.
  An update is submitted for certification at the maintainer's word.
- The overview page (`https://partner.microsoft.com/en-us/dashboard/products/9PK01L2K5000/overview`) shows the step
  a submission is at, as "Product update: In certification (Submission <n>)": Pre-processing, Certification,
  Publishing; certification usually takes hours, up to three business days. Once it passes, the overview says
  "Congrats! Your product is now updated. Your latest product is now available on Microsoft Store" and "Store
  presence (Submission <n>: Last modified on <date>)". `winget show` gives no version for a Store product (read
  2026-11-14), so Partner Center's overview is where a submission's state is read.
- The Store copy on this computer: `winget install 9PK01L2K5000 -s msstore` beside the development copy, then the
  NVDA pass of the Store copy (`store-distribution.md`, phase 6, step 3).
- The last published and the pending submission, with the status and the Store's error and warning codes, are in
  Partner Center under the product's overview.
- A failed certification names the policy; the fix goes into the next release (or, for a listing text, into
  `store-listing.md` and the next submission).
- While a submission is in certification, a release made meanwhile waits: its package is uploaded as the next
  submission once the Store is free.
- Where the last submission stands: 6.0.0, Submission 5, sent on 2026-12-16 at the maintainer's word of the day
  before ("please get it released on github and microsft store without asking me on this one"), "Product update: In
  certification" when the window was closed. `AxKit-6.0.0.msix`, 48.2 MB, its provenance checked; What's new, 1,323
  characters, read back as written. The first submission through `tools/store-submit.ps1`: it started the update,
  dropped the package and saved, wrote and saved What's new, and stopped at its own comparison of the text read
  back (mended: line breaks are compared as one character); the last step, the overview's "Submit for
  certification" and the survey's Cancel, was made with the same commands by hand. On the overview in
  certification, `find Cancel` lists two: the survey's "button: Cancel" and "he-button: Cancel certification",
  which is never pressed.

## 9. Security

No application, key or secret for Partner Center exists: the API route that would need them is given up
(section 2). The website automation of section 6 holds no
credential at all: it drives the maintainer's own signed-in browser on this computer, and only while the debugging
port of that window is open (section 6).
