# AxChatLocal.Core, the pure code

Everything of axChatLocal that needs no window: the protocol of the chat server's HTTP (root rule 12: one place per outside program), the conversation, the model the window reads, the rules of the address and the key, the launcher of llama.cpp's server. Unit tested in `tests/AxChatLocal.Tests` from the recordings under `tests/fixtures/chat`. The spec is `docs/axChatLocal/SPEC.md` ("SPEC.md" below); the window is `src/AxChatLocal`. axKit does not defend against code already running as the user (bundle SPEC AX-11.13): nothing here tries to.

## Commands

```
.\test.ps1 AxChatLocal
dotnet run --project tools\ChatRecord -- --out x.http --port 9951 --method GET --path /v1/models   # a new recording, from a server on 127.0.0.1
```

## Where things are

- `ChatEvent` (CH-3.4): axChatLocal's own events (Text, Thinking, ToolCallAsked, Finished, Usage, Failed). Every protocol's stream becomes these; the window knows nothing else of an API.
- `StreamLines` (CH-3.1): Server-Sent Events from bytes as they come, a line or a character split across reads; `[DONE]` ends it.
- `OpenAiChat` (CH-3.1): the one place of the OpenAI-compatible API's words: the request's body, a stream event read into `ChatEvent`s, the model list, the server's error words, `Overflow` (CH-5.2). Every rule is read off a recording, and no shape of answer throws.
- `ChatRun` (CH-2.2, CH-4): the two requests through the `HttpClient` handed in. A reply ends with exactly one `Finished` or `Failed`, whatever happens. Nothing here logs.
- `RouterModels`, `RouterRun` (CH-10.3): llama.cpp's router: its model list, a load, an unload, `/health`. Never `POST /models` (a download) or `DELETE /models`; `RouterTests` holds every source to that.
- `ChatErrors`: the words of a failure, the server's own where it gave some.
- `Conversation` with `Turn` (CH-5.1, CH-5.2): the turns resent with each request after the system prompt; exchanges left out at the user's word; `Identity`, so that a reply is added only to the conversation it was asked in.
- `ChatTranscript` (CH-4): the model the window reads, a `LineStore` without a console: the reply grown in place under `ai:`, its Markdown made plain, the caution (`AiCaution.Replies`) for each model.
- `ContextShortening` (CH-5.2): how many of the oldest exchanges to offer to leave out, and the offer's words. Pure; nothing is left out without the user's word.
- `ReplySpeech` (CH-4.4): the reply said a sentence at a time.
- `AddressRule` (CH-7.2): this computer and the local network alone, plain http to this computer alone. `Check` judges an address written in numbers; `AddressesFor` gives a host's addresses only when the rule takes every one for the scheme (a seam for the resolver); `NotLocalWords`, `PlainHttpWords`. fe80::/10 is not taken (its zone is lost on the way): refused in numbers and for a name left with such addresses alone (`LinkLocalWords`), left out of a name's other addresses; an address is always typed with its scheme (`NoSchemeWords`), none is guessed. The window's client asks it at each connection, and there alone (`AxKitHttp.ForChat`, which also keeps Windows from fetching anything for a certificate).
- `ChatKeys` (CH-7.3): a key per address, DPAPI through `UserSecret` for its own purpose, its file named by a hash of the address; kept only after the server took it, forgotten when refused.
- `ChatDialect`, `ModelChoice`: the presets as data; which model is taken or offered.
- `ChatSettings`, `Connections` with `KeptConnection` (CH-8.3, CH-2.4): the settings file and the kept connections by name. A system prompt is in memory alone; the file holds it sealed (DPAPI). Never a key, never a message. The window changes its connections on copies (`KeptConnection.Copy`, the prompt and its sealed form with it) and sets them whole once the settings take the change, so that a change refused in a run through axKit Tools leaves the window as it was (the second look at c48220bd, M3).
- `KeptConversations` (CH-5.3): one file per kept conversation, encrypted whole (DPAPI), named by date, time and a number. `WriteNew` takes a name only where no file has it; `Rewrite` never makes a removed file again; `RemoveExpired` is the retention, the files named by `Expired`, which names none after a load of the settings that gave an error (`SettingsFile.ReadWhole`; the closing look at 95773473), and `ChatSettings.Load` names a retention of no kind (a number, a name this version lacks, read by `KeepForReader`) as a value not understood, so that it counts too, and makes it until removed, which a later change writes back; a kept file has one temporary name (`TemporaryOf`, the file's with `.tmp`), written over by each write and taken along by `Remove`. Two windows may open one file: the last save wins, and of two saves at the same instant one can fail and says so. No write throws.
- `LlamaServer` (CH-10.1, CH-10.2): the one place of llama-server's start: the exact arguments (the eight are the list; `LauncherTests` holds it exactly), the option check against the build's `--help`, the clean environment with the key in `LLAMA_API_KEY`, a free port, a new key for each start.
- `ServerProcess` (CH-10.1): the plain start (`System.Diagnostics.Process`, the arguments as a list, the program's own folder) in a `ChildJob`, so the server ends with the window; the help read under a time limit; `Ended`; `ListensHereAlone`, the one check after the health, and `HereAlone`, which is not known (null) when Windows gives no table of listeners (`ListenersNow`): the window stops the server then, and F7 says "not known" (`SafetyWords`).
- `FirewallRule` (CH-10.6): the command of the outbound block offered; `Blocks`, whether the offered rule is among Windows' rules as the registry holds them (`RulesNow`, read only), for F7: found by its name (`DisplayName`) and the program's path, active, outbound, a block; no other rule is judged.
- `ModelPreset` (CH-10.4): the router's INI from the user's choices.

## Gotchas

- llama.cpp b12810 names a model by its file's full path in `/v1/models`, and its model list sits behind the key: a key refused at Go is a 401 of the model list.
- The usage comes in a chunk of its own after the finish (`reply-short.http`): `ChatRun.ReadStream` holds the finish back until the stream's end.
- A recording is never edited by hand and never normalised (`.gitattributes`: `*.http -text`).
- The router hands its environment to its model processes: the key in `LLAMA_API_KEY` makes them refuse a caller without it too. They may fetch an `image_url` of a request: axChatLocal sends none.
- `DataFlowTests` holds this code to `docs/axChatLocal/data-flow.json`: a request, a program or a socket needs its `Outside call` comment, a file written its `Data written, <place>:` comment. Write a call plainly, on one line with its access.
- Windows keeps its firewall rules as text values under `FirewallRule.RulesKey`, readable without administrator rights. Measured on 2026-12-02 (550 rules): `v2.33|Action=Allow|Active=TRUE|Dir=Out|Profile=Public|App=%SystemRoot%\system32\spoolsv.exe|Svc=Spooler|Name=...|`, fields between bars, `App=` sometimes with a variable. That computer had no Block rule: the Block form in `FirewallRuleTests` is this form with its Action changed, not a measured one.
- A missing library would open a window of Windows' own: `ServerProcess.Start` sets the error mode the child inherits, so the program ends with `0xC0000135` instead, said in words.
- `--models-max 1`: a load unloads the model loaded before (`models-failed.http`).
