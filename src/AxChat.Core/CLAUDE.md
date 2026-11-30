# AxChat.Core, the pure code

Everything of axChat that needs no window: the protocol of the chat server's HTTP (root rule 12: one place per outside program), the conversation, the model the window reads, the rules of the address and the key. Unit tested in `tests/AxChat.Tests` from the recordings of llama.cpp's server under `tests/fixtures/chat` (their README says how each was made). The spec is `docs/axChat/SPEC.md` ("SPEC.md" below), with the data rules D1 to D6 of `docs/axChat/local-system.md`; the window is `src/AxChat`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 AxChat
dotnet run --project tools\ChatRecord -- --out x.http --port 9951 --method GET --path /v1/models   # a new recording, from a server on 127.0.0.1
```

## Where things are

- `ChatEvent` (SPEC.md CH-3.4): axChat's own events, one record with a `ChatEventKind` (Text, Thinking, ToolCallAsked, Finished with its `FinishReason`, Usage, Failed). Every protocol's stream becomes these; the window knows nothing else of an API.
- `StreamLines` (CH-3.1, CH-3.1a): Server-Sent Events from bytes as they come; a line or a character split across reads; a line ended by a CRLF, a line feed or a carriage return alone, a leading byte order mark dropped; `data: [DONE]` sets `Done` and nothing after it is read; llama.cpp's `error:` line is an event named "error"; what is left without its blank line at the end is no event.
- `OpenAiChat` (CH-3.1): the one place of the OpenAI-compatible API's words: `RequestBody` from a `Conversation` (the model only when named, `stream: true`, the usage asked for), `Read` of one stream event into `ChatEvent`s, `ReadWhole` for a server that answered with one object, `Models` (`data[].id`), `ErrorWords` (the server's own). Every rule is read off a recording; every element's kind is looked at before a property of it is asked for, so a chunk of another shape gives nothing and never throws.
- `ChatRun` (CH-2.2, CH-4): the two requests through an `HttpClient` handed in (the window's is `AxKit.Core/AxKitHttp.ForChat`): `ModelsAsync` within ten seconds, every failure an answer (a cut-off body, the window closing), `ReplyAsync` reading the reply as it comes and handing each event on. A reply ends with exactly one `Finished` or `Failed`: the server's (also when the connection drops after its finish and before `[DONE]`), `Stopped` at the user's cancellation, `BrokeOff` when the stream ended without its end, `Unreadable` from the last guard for anything else. Each request (`http.SendAsync`) carries its `Outside call` comment. Nothing here logs.
- `ChatErrors` (CH-2.3, CH-4.6): the words of a failure, the server's own where it gave some.
- `Conversation` (CH-5.1): the turns resent each request; a message whose request brought no words is taken back, so that two messages never stand in a row. Memory only (CH-5.3 is a later stage).
- `ChatTranscript` (CH-4.2 to CH-4.6): the model the window reads, a `LineStore` without a console, as axCalc's: the exchange block as axClaude's, the reply under `ai:` grown in place (`Sync`), its Markdown made plain by `AxKit.Core/MarkdownPlain`, a heading a level deeper than its marks, the thinking under `thinking:` hidden until `ShowThinking`, a line for an end that is not the model's own; `AddCaution` writes `AiCaution.Replies` for a model the conversation has none for (again after `Clear`, CH-6.1), `AddTakenBack` writes out a message taken back that could not go into the field (CH-4.6).
- `ReplySpeech` (CH-4.4): the reply said a sentence at a time, joined by `AxKit.Core/Transcript/Utterance`.
- `AddressRule` (CH-7.2): https anywhere, plain http only for this computer and the local network; `Join` an endpoint under an address with a path; `Same`, whether two addresses name one server (CH-2.4a).
- `ChatKeys` (CH-7.3): a key per address, DPAPI through `AxKit.Core/UserSecret`, in `AppPaths.ChatKeysFolder`, its file named by a hash (`NameFor`, pure); kept only after the server took it, forgotten when it is `Refused` (401, 403); `KeptNames`, the keys this account can read, read once for the form.
- `ChatDialect` and `Dialects` (CH-3.2): the two presets of this version as data.
- `ModelChoice` (CH-2.2): one model taken, several offered, none the default; `Shown`, a model's id as said (a llama.cpp path as its file's name).
- `ChatSettings` (CH-8.3): the last connection's dialect, address and model, Speak replies, Show the model's thinking; never a key, never a message.

## Gotchas

- llama.cpp b12810 names a model by its file's full path in `/v1/models` (`models.http`), and its model list sits behind the key like every other endpoint (`models-no-key.http`): a key refused at Go is a 401 of the model list.
- The usage comes in a chunk of its own after the finish, with `choices: []` (`reply-short.http`): `ChatRun.ReadStream` holds the finish back until the stream's end, so the usage is taken before the one end goes out.
- A recording is never edited by hand and never normalised (`.gitattributes`: `*.http -text`): the chunked framing's CRLFs are what the client reads.
