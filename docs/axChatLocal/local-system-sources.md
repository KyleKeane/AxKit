# A private local AI system for axKit: research on every tool in the chain

Written 2026-11-30 for the maintainer and the design of axChatLocal (`docs/axChatLocal/SPEC.md`, `docs/axChatLocal/spin-out.md`).
Research only: nothing was installed, downloaded or built; the only program run was `llama-server.exe --help` of
build b12810 (`C:\Temp\axkit-tools\llama.cpp\b12810`). Local facts about this computer (Windows 11 Pro 10.0.26200)
were read from the registry and from file contents without running anything. Every fact has its source; "page date"
is the date the page itself gives (Microsoft Learn's `ms.date` / `updated_at`, a GitHub commit date, a Hugging Face
`lastModified`), or "no date shown". Where a thing could not be confirmed it says so.

Sections: 0 the short answer; 1 llama.cpp's server; 2 embedding models; 3 lightweight local indexing on Windows;
4 opencode; 5 the all-in-one local RAG tools; 6 privacy and security practice; 7 pandoc; 8 other converters;
9 safety scanning; 10 student data rules; 11 what "could be executed" covers per format; 12 datasets and a record
format; 13 what to build into axKit and what to leave to the user.

---

## 0. The short answer

- **Neither a lightweight indexing program nor opencode is the right base.** The pieces a RAG system over a folder
  of records needs are small and plain: read text out of files, cut it into passages, keep an index, ask the server
  for embeddings, rank, and hand the best passages to the model with the question. Every one of them can be done in
  plain C# with what Windows ships (SQLite with FTS5 in `winsqlite3.dll`, the IFilter text readers, a ZIP reader for
  docx) and llama.cpp's own `/v1/embeddings` and `/v1/rerank` endpoints (sections 1, 3).
- **opencode does not "handle all that".** It is a coding agent: it has no index and no embeddings; it answers by
  letting the model run grep, glob and read tools over files, which is weakest exactly with the small local models a
  7 GB computer can run, and its terminal UI has open NVDA issues (section 4). It would be a second agent under an
  access layer (root rule 12), not a RAG system.
- **The all-in-one RAG tools** (AnythingLLM, Open WebUI, PrivateGPT, LM Studio, GPT4All, Khoj, Jan) each bring a web
  or Electron interface, their own model downloads and their own network contacts to switch off one by one
  (section 5).
- **llama.cpp b12810 is a good server for this with care**: it binds to 127.0.0.1 by default, has an API key, a
  router mode that serves several models from a folder and switches between them by name, embeddings, reranking and
  an `--offline` switch. Three things need axKit's attention: CORS allows every origin by default (so a web page in
  the user's browser can call it unless an API key is set), the router's `POST /models` starts a Hugging Face
  download and, by a reading of b12810's source, does not honour `--offline`, and the built-in web UI carries
  Hugging Face sign-in and sharing (section 1).
- **Absolute privacy** is a chain: localhost binding plus an API key plus no download options plus `--offline`, an
  outbound firewall rule for `llama-server.exe` as the backstop, the index and conversations under the user's own
  folders with BitLocker on the disk, and every word of a record treated as data, never as instructions (section 6).
- **Converters**: read txt, md, html and docx in axKit's own code, PDF and old Office files through Windows' own
  IFilters (this computer has a PDF IFilter in `Windows.Data.Pdf.dll`), and only the rest through pandoc with
  `--sandbox -t plain` (GPL-2.0-or-later, Windows builds signed through SignPath since 3.9, no checksum files; it does
  not read PDF). LibreOffice had 50 security advisories in 2026 and is the worst choice for untrusted files
  (sections 7, 8).
- **Scanning**: Defender's `MpCmdRun -Scan -ScanType 3 -File` and AMSI are callable without third-party code, but
  Defender's cloud protection sends file metadata, and automatically some "safe" samples (.exe, .bat), to Microsoft
  by default (section 9). The "could be executed" checks per format are plain parsing (OOXML parts and external
  relationships, RTF control words, PDF keywords) that C# can do without oletools (section 11).
- **Prompt-injection classifiers**: Meta's Prompt Guard 2 does not run in llama.cpp (DeBERTa-v2) and is gated;
  IBM's Granite Guardian (Apache-2.0) does, but is 2 to 8 B parameters; plain heuristics (invisible characters,
  hidden text, instruction-like phrases) are a signal for review, never a verdict (section 9.3). Public labelled sets
  exist (BIPIA, LLMail-Inject, deepset, SPML), none from student work (section 12).
- **Student work** is very likely an education record under FERPA; keep minimal, de-identified excerpts with
  pseudonymous ids, encrypted at rest, with a written retention period, and nothing leaves the computer without the
  school's policy (section 10; not legal advice).

---

## 1. llama.cpp's server (build b12810)

### 1.1 The build

- b12810 was published on 2026-11-27 (GitHub release `b12810`, `published_at` 2026-11-27T08:11:21Z;
  https://github.com/ggml-org/llama.cpp/releases/tag/b12810). The server README was last changed 2026-11-26
  (https://github.com/ggml-org/llama.cpp/commits/master/tools/server/README.md). The router's source file
  `tools/server/server-models.cpp` at tag b12810 is identical to master of 2026-11-25 (compared byte for byte).
- The folder holds `llama-server.exe`, CPU backends for many processor generations (`ggml-cpu-*.dll`), `llama-cli`,
  `llama-bench`, `llama-quantize`, `llama-tokenize`, `ggml-rpc-server.exe` and others (no `llama-embedding.exe`),
  and **`llama-connect.exe`**, the separate peer-to-peer tunnel program (1.8 below). Local directory listing of
  `C:\Temp\axkit-tools\llama.cpp\b12810`.

### 1.2 Options b12810 really has (from `llama-server.exe --help`, run 2026-11-30)

Quoted from the help text; "default" values as the build prints them.

| Area | Options in b12810 |
| --- | --- |
| Model | `-m, --model FNAME`; `--shard`; `-a, --alias` (model names for the API); `--tags` |
| Downloads (avoid) | `-mu, --model-url`; `-dr, --docker-repo`; `-hf, --hf-repo` (downloads the mmproj too unless `--no-mmproj`); `-hff, --hf-file`; `-hft, --hf-token` (also reads the `HF_TOKEN` environment variable); `-mmu, --mmproj-url`; `-hfd/--spec-draft-hf`; every `--*-default` preset (`--embd-gemma-default`, `--fim-qwen-*`, `--gpt-oss-*`, `--vision-gemma-*`) says "can download weights from the internet" |
| Offline | `--offline`: "Offline mode: forces use of cache, prevents network access" (env `LLAMA_ARG_OFFLINE`); `-cl, --cache-list` |
| Address | `--host` "default: 127.0.0.1" (comma-separated addresses or `.sock` paths); `--port` "default: 9931" |
| Key | `--api-key KEY` (env `LLAMA_API_KEY`, several keys comma-separated); `--api-key-file FNAME` (one per line, `#` comments) |
| TLS | `--ssl-key-file`, `--ssl-cert-file` |
| CORS | `--cors-origins` "default: *", the value `localhost` "only allow same-origin requests (e.g. the built-in UI)"; `--cors-credentials` default enabled, and "if this is enabled and --cors-origins is set to * (default), the Origin header will be echoed back, and credentials will always be allowed" |
| Web UI | `--ui/--webui, --no-ui/--no-webui` "whether to enable Llama Chat, the built-in chat app (default: enabled)"; `--ui-config`, `--ui-config-file`; `--ui-agent` |
| Agent features (off by default; never turn on for this use) | `--tools` (read_file, file_glob_search, grep_search, exec_shell_command, write_file, edit_file, get_info), `--tools-runtime`, `--mcp-servers-config`, `--mcp-servers-json`, `--ui-mcp-proxy`, `--ui-mcp-proxy-allow-private-urls`, `-ag/--agent`, `--allow-unauthenticated-tools`; each "do not enable in untrusted environments" |
| Tunnel (off by default; never turn on) | `--connect` "(experimental) open a peer-to-peer tunnel for server using llama-connect"; `--connect-code` |
| Embeddings | `--embedding, --embeddings` "restrict to only support embedding use case; use only with dedicated embedding models"; `--pooling {none,mean,cls,last,rank}` "use model default if unspecified"; `--embd-normalize N` (default 2, Euclidean) |
| Reranking | `--rerank, --reranking` "enable reranking endpoint on server (default: disabled)" |
| Router | `--models-dir PATH`; `--models-preset PATH` (INI); `--models-max N` (default 4, 0 unlimited); `--models-memory-margin N` (MiB to keep free, unload least recently used); `--models-autoload, --no-models-autoload` (default enabled) |
| Endpoints switched | `--metrics` (default off); `--props` (POST /props, default off); `--slots, --no-slots` (default on); `--slot-save-path` |
| Files the server may read or write | `--media-path` (off), `--media-allow-private-urls` (off), `--log-file`, `--log-prompts-dir` ("Log prompts to directory ... only used for debugging, default: disabled") |
| Other | `--sleep-idle-seconds`, `-to/--timeout` (3600), `--sse-ping-interval` (30), `--jinja` (default on), `--reasoning-format`, `-rea/--reasoning`, `--reasoning-budget`, `--cache-ram` |

Note for axChatLocal: **the default port is 9931, not 8080**; CH-3.2's preset address `http://localhost:8080` and
scenario 1 of the spec need changing (the README's Quick Start says the same: "by default listens on
`127.0.0.1:9931`", https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md, last change 2026-11-26).

### 1.3 Several models in one server: router mode

From the server README (https://raw.githubusercontent.com/ggml-org/llama.cpp/master/tools/server/README.md, last
change 2026-11-26):

- Start: "To start in router mode, launch `llama-server` **without specifying any model**". The router starts one
  instance per model (a child process) and forwards each request to it; "Model instances inherit both command line
  arguments and environment variables from the router server"; "some arguments are controlled by router (e.g.,
  host, port, API key, HF repo, model alias)".
- Where models come from: the cache (`LLAMA_CACHE`), `--models-dir` (GGUF files; a multimodal or multi-file model in
  its own subfolder, a projector's name starting with "mmproj"), and `--models-preset` (an INI file).
- Presets: `version = 1`, an optional `[*]` section for everyone, one section per model; "Keys within a section
  correspond to command-line arguments (without leading dashes)"; precedence command line, then the model's section,
  then `[*]`; preset-only keys `load-on-startup`, `stop-timeout` (default 10 s), `dedup-cache-models`. So an
  embedding model gets its `embedding = true` and `pooling = ...` in its own section.
- Endpoints: `GET /models` (each entry `id`, `path`, `status` with `value` one of `unloaded`, `loading`, `loaded`,
  `sleeping`, `downloading`, `incomplete`; `?reload=1` rereads the list); `POST /models/load` and
  `POST /models/unload` with `{"model": "<name>"}`, answering `{"success": true}`; a request's `"model"` field (or the
  `model` query parameter for GET endpoints) picks the instance; autoload on by default, `--no-models-autoload` or
  `?autoload=false` per request turns it off.
- **Downloads through the API**: `POST /models` "Trigger a new download (non-blocking)", progress at
  `/models/sse`, `DELETE /models?model=...` removes a cached model.
- In single-model mode `GET /v1/models` "Returns information about the loaded model. The returned list always has
  one single element" (same README).
- llama.cpp's own security policy lists the router among "Features not recommended for use in untrusted
  environments (e.g., router, MCP)" and excludes the built-in chat app from its covered topics; it also says "The
  private security disclosure program is disabled until further notice"
  (https://github.com/ggml-org/llama.cpp/blob/master/SECURITY.md, last change 2026-11-16). At startup b12810 prints a
  warning naming "router mode" (`tools/server/server.cpp` at tag b12810).

**Finding, from reading the source (not tested):** at tag b12810 the handler of `POST /models`
(`tools/server/server-models.cpp`, `post_router_models`) builds its download options with `sidecar_download_opts`,
which copies only the Hugging Face token and the sidecars, not `params.offline`; `common_download_get_hf_plan`
(`common/download.cpp`) reaches the network whenever `opts.offline` is false. So a router started with `--offline`
would still contact Hugging Face when anyone who can reach its port posts to `/models`. Sources:
https://github.com/ggml-org/llama.cpp/blob/b12810/tools/server/server-models.cpp (lines 536-545 and 2366-2408) and
https://github.com/ggml-org/llama.cpp/blob/master/common/download.cpp (line 826). axKit's guards: never call
`POST /models` or `DELETE /models`; always set an API key; the outbound firewall rule (section 6).

### 1.4 Embeddings and reranking

From the same README:
- `/v1/embeddings` (OpenAI-compatible): "This endpoint requires that the model uses a pooling different than type
  `none`"; embeddings normalized with the Euclidean norm; `input` a string or an array of strings. The non-OpenAI
  `/embedding` takes `content` and has another response shape.
- `/rerank` (aliases `/v1/rerank`, `/v1/reranking`): needs a reranker model and `--reranking` (or
  `--embedding --pooling rank`); body `query` plus `documents` (Jina form) or `texts` (TEI form), `top_n`; the Jina
  answer is `results` of `{index, relevance_score}`, sorted. "Bidirectional-encoder rerankers must fit the whole
  prompt within `--ubatch-size`".

### 1.5 Downloads, and making sure there are none

- Only the options of 1.2's "Downloads" row download (and the router's `POST /models`). The cache on Windows is
  `LLAMA_CACHE`, else `HF_HUB_CACHE`, `HF_HOME\hub`, `XDG_CACHE_HOME\huggingface\hub`, else
  `%USERPROFILE%\.cache\huggingface\hub` (`common/hf-cache.cpp`,
  https://github.com/ggml-org/llama.cpp/blob/master/common/hf-cache.cpp).
- Downloads honour `HTTP_PROXY`/`HTTPS_PROXY`; "Hosts listed in `NO_PROXY` and loopback addresses are contacted
  directly" (README).
- To be sure: start with `-m <file>` or `--models-dir <folder>` and `--models-preset <file>` only, `--offline`, no
  `-hf`/`-mu`/`-dr`/`--*-default`, no `HF_TOKEN` or `LLAMA_ARG_*` download variables in the child's environment
  (the launcher sets the environment itself), never call `POST /models`, and block the program's outbound traffic.

### 1.6 Telemetry

None found. The server README does not mention telemetry; a code search of the repository for "telemetry" finds
only an environment variable set to switch Hugging Face telemetry off in an evaluation script
(`examples/llama-eval/llama-eval.py`), a test name, and OpenTelemetry packages in the web UI's lock files
(GitHub code search, 2026-11-30). Not confirmed by a statement of the project.

### 1.7 The built-in web UI (Llama Chat)

From `ui/apps/chat/README.md` (https://github.com/ggml-org/llama.cpp/blob/master/ui/apps/chat/README.md, last change
2026-11-27) and `ui/lib/huggingface/README.md`:
- A Svelte web app compiled into the server; conversations in the browser's IndexedDB, settings in localStorage.
- In router mode "a selector and a models manager: load and unload, downloads, Discover from the Hugging Face Hub".
- "Sharing a conversation to a Hugging Face dataset, and the sign-in it needs, is in the builds we release: the
  prebuilt UI llama-server downloads ..."; a build of one's own leaves it out unless asked. So the released b12810
  UI has Hugging Face sign-in and sharing. Hub avatars and metadata are fetched in CORS mode.
- It is not needed by axChatLocal; `--no-ui` removes it. Its accessibility was not assessed here.

### 1.8 The tunnel

`--connect` "spawns llama-connect, which exposes this server to a remote browser over WebRTC"; the binary is built
in a separate project (https://github.com/ggml-org/llama.cpp/blob/master/tools/server/server-connect.h, code search
2026-11-30). Off by default; axKit must never pass it, and `llama-connect.exe` need not be kept beside the server.

### 1.9 Binding and the key

- Default host 127.0.0.1 (help text). `/health` and `/v1/health` are public ("no API key check", `server.cpp` at
  tag b12810, lines 175-176); invalid keys get 401 `authentication_error` "Invalid API Key" (README).
- **CORS**: with the default `*` and no key, b12810 warns "security: no API key is set and CORS allows all origins
  (see https://github.com/ggml-org/llama.cpp/pull/25655)" (`server.cpp` at tag b12810, lines 259-261). A page in
  any browser on the computer can then send requests to `127.0.0.1:9931`. axKit should always start the server with
  a key of its own (a random key, kept with DPAPI, passed through `--api-key-file` or `LLAMA_API_KEY`) and with
  `--cors-origins localhost` or a closed list.
- Agent tools refuse to start on a non-loopback address without a key (`server.cpp` lines 263-271).

---

## 2. Embedding (and reranking) models for a CPU with little memory

All run in llama.cpp as GGUF files. Sizes are of the GGUF files, read from the Hugging Face API
(`https://huggingface.co/api/models/<id>?blobs=true`, read 2026-11-30); licences from the model cards' tags. On a
7 GB machine an embedding model of 25 to 650 MB fits beside a small chat model; the chat model is the larger budget.

| Model | Maker | Params | Dim. | Context | GGUF (repo, size) | Licence | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| bge-small-en-v1.5 | BAAI | 33 M | 384 | 512 | CompendiumLabs/bge-small-en-v1.5-gguf: q8_0 37 MB, q4_k_m 25 MB; ggml-org/bge-small-en-v1.5-Q8_0-GGUF 37 MB | MIT | English. Repo lastModified 2024-02-17 / 2025-02-06 |
| all-MiniLM-L6-v2 | sentence-transformers | 23 M | 384 | 256 word pieces (https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2) | second-state/All-MiniLM-L6-v2-Embedding-GGUF: Q8_0 25 MB | Apache-2.0 | English, old and small |
| nomic-embed-text-v1.5 | Nomic AI | 137 M | 768 (Matryoshka 512/256/128/64) | 8192 | nomic-ai/nomic-embed-text-v1.5-GGUF: Q8_0 146 MB, Q4_K_M 84 MB, f16 274 MB | Apache-2.0 | needs prefixes `search_query: ` and `search_document: ` (https://huggingface.co/nomic-ai/nomic-embed-text-v1.5) |
| nomic-embed-text-v2-moe | Nomic AI | (MoE) | | | nomic-ai/nomic-embed-text-v2-moe-GGUF: Q4_K_M 344 MB, Q8_0 512 MB | Apache-2.0 | multilingual (not re-read) |
| EmbeddingGemma 300M | Google | 303 M | 768 (MRL 512/256/128) | 2048 | ggml-org/embeddinggemma-300M-GGUF: Q8_0 334 MB; unsloth/embeddinggemma-300m-GGUF: Q4_0 278 MB | Gemma Terms of Use (not an open-source licence; the original repo is gated: "you have to accept the conditions") | 100+ languages; prompts `task: search result \| query: ...` and `title: ... \| text: ...`; "activations do not support float16" (https://huggingface.co/google/embeddinggemma-300m, lastModified 2025-09-25). This is the model `--embd-gemma-default` downloads. |
| Qwen3-Embedding-0.6B | Alibaba Qwen | 596 M | up to 1024 (32-1024) | 32K | Qwen/Qwen3-Embedding-0.6B-GGUF: Q8_0 639 MB, f16 1198 MB | Apache-2.0 | 100+ languages; llama.cpp command on the card: `llama-server -m model.gguf --embedding --pooling last -ub 8192`; an instruction on the query side (https://huggingface.co/Qwen/Qwen3-Embedding-0.6B-GGUF, lastModified 2025-07-14) |
| Qwen3-Embedding-4B | Alibaba Qwen | 4 B | | | Q4_K_M 2497 MB | Apache-2.0 | for a larger work computer only |
| bge-m3 | BAAI | (not confirmed) | 1024 | 8192 (https://huggingface.co/BAAI/bge-m3) | gpustack/bge-m3-GGUF: Q4_K_M 438 MB, Q8_0 635 MB; ggml-org/bge-m3-Q8_0-GGUF 635 MB | MIT | multilingual |
| Rerankers: bge-reranker-v2-m3 | BAAI | 568 M | | | gpustack/bge-reranker-v2-m3-GGUF: Q4_K_M 438 MB, Q8_0 636 MB | Apache-2.0 | for `/rerank` |
| Qwen3-Reranker-0.6B | Alibaba Qwen | 0.6 B | | | ggml-org/Qwen3-Reranker-0.6B-Q8_0-GGUF: 639 MB | Apache-2.0 | for `/rerank` |

Where they come from: Hugging Face (huggingface.co), the maker's own repository or a converter's (`ggml-org` is
llama.cpp's organisation; CompendiumLabs, second-state, gpustack, unsloth are third parties). A model is a file the
user fetches once, by hand or with axKit's help, and checks by the SHA-256 the Hugging Face file page shows (not
verified here how axKit would show it). A GGUF file is data read by the server, but llama.cpp's policy still says
"Be careful when running untrusted models" (SECURITY.md above): prefer the makers' own or ggml-org's conversions.

Recommendation for the 7 GB VM: nomic-embed-text-v1.5 Q8_0 (146 MB, Apache-2.0, long context) or bge-small-en-v1.5
(37 MB, MIT) for English records; Qwen3-Embedding-0.6B Q8_0 (639 MB, Apache-2.0) when records are in several
languages or the computer is larger. Not measured here: speed and memory at run time on this VM.

---

## 3. Lightweight local indexing on Windows without third-party runtime code

### 3.1 Windows Search's own index

- **Querying it from a program**: through OLE DB with Windows Search SQL; `ISearchQueryHelper` (from
  `ISearchManager` via `CoCreateInstance(CLSID_CSearchManager, ..., CLSCTX_LOCAL_SERVER, ...)`, then
  `GetCatalog(L"SystemIndex")`, `GetQueryHelper`) gives "the preferred method of getting a properly formatted and
  correct connection string" and turns a user's AQS words into SQL (`GenerateSQLFromUserQuery`, example `SELECT
  "System.ItemUrl" FROM "SystemIndex" WHERE CONTAINS(...)`)
  (https://learn.microsoft.com/en-us/windows/win32/search/-search-3x-wds-qryidx-searchqueryhelper, ms.date
  2018-05-31, updated 2025-10-03; https://learn.microsoft.com/en-us/windows/win32/search/-search-3x-wds-qryidx-overview,
  same dates). On this computer the provider `Search.CollatorDSO` is registered (`tquery.dll`) and ADO
  (`ADODB.Connection`, `msado15.dll`) is present (registry, read 2026-11-30).
- **From .NET 10 without NuGet**: `System.Data.OleDb` is a NuGet package (version 11.0.0, 2026-11-10,
  https://www.nuget.org/packages/System.Data.OleDb), so it is ruled out. What remains is COM: `ISearchQueryHelper`
  through `[ComImport]` interfaces (plain, P/Invoke-like), and then either the OLE DB `IRowset` interfaces by hand
  (long and error-prone) or ADO through late-bound COM (`dynamic`), which is reflection-like and against B-10. Hard
  in plain C#. Not tried.
- **What it indexes**: "Classic" indexes Documents, Pictures, Music and the desktop; "Enhanced" the whole PC;
  properties and, for text files, contents; per file type "properties only" can be chosen. "The index is stored
  locally on your PC"; Microsoft "doesn't store this data or use it to train AI models, but apps you install may be
  able to read it"; on Copilot+ PCs "semantic indexing is enabled by default"
  (https://support.microsoft.com/en-us/windows/search-indexing-in-windows-da061c83-af6b-095c-0f7a-4dfecda4d15a, no
  date shown). The Windows Search service on this computer is Running, start type Automatic (read 2026-11-30).
- **What it sends**: the local index is not described as sent anywhere. Separate settings, under Settings, Privacy
  and security, Search permissions, control "Cloud content search" (results from OneDrive, Outlook, SharePoint for a
  Microsoft or work account) and the search history
  (https://support.microsoft.com/en-us/windows/privacy/windows-search-and-privacy, no date shown). That page also
  says web results and suggestions are "powered by Bing", that "Windows Search saves your search history locally on
  your device", and of semantic indexing "All data gathered from semantic indexing is stored locally on your PC ...
  None of it is stored by Microsoft"; it does not say in so many words that the ordinary index is never sent. A
  program querying the index through OLE DB is not the Start box, and is not described as sending anything.
- **Fit for RAG**: it finds files, not passages; a record's text is not returned by the query, only properties; its
  scope is what the user's indexing options include; its ranking is keyword ranking. Useful at most for "which files
  mention X"; not the index of a RAG system.

### 3.2 The SQLite that ships with Windows (`winsqlite3.dll`)

- Present at `C:\Windows\System32\winsqlite3.dll` (1,181,512 bytes). Its compiled-in strings name SQLite **3.53.4**,
  source id dated 2026-07-24, and the compile options include **`ENABLE_FTS5`**, `ENABLE_FTS3`, `ENABLE_FTS4`,
  `ENABLE_RTREE`, `THREADSAFE=1`,
  `TEMP_STORE=1`, `DEFAULT_SYNCHRONOUS=2` (read from the file's bytes, 2026-11-30; not run).
- Microsoft says: "All supported versions of Windows support SQLite, so your app does not have to package SQLite
  libraries. Instead, your app can use the version of SQLite that comes installed with Windows ... The Windows
  version of SQLite is maintained by Microsoft in coordination with SQLite.org"
  (https://learn.microsoft.com/en-us/windows/apps/develop/data-access/sqlite-data-access, ms.date 2026-09-10). The
  page then uses the Microsoft.Data.Sqlite NuGet package, which is ruled out for axKit.
- **Not confirmed**: a Microsoft page documenting `winsqlite3.dll`'s exports for P/Invoke. The SQLitePCLRaw
  provider does exactly that ("the SQLite library provided with Windows 10",
  https://www.nuget.org/packages/SQLitePCLRaw.provider.winsqlite3), which shows the exports are the standard
  `sqlite3_*` C API. On x64 the calling convention question does not arise; on 32-bit x86 winsqlite3 is reported to
  use `__stdcall` (not confirmed here; axKit is x64).
- **FTS5 gives BM25** ranking (`bm25()` and `ORDER BY rank`), prefix queries and phrase queries
  (https://sqlite.org/fts5.html). Vectors can be kept as BLOBs in the same file and compared in C#.
- Privacy: a file on disk under the user's folder; nothing on the network. Memory: small (page cache, default
  settings). Plain C#: about a dozen P/Invoke declarations (`sqlite3_open_v2`, `prepare_v2`, `bind_*`, `step`,
  `column_*`, `finalize`, `close_v2`, `errmsg`), which fits B-10.

### 3.3 Windows' IFilter text readers

- `LoadIFilter(path, null, out IFilter)` in `query.dll` finds the registered filter for a file by its extension
  (https://learn.microsoft.com/en-us/windows/win32/api/ntquery/nf-ntquery-loadifilter, ms.date 2018-12-05, updated
  2024-02-22); then `IFilter::Init`, `GetChunk`, `GetText` give the text.
- The filters Microsoft lists as shipping with Windows: MIME (`mimefilt.dll`, .eml/.mht), HTML (`nlhtml.dll`),
  "Document Filter Handler" for Word, Excel, PowerPoint (`offfilt.dll`, the old .doc/.xls/.ppt), plain text and null
  (`query.dll`) (https://learn.microsoft.com/en-us/windows/win32/search/-search-ifilter-implementations, ms.date
  2018-05-31, updated 2025-10-03). The page lists no PDF filter and no filter for .docx.
- **On this computer** (registry `PersistentHandler` entries, read 2026-11-30): `.pdf` is handled by a filter in
  `C:\Windows\System32\Windows.Data.Pdf.dll` ("PDF WinRT APIs"), so this Windows 11 build ships a PDF IFilter that
  Microsoft's page does not list; `.doc` by `OffFilt.dll`; `.rtf` by `rtffilt.dll`; `.html` by `nlhtml.dll`; `.txt`
  and `.msg` by `query.dll`; **`.docx`, `.xlsx`, `.pptx`, `.odt` and `.md` have none** (the Office filter pack comes
  with Office, which is not installed here). Not confirmed: from which Windows version the PDF filter ships.
- Security: Microsoft's guidance is that "IFilters ... run in the Local Security context" and must guard buffers
  (https://learn.microsoft.com/en-us/windows/win32/search/-search-3x-wds-extidx-filters, ms.date 2018-05-31). Windows
  Search runs them in its own filter host; a program calling `LoadIFilter` runs the filter **inside its own
  process**, so a malformed file attacks axKit's process. Run extraction in a separate, short-lived child process of
  axKit's own (as the bundle already does for its outside programs), with a time limit.
- Plain C#: `LoadIFilter` by P/Invoke and `IFilter` as a `[ComImport]` interface: moderate (a few hundred lines),
  no third-party code. Memory: small.
- For .docx without Office: a .docx is a ZIP; `System.IO.Compression.ZipArchive` (in .NET) and `System.Xml` read
  `word/document.xml`'s `w:t` runs. Plain and safe-ish (no macros run; mind ZIP bombs and XML entity expansion,
  which `XmlReader` disables by default for DTDs in .NET; not re-checked here).

### 3.4 Plain C# indexes

- **BM25 over text files**: either FTS5 (above) or an inverted index in C# (term to postings, document lengths,
  k1 = 1.2, b = 0.75 are the usual constants). A few hundred lines; memory proportional to the vocabulary and the
  postings. FTS5 is less code and already tested.
- **A vector file with cosine search**: one float32 array per chunk (dimension 384 to 1024), normalized at write
  time so cosine is a dot product; brute force over all chunks. For 10,000 chunks of 768 dimensions that is 30 MB of
  floats and 7.7 million multiply-adds per query, milliseconds on a CPU (arithmetic, not measured). No approximate
  index is needed below about a hundred thousand chunks (a judgement, not a source).
- **Hybrid**: BM25 candidates plus vector candidates, merged (reciprocal rank fusion is the common method; not
  sourced here), then optionally `/rerank`.

---

## 4. opencode

- **What it is**: "an open source coding agent" with terminal, desktop and web interfaces (https://opencode.ai/docs/,
  no date shown). The repository `sst/opencode` now answers as `anomalyco/opencode`, licence **MIT**, last push
  2026-11-30, latest release v1.19.6 of 2026-11-17 (GitHub API, read 2026-11-30). Installed as a native binary
  (script, npm with a postinstall that picks the binary, Bun, others), desktop builds for Windows (.exe).
- **Folder of records**: no index and no embeddings in its documents. Its tools are Read, Glob, Grep, Edit, Write,
  Patch, Shell, Webfetch, Websearch, image generation, Question, Skill, Subagent, Execute, Sessions, Worktrees,
  Browser (`services/site/src/docs/content/tools.mdx`). "References give OpenCode named access to directories outside
  the current project ... ask the agent to inspect the relevant path"
  (`services/site/src/docs/content/references.mdx`). So it answers from records by letting the model search and read
  them with tools, an agent loop; with a small local model that loop is unreliable (a judgement; CH-D6 of axChatLocal's
  spec says the same of local tool calls).
- **Local models**: Ollama discovered at `http://127.0.0.1:11434`, LM Studio at `http://127.0.0.1:1234/v1`; "For
  another OpenAI-compatible runtime, use the custom provider recipe and list its models explicitly", e.g. a
  `llamacpp` provider with `"package": "@opencode/ai/providers/openai-compatible"` and `settings.baseURL`
  (https://opencode.ai/docs/providers/, no date shown).
- **Telemetry and network contacts** (from `services/site/src/docs/v1/content/cli.mdx`, last change 2026-11-10;
  `services/site/src/docs/content/troubleshooting.mdx`; `packages/schema/src/config.ts`; GitHub, read 2026-11-30):
  - No telemetry by default found: logs and traces go to an OpenTelemetry collector only when
    `OTEL_EXPORTER_OTLP_ENDPOINT` is set ("Export telemetry" section).
  - The model catalog from models.dev: `OPENCODE_DISABLE_MODELS_FETCH` "Disable fetching models from remote
    sources", `OPENCODE_MODELS_PATH` to load it from a local file.
  - Updates: `update` "disable" | "notify" (default) | "auto" (https://opencode.ai/docs/config/), and
    `OPENCODE_DISABLE_AUTOUPDATE`.
  - Sharing sessions: `share` "manual" | "auto" | "disabled" ("Control whether sessions may be shared manually,
    automatically, or not at all"); the default and the share host (the repository has a `services/legacy/src/share.ts`
    and the domain `opncd.ai`) were not confirmed.
  - LSP servers downloaded automatically unless `OPENCODE_DISABLE_LSP_DOWNLOAD`; plugins from packages
    (`OPENCODE_PURE` runs without external plugins); web search tools (Exa, Parallel) are opt-in variables;
    `OPENCODE_DISABLE_EMBEDDED_WEB_UI` "use the remote UI fallback" (so the remote UI is a network contact when the
    bundled one is off); `opencode pair` makes a one-time web link; it reads `~/.claude` (CLAUDE.md, skills) unless
    `OPENCODE_DISABLE_CLAUDE_CODE`.
- **Accessibility**: open issues in its tracker (GitHub search, 2026-11-30): #63909 "tui: NVDA screen reader cannot
  read session tabs, live progress, or slash-command menu focus" (open, 2026-11-14); #43771 "Add proper navigation
  commands and cursor for screen-readers" (open, 2026-08-21); #39368 "add screen-reader-friendly TUI mode" (open,
  2026-07-28); several web and desktop UI issues open and closed (#57491, #57464, #57493, #65587; fixed: #33137,
  #41408, #54652). Under axKit it would need an access layer of its own (rule 12), like axChatCloud's.
- **Verdict**: opencode is a second agent (rule 12's "second program of the same kind"), worth an access layer
  later for coding with a local model, not the RAG system for records.

---

## 5. The all-in-one local RAG tools

Checked 2026-11-30 from each project's documents and, where the documents were silent, its source on the default
branch ("code, main" = read on that date through the GitHub API). Nothing was installed or run. No project has an
accessibility statement or VPAT that could be found; the screen-reader evidence is GitHub issues and pull requests.
No project documents encryption at rest of documents, chunks or vectors (Open WebUI's optional SQLCipher database
is the one exception, for its database).

### 5.1 AnythingLLM (Mintplex Labs)
- Workspaces of uploaded documents ("PDF, TXT, DOCX, etc"); vector store LanceDB, embedder the built-in "AnythingLLM
  Native Embedder" (https://github.com/Mintplex-Labs/anything-llm, README committed 2026-11-17).
- **Telemetry on by default**, to PostHog: install type, document added or removed, vector store, provider and
  model, "chat sent"; the README says no content and no IP. Off with `DISABLE_TELEMETRY="true"` or the Privacy
  toggle (`server/utils/telemetry/index.js`, code, main). The desktop privacy page names PostHog and Cloudflare and
  says the app "can run entirely offline" (https://docs.anythingllm.com/installation-desktop/privacy, "Effective July
  14, 2025").
- Other contacts (README): `cdn.anythingllm.com` for model downloads, GitHub for "flat files ... for context window
  caching", the optional Community Hub. Update check not confirmed.
- Storage on Windows: `%APPDATA%\anythingllm-desktop\storage` with `anythingllm.db` (SQLite), `lancedb/`,
  `documents/` (parsed text), `vector-cache/`, `models/` (https://docs.anythingllm.com/installation-desktop/storage,
  no date shown). Some stored strings are encrypted (`EncryptionManager`, code, main); documents and vectors are not
  documented as encrypted.
- Licence MIT; latest v1.20.0, 2026-11-17. Electron desktop, or a web UI under Docker. Accessibility: label issues
  #1022 and #1023 closed 2024-04-03; announcement pull requests #6135 (2026-08-17) and #6752 (2026-10-17) merged.
- Connects to an OpenAI-compatible server ("OpenAI (Generic)"), so to llama.cpp's.

### 5.2 Open WebUI
- Knowledge bases and uploads; vector store Chroma by default at `DATA_DIR/vector_db`; default embedder
  `sentence-transformers/all-MiniLM-L6-v2` (`backend/open_webui/config.py`, code, main).
- Telemetry: none of its own found; OpenTelemetry off by default (`ENABLE_OTEL_*=False`, `env.py`); the Docker image
  sets `SCARF_NO_ANALYTICS=true`, `DO_NOT_TRACK=true`, `ANONYMIZED_TELEMETRY=false`; a pip install must set them
  itself (not checked).
- Other contacts: **a version check to `api.github.com` on by default** (`ENABLE_VERSION_UPDATE_CHECK=true`,
  `main.py`); Hugging Face downloads of the embedding model, Whisper and tiktoken at first use; community sharing to
  openwebui.com on by default as a button. `OFFLINE_MODE=true` sets `HF_HUB_OFFLINE=1` and stops the version check,
  but the docs say such variables "do not block outbound connections"
  (https://docs.openwebui.com/tutorials/maintenance/offline-mode, no date shown).
- Storage: `DATA_DIR/webui.db` (SQLite; SQLCipher optional with `DATABASE_TYPE=sqlite+sqlcipher` and
  `DATABASE_PASSWORD`), `DATA_DIR/uploads`, the Chroma folder.
- **Licence**: the "Open WebUI License": BSD-3-Clause through v0.6.5; from v0.6.6 (2025-04-19) a branding clause
  (the "Open WebUI" branding may not be removed unless 50 users or fewer in 30 days, or an enterprise licence); "not
  an OSI-approved 'open source' license" (https://docs.openwebui.com/license/, no date shown; LICENSE changed
  2026-04-14). Latest v0.13.5, 2026-11-25.
- A web UI in a browser over a Python or Docker server. Accessibility: very active (about 195 merged pull requests
  mention "screen reader", e.g. #33412 of 2026-10-30), with about 10 issues opened 2026-11-29 still open (missing
  pressed, selected and expanded states; views with no headings or live regions); #2790 "enh: accessibility" open
  since 2024-06-03.
- Connects to any OpenAI-compatible endpoint (`OPENAI_API_BASE_URL`).

### 5.3 PrivateGPT (zylon-ai)
- v1.0 (2026-06-03) is a rewrite: "the open-source API layer"; it "does **not** run models itself" and needs an
  OpenAI-compatible server for chat and embeddings (`OPENAI_API_BASE`, `OPENAI_EMBEDDING_API_BASE`); a "workbench"
  web UI at `/ui` (https://github.com/zylon-ai/private-gpt, README on main, read 2026-11-30). Vector store Qdrant
  embedded at `local_data/qdrant`; `settings.yaml` also names Postgres and Redis (whether a minimal run needs them:
  not confirmed).
- Telemetry: none found; OpenTelemetry libraries present; a local JSONL trace exporter with `capture_content: true`
  writing `local_data/traces/traces.jsonl` (whether active when `observability.mode` is `none`: not confirmed; it
  would keep prompts and documents' text in a local file). Web search off by default; the install pulls wheels from
  `wheels.privategpt.dev`.
- Licence Apache-2.0; v1.0.1, 2026-06-18. Web UI. No screen-reader issues found.

### 5.4 LM Studio (chat with documents)
- Attach .docx, .pdf or .txt to a chat; a document that fits the context is inserted whole, a longer one goes
  through RAG (https://lmstudio.ai/docs/app/basics/rag, no date shown); the built-in plugin `lmstudio/rag-v1`. No
  folder index. Its embedding model and store: not confirmed.
- "The application does not include telemetry or user-specific tracking"; update checks send app version, build, OS
  and IP; model search sends "anonymized search queries"; paid cloud features exist
  (https://lmstudio.ai/app-privacy, last updated 10/19/2026).
- Conversations as JSON in `%USERPROFILE%\.lmstudio\conversations` (https://lmstudio.ai/docs/app/basics/chat, no
  date shown).
- **Proprietary, closed source** (https://lmstudio.ai/app-terms, "Version: August 23, 2026"). Electron (not
  confirmed on an official page). Accessibility: `lmstudio-ai/lmstudio-bug-tracker` #222 "screenreader accessibility
  is broken", buttons read as "button [object Object]", open since 2024-11-27; #2636 (2026-11-23) no keyboard
  scrolling in the chat view.
- An external llama.cpp server only through the `lmstudio/openai-compat-endpoint` plugin.

### 5.5 GPT4All (Nomic; LocalDocs)
- LocalDocs indexes folders (default extensions docx, pdf, txt, md, rst; `gpt4all-chat/src/mysettings.cpp`); local
  embedder `nomic-embed-text-v1.5.f16.gguf`, optional Nomic API; index in SQLite `localdocs_v<N>.db`.
- **Telemetry opt-in**, off by default, asked at first start; analytics to Mixpanel with an `api.ipify.org` lookup;
  the "Datalake" opt-in sends conversations to `api.gpt4all.io`, where they become openly available
  (`StartupDialog.qml`); some requests set `VerifyNone` (TLS not verified) (`network.cpp`); release notes, news and
  model downloads over plain HTTP from `gpt4all.io` (`download.cpp`). All code, main.
- MIT. Native Qt/QML. **NVDA and JAWS cannot navigate it**: #2649 (open since 2024-07-11, a university JAWS test)
  and #3604 "NVDA/JAWS Unable to Navigate GPT4All UI (Windows 11)" (open, 2025-08-02).
- Looks dormant: last release v3.10.0 2025-02-25, last push 2025-05-27.

### 5.6 Khoj
- Indexes notes and documents synced from its clients; embedder `thenlper/gte-small` and reranker
  `mixedbread-ai/mxbai-rerank-xsmall-v1` fetched from Hugging Face; Postgres with pgvector.
- **Telemetry on by default** to `khoj.beta.haletic.com/v1/telemetry` (`utils/constants.py`); off with
  `KHOJ_TELEMETRY_DISABLE=True` (https://docs.khoj.dev/miscellaneous/telemetry, no date shown); the desktop client
  auto-updates (https://docs.khoj.dev/get-started/setup).
- AGPL-3.0-or-later; 2.0.0-beta.28 of 2026-03-26. Web UI plus an Electron sync client. No screen-reader issues found.
  Connects to llama.cpp's server as an "AI Model API".

### 5.7 Jan (jan.ai, Menlo Research)
- Chat attachments and "Project Files" that are "chunked and indexed" (PDF, Markdown, DOCX, XLSX, PPTX, code)
  (https://docs.jan.ai/desktop/file-upload, no date shown); retrieval needs a tool-using model; vector store a Tauri
  plugin on SQLite (code, main).
- Telemetry **opt-in** at first launch, PostHog EU, `opt_out_capturing_by_default: true`
  (`docs/src/pages/docs/desktop/privacy.mdx`, committed 2025-09-24; `AnalyticProvider.tsx`). Updater
  `apps.jan.ai/update-check` and GitHub; its content security policy allows Google Fonts.
- Data in `%APPDATA%\Jan\data`, a thread as `messages.jsonl` (https://docs.jan.ai/desktop/data-folder).
- Apache-2.0 since 2025-05-20 (AGPL before); v0.8.8 of 2026-10-28. Tauri (WebView2). Small accessible-name fixes
  in 2026 (#9160, #9159). Bundles llama.cpp; connects to OpenAI-compatible servers.

### 5.8 Others
- **Ollama's app**: no folder RAG; update check to `ollama.com/api/update`; cloud models and web search unless
  `OLLAMA_NO_CLOUD=1` (https://docs.ollama.com/faq); MIT; v0.40.19 of 2026-11-26; NVDA issue #11806 open since
  2025-08-08; talks only to Ollama's own server.
- **Msty**: "Knowledge Stacks" over folders with watch modes; reranking through Jina's cloud API; says it collects no
  "product analytics, usage telemetry, or crash-reporting telemetry" (https://msty.ai/privacy/, last updated
  2026-09-16); proprietary and paid; no public issue tracker.

### 5.9 Comparison

| Tool | Licence | Telemetry by default | Interface | Screen-reader evidence | Uses a llama.cpp server |
| --- | --- | --- | --- | --- | --- |
| AnythingLLM | MIT | On (PostHog) | Electron; web | label bugs fixed 2024, announcements 2026 | Yes |
| Open WebUI | custom, not OSI | none of its own; version check on | web | very active, gaps open | Yes |
| PrivateGPT 1.0 | Apache-2.0 | none found; local traces | web | none | Yes (required) |
| LM Studio | proprietary | none; update checks, search queries | Electron (unconfirmed) | "broken", open since 2024 | plugin only |
| GPT4All | MIT, dormant | opt-in (Mixpanel; Datalake) | Qt/QML | NVDA/JAWS cannot navigate | Yes |
| Khoj | AGPL-3.0+ | On | web + Electron | none found | Yes |
| Jan | Apache-2.0 | opt-in | Tauri/WebView2 | small fixes | Yes |
| Ollama app | MIT | none; update check, cloud on | webview | NVDA issue open | No |
| Msty | proprietary | none per policy | (unconfirmed) | no tracker | (unconfirmed) |

For this maintainer every one of them is a second interface (a browser or Electron window) that NVDA reads less
reliably than axKit's native controls, with its own model downloads and network contacts to switch off and keep
switched off across updates. None encrypts its index. They are useful as references for what a RAG feature
offers (citations, per-collection settings, watch modes), not as the system.

---

## 6. Privacy and security practice for the chain

### 6.1 Where each thing is stored, and how it is protected

| What | Where (proposed) | Protection |
| --- | --- | --- |
| The records | where the user keeps them; axKit reads, never moves or copies them | the user's own; BitLocker on the disk |
| Extracted text and chunks | one SQLite file per collection under `Documents\axKit\axChatLocal\collections` (AX-5.11) | file ACL of the user's profile; BitLocker; optional EFS on the folder |
| Embeddings | BLOBs in the same file | as above |
| Conversations | `Documents\axKit\axChatLocal\conversations`, off until turned on (CH-5.3, decided) | as above |
| The server's API key | `UserSecret` (DPAPI) | DPAPI |
| Model files | a folder the user picks (`--models-dir`) | integrity by hash; not secret |

- **DPAPI** (`CryptProtectData`): "Typically, only a user with the same logon credential as the user who encrypted
  the data can decrypt the data. In addition, the encryption and decryption usually must be done on the same
  computer"; a MAC guards against tampering; `CRYPTPROTECT_LOCAL_MACHINE` would let any user of the computer decrypt
  (https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata, ms.date 2025-11-13, updated
  2026-11-02). Good for small secrets; encrypting every chunk with it would make FTS5 search impossible, so it is the
  wrong tool for the index.
- **EFS**: "cryptographic protection of individual files on NTFS file system volumes using a public-key system"; for
  a lost or stolen laptop (https://learn.microsoft.com/en-us/windows/win32/fileio/file-encryption, ms.date
  2025-07-08). Edition availability (not in Home) was not confirmed on that page.
- **BitLocker**: whole-volume encryption against "lost, stolen, or inappropriately decommissioned devices"; editions
  Pro, Enterprise, Education; "device encryption" turns it on automatically on qualifying devices and backs the
  recovery key up to the Microsoft account, Entra ID or AD DS; "If a device uses only local accounts, then it remains
  unprotected even though the data is encrypted"
  (https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/, ms.date
  2026-11-03, updated 2026-11-17). It does not protect against a program running as the user, which reads every
  file the user can.
- So: at rest, BitLocker (the user's or the organisation's setting, not axKit's) plus the profile's ACL is the
  baseline; EFS on axKit's collections folder is an option the user can turn on; DPAPI for keys only.

### 6.2 Prompt injection from documents

- OWASP LLM01:2025: indirect prompt injection is when the model processes "external content, such as web pages or
  files", and instructions embedded in it alter the behaviour; "RAG and fine-tuning ... don't fully prevent prompt
  injection"; hidden instructions need not be visible to a person. Mitigations listed: constrain model behaviour,
  define and validate output formats, input and output filtering, least privilege, human approval for high-risk
  actions, "Segregate and identify external content", adversarial testing; "fool-proof prevention" is unclear
  (https://genai.owasp.org/llmrisk/llm01-prompt-injection/, 2025, no finer date).
- Microsoft's "Spotlighting" (delimiting, datamarking, encoding the retrieved text) reduced attack success "from
  greater than 50% to below 2%" on GPT-family models in its experiments (Hines et al., arXiv 2403.14720, March 2024,
  https://arxiv.org/abs/2403.14720); a later CTF summary says it does not hold against determined adaptive attackers
  (third-party README, https://github.com/realArcherL/spotlighting-datamarking, not verified further).
- llama.cpp's own advice for untrusted inputs: sandboxing, pre-analysis with prompt-injection fuzzing, updates, input
  sanitation (SECURITY.md above).
- What this means for axChatLocal: the model has no tools (CH-D6) and nothing it writes is run (CH-6.2), so an injected
  instruction can at worst change the answer the user hears; the answer is labelled `ai:` with AiCaution's words.
  The real risk left is a wrong or misleading answer, and exfiltration through links the user follows. axChatLocal can:
  mark retrieved passages as data (delimiters and a system prompt that says so), always name the source file and
  place of each passage so the user can read the record itself, never render links or images from a reply, and
  scan passages for instruction-like text and invisible characters before they are sent (section 9.3).

### 6.3 What a "nothing leaves the computer" guarantee needs

1. **The server never downloads**: no download options (1.5), `--offline`, no `POST /models`, the launcher's own
   environment for the child (no `HF_TOKEN`, no `LLAMA_ARG_*` from the user's environment).
2. **The server is reachable only from this computer**: `--host 127.0.0.1`, an API key, `--cors-origins` closed,
   `--no-ui` (removes the web UI with its Hugging Face sign-in and sharing), no `--connect`, no `--tools`, no MCP.
3. **No update checks or telemetry in the chain**: llama.cpp has none found; axKit's own updater is a setting (root
   rule 8); opencode's and the RAG tools' must be turned off one by one (sections 4, 5).
4. **A backstop the user controls**: an outbound block rule in Windows Firewall for `llama-server.exe` (and any
   converter): `New-NetFirewallRule -DisplayName ... -Direction Outbound -Program <path> -Action Block`; "Block:
   Network packets that match all criteria specified in this rule are dropped by the firewall"
   (https://learn.microsoft.com/en-us/powershell/module/netsecurity/new-netfirewallrule, updated 2025-05-14).
   Loopback traffic to 127.0.0.1 is not affected by such a rule in practice (not confirmed on a Microsoft page).
   Creating it needs administrator rights, so it is the user's step, offered with the exact command.
5. **Microsoft Defender's cloud protection** sends file metadata, and samples of some files, to Microsoft by default
   (section 9.1); that is the operating system's contact, not the chain's, and the user decides.
6. **axChatLocal's own requests** go only to the address of the connection (CH-7.1), here 127.0.0.1.

---

## 7. pandoc

Checked 2026-11-30 by web reads and read-only GitHub API calls; nothing was downloaded, so **no Authenticode
signature was checked directly**.

- **Maker**: John MacFarlane (copyright 2006-2024, `COPYRIGHT` in https://github.com/jgm/pandoc, no date shown);
  co-maintainer Albert Krewinkel; funding: GitHub Sponsors for `jgm` and `tarleb` (`.github/FUNDING.yml`); no other
  sponsorship found.
- **Licence**: "GPL, version 2 or later"; pandoc-types BSD-3-Clause (same file).
- **Releases**: latest 3.14, published 2026-11-12, with `pandoc-3.14-windows-x86_64.msi` and `.zip`; **no checksum
  file and no detached signature** among the assets (`gh api repos/jgm/pandoc/releases/latest`). Changelog of 3.9
  (2026-02-03): "We now sign Windows artifacts with a code signing certificate provided by SignPath";
  `.github/workflows/sign-windows.yml` (changed 2026-10-18) sends the MSI and zip to SignPath. The signature on the
  3.14 MSI itself and the certificate's subject: not confirmed.
- **The manual's "A note on security"** (https://pandoc.org/MANUAL.html, no date shown; rewritten in 3.10.1,
  2026-07-21, per the changelog), in short: pandoc writes only what is asked, but "a filter or custom writer could in
  principle do anything on your file system"; several input formats (LaTeX, Org, RST, Typst) have `include`
  directives that can expose local files, which `--sandbox` blocks; "In reading HTML files, pandoc will attempt to
  include the contents of `iframe` elements", a file-read and server-side request forgery risk, mitigated by
  `--sandbox` or `-f html+raw_html`; "Using pandoc with `--pdf-engine` introduces additional risks, which cannot be
  mitigated by using `--sandbox`"; HTML output is not guaranteed safe; some inputs slow the parsers badly, so use a
  timeout and cap the heap.
- **`--sandbox`**: since **2.15 (2021-10-23)**; readers and writers "only have access to input files (and other files
  specified directly on command line)", "enforced in the type system"; "Filters, PDF production, custom writers are
  unaffected"; "Anyone using pandoc on untrusted user input should use this option" (manual); the manual also says readers and
  writers that need data files (such as docx) can fail in sandbox mode unless the binary was built with
  `embed_data_files` (whether the released Windows binary is: not confirmed, to be tried). 3.6 (2024-12-07) made
  it apply to `--embed-resources`. Not confirmed: whether an input given as a URL is fetched under `--sandbox`.
- **Network**: an input may be "an absolute URI"; `--bibliography` and `--csl` take URLs; `--extract-media` "Media
  are downloaded, read from the file system, or extracted"; `--embed-resources` "Scripts, images, and stylesheets at
  absolute URLs will be downloaded"; the HTML reader fetches iframes; PDF engines are outside the sandbox (manual).
  Offline: `--sandbox`, local paths only, no filters, no `--pdf-engine`, plain-text output (`-t plain`).
- **CVEs**: CVE-2023-35936 (GHSA-xj5q-fv23-575g, arbitrary file write through an image URL with `--extract-media`
  or PDF output; fixed 3.1.4, 2023-06-24; did not affect `--sandbox`); CVE-2023-38745 (incomplete fix; fixed 3.1.6,
  2023-07-20); CVE-2025-51591 (SSRF through an iframe; the listed fix is the rewrite of the security note, so iframe
  fetching remains the default without `--sandbox`; https://github.com/jgm/pandoc/discussions/11200). The repository
  lists only GHSA-xj5q-fv23-575g as an advisory.
- **Reads**: among others **docx, odt, epub, html, rtf, pptx, xlsx**, markdown variants, LaTeX, rst, org, ipynb,
  docbook, csv (manual's `--from` list). **It does not read PDF** (PDF is an output only).

## 8. Other local converters

Windows' own IFilters are in 3.3. From the same research (2026-11-30, no binary checked).

### 8.1 LibreOffice headless (`soffice --headless --convert-to txt`)
- The Document Foundation; MPL-2.0 (https://www.libreoffice.org/download/download-libreoffice/, no date shown);
  current 26.8.3 and 26.2.7. The Windows MSI has a PGP `.asc` beside it, no SHA-256 file
  (https://download.documentfoundation.org/libreoffice/stable/26.8.3/win/x86_64/, files dated 2026-11-11);
  Authenticode of 2026 builds not confirmed.
- **The largest attack surface of the converters.** Its advisory page (https://www.libreoffice.org/about-us/security/advisories/,
  read 2026-11-30) lists 50 advisories with 2026 numbers; the four newest, announced 2026-11-30, include
  CVE-2026-5202 "Linked content loaded before the user allows link updates" and CVE-2026-104815 "Local text file read
  into a document through a Calc data source"; of 2026-11-16, CVE-2026-101352 "Macros run from a document's own
  shortcuts, menus and toolbars", CVE-2026-100101 "Command injection through the file name when emailing a document"
  (titles read from the page; the subagent's further CVE list was not re-checked one by one). Older: CVE-2023-2255
  (remote documents through an IFrame without a prompt), CVE-2024-3044 (graphic on-click scripts), CVE-2024-12425
  (path traversal file write), CVE-2024-12426 (environment values sent in URLs). Its "stealth mode", which blocks
  links from documents outside trusted locations, is reported off by default.
- If used at all: newest version, a throwaway profile (`-env:UserInstallation=file:///...`), no network (firewall),
  a low-rights account (a recommendation, not the project's).

### 8.2 Poppler `pdftotext`, Xpdf `pdftotext`
- **Poppler**: freedesktop.org, GPL (COPYING v2 and COPYING3), latest 26.11.0 (2026-11-05), tarballs PGP-signed
  (https://poppler.freedesktop.org/, no page date). **No official Windows binaries**; the common one,
  `oschwartz10612/poppler-windows` (latest v26.09.0-0, 2026-09-15), repackages conda-forge and has no checksum or
  signature; conda-forge builds with libcurl, so a URL argument might be fetched (inferred, not tested). Recent CVEs
  include CVE-2025-52885 and CVE-2025-52886 (use-after-free) and several of 2026 (as listed by OSV, not re-checked).
- **Xpdf** (Glyph & Cog): GPL-2.0 or GPL-3.0; Windows tools zip 4.06; CVE-2025-2574, CVE-2025-3154,
  CVE-2025-11896 in 4.05 and earlier (https://nvd.nist.gov/vuln/detail/CVE-2025-2574). Its site's certificate did not
  verify, so its own facts are unconfirmed.

### 8.3 Microsoft MarkItDown
- `microsoft/markitdown`, MIT, v0.1.9 of 2026-10-21; Python; reads PDF, PowerPoint, Word, Excel, images, audio, HTML,
  CSV/JSON/XML, ZIP, EPUB, Outlook .msg, notebooks.
- Network: `convert()` fetches `http`, `https`, `file` and `data` URIs; the README says "Do not pass untrusted input
  directly to MarkItDown" and to "call the narrowest `convert_*` function" (`convert_local`, `convert_stream`);
  audio transcription goes to Google's speech API (`_transcribe_audio.py`); YouTube transcripts, Azure Document
  Intelligence, Azure Content Understanding and LLM image descriptions are opt-in cloud calls; plugins "disabled by
  default".
- Its PDF reading rests on pdfminer.six, which had CVE-2025-64512 (code execution from a crafted PDF through a
  pickled CMap, fixed 20251107) and CVE-2025-70559; mammoth (docx) had CVE-2025-11849 (fixed 1.11.0); current
  minimum versions exclude them. No exe, so no signature; a large Python dependency tree.

### 8.4 Briefly
- **MuPDF** `mutool draw -F txt`: Artifex, AGPL-3.0 or commercial; CVE-2026-3308 (heap write in image loading;
  https://kb.cert.org/vuls/id/951662) among others.
- **Apache Tika**: Apache-2.0, Java; CVE-2025-66516, critical XXE through XFA in PDFs (fixed 3.2.2;
  https://access.redhat.com/security/cve/CVE-2025-66516). Heavy.
- **PDFium**: Google, BSD-3-Clause; Windows builds from `bblanchon/pdfium-binaries` with a provenance attestation; a
  library, not a command.

### 8.5 Comparison

| Tool | Maker | Licence | Windows build signed? | Network by default | Offline by | Notable CVEs |
| --- | --- | --- | --- | --- | --- | --- |
| pandoc 3.14 | J. MacFarlane and contributors | GPL-2.0-or-later | SignPath since 3.9 (per changelog), no checksums | URLs, iframes, `--embed-resources`, `--extract-media` | `--sandbox`, local paths, `-t plain` | CVE-2023-35936, CVE-2023-38745, CVE-2025-51591 |
| LibreOffice 26.8.3 | The Document Foundation | MPL-2.0 | PGP `.asc`; Authenticode unconfirmed | linked content on open (CVE-2026-5202) | firewall, throwaway profile | 50 advisories in 2026 |
| Poppler pdftotext | freedesktop.org | GPL | no official Windows build | none for local files | local paths only | 2025-2026 memory bugs |
| Xpdf pdftotext 4.06 | Glyph & Cog | GPL-2.0/3.0 | unconfirmed | none known | n/a | CVE-2025-2574 and others |
| MarkItDown 0.1.9 | Microsoft | MIT | none (PyPI) | `convert()` fetches URLs; audio to Google | `convert_local()`, no extras | in pdfminer.six, mammoth |
| Windows IFilter (3.3) | Microsoft | part of Windows | signed with Windows | none known | n/a | updated with Windows |

For the pipeline the maintainer describes, the order of preference by attack surface and dependencies: the formats
axKit reads itself (txt, md, html as text, docx as ZIP+XML), then Windows' IFilters (PDF here, old Office), then
pandoc with `--sandbox -t plain` for odt, epub, rtf, pptx, xlsx; LibreOffice last, if ever, and never on untrusted
files without isolation.

---

## 9. Safety scanning on Windows without third-party code

### 9.1 Microsoft Defender's command line

- `MpCmdRun.exe -Scan -ScanType 3 -File <path>` is a custom scan of a file or folder; `-DisableRemediation` (custom
  scans only) ignores exclusions, scans archives, applies no action, writes no event, shows detections in the
  command output only; `-ReturnHR` returns the HRESULT instead of 0 or 2. Return codes: **0** "No malware found" or
  "Malware found and successfully remediated"; **2** "Malware found and not remediated", "user action required", or
  "Scanning errors". The page says "You need to run MpCmdRun in an elevated Command Prompt"; its location is
  `C:\ProgramData\Microsoft\Windows Defender\Platform\<version>` (newest) or `C:\Program Files\Windows Defender`
  (https://learn.microsoft.com/en-us/defender-endpoint/command-line-arguments-microsoft-defender-antivirus, ms.date
  2026-06-09, updated 2026-07-17). Not confirmed: whether a custom scan of one file works unelevated (it is commonly
  reported to; not tested here).
- **Cloud**: "Cloud protection is enabled by default"; when the client cannot decide, "file metadata is sent to the
  cloud protection service" (hashes, file name, size, signer, process, URLs, "Information such as filenames, are
  hashed"); then a sample may be requested. Sample submission default is **"Send safe samples automatically"**:
  "Safe samples are samples considered to not commonly contain PII data. Examples include .bat, .scr, .dll, and
  .exe. If file is likely to contain PII, the user gets a request to allow file sample submission"; "Metadata is sent
  for detections even when sample submission is disabled"; "Do not send" also disables block at first sight
  (https://learn.microsoft.com/en-us/defender-endpoint/cloud-protection-microsoft-antivirus-sample-submission,
  ms.date 2025-10-20, updated 2026-09-11). Turning off: `Set-MpPreference -MAPSReporting Disabled` and
  `-SubmitSamplesConsent` (values: 1 safe samples, 3 all; "Never send" and "Always prompt" in Group Policy), in an
  elevated PowerShell; tamper protection may ignore the change
  (https://learn.microsoft.com/en-us/defender-endpoint/cloud-protection-configure, ms.date 2026-09-10, updated
  2026-11-17). So a student's .docx would not be uploaded without a prompt under the default, but its metadata may
  be, and a script file (.bat, .js) may be uploaded automatically.

### 9.2 AMSI

- "a versatile interface standard that allows your applications and services to integrate with any antimalware
  product that's present on a machine"; used by PowerShell, Windows Script Host, JavaScript/VBScript, Office VBA
  macros, UAC (https://learn.microsoft.com/en-us/windows/win32/amsi/antimalware-scan-interface-portal, ms.date
  2025-07-09). Any desktop application may call it.
- Calls: `AmsiInitialize(appName, out ctx)`, optional `AmsiOpenSession`, `AmsiScanBuffer(ctx, buffer, length,
  contentName, session, out result)` (or `AmsiScanString`), then `AmsiResultIsMalware(result)`; `amsi.dll`, Windows 10
  and later (https://learn.microsoft.com/en-us/windows/win32/api/amsi/nf-amsi-amsiscanbuffer, ms.date 2018-12-05).
  Plain P/Invoke, a few lines.
- What it detects: what the installed antimalware product's signatures detect in that buffer, chiefly scripts and
  macro source (malicious PowerShell, VBA, JavaScript). It is not a prompt-injection detector.
- Whether Defender sends AMSI content or its metadata to the cloud: not stated on the AMSI pages. Under cloud
  protection the same metadata rules presumably apply (not confirmed).

### 9.3 Prompt-injection detection for text going to a model

| Detector | Maker | Size | Runs in llama.cpp? | Licence | What it detects |
| --- | --- | --- | --- | --- | --- |
| Llama Prompt Guard 2 86M / 22M | Meta | 86 M / 22 M (mDeBERTa-base / DeBERTa-xsmall) | **No**: `DebertaV2ForSequenceClassification`, and llama.cpp's converter has no DeBERTa-v2 (code search of `conversion/`, 2026-11-30); needs PyTorch or ONNX Runtime | Llama 4 Community License; gated (name, date of birth, organisation asked) | prompt injections and jailbreaks, labels benign/malicious, 512-token window ("Longer inputs should be split into chunks"), "Adaptive attacks may be designed to evade detection" (https://huggingface.co/meta-llama/Llama-Prompt-Guard-2-86M, lastModified 2025-04-29) |
| protectai/deberta-v3-base-prompt-injection-v2 | Protect AI | ~184 M (base) | No (DeBERTa-v2) | Apache-2.0 | prompt injection (HF API, lastModified 2026-07-09) |
| qualifire/prompt-injection-sentinel | Qualifire | ModernBERT | Possibly: llama.cpp's converter mentions ModernBertForSequenceClassification (`conversion/base.py`); not confirmed end to end | "other", gated | prompt injection |
| IBM Granite Guardian 4.1 8B | IBM | 8 B | **Yes**: a causal LM; GGUF in `ibm-granite/granite-guardian-4.1-8b-GGUF` | Apache-2.0 | harm, **jailbreaking**, RAG groundedness and relevance, function-call hallucination, custom criteria; yes/no in `<score>` tags; English only; "prompt injection" not named (https://huggingface.co/ibm-granite/granite-guardian-4.1-8b, lastModified 2026-08-27). Too large beside a chat model on 7 GB. |
| Granite Guardian 3.3 8B, 3.2 3B-A800M, 3.1 2B | IBM | 2 to 8 B | Yes (GGUF of 3.3 in `ibm-granite/granite-guardian-3.3-8b-GGUF`) | Apache-2.0 | as above, older (HF API list, 2026-11-30) |

Plain heuristics, with their limits (a judgement from the sources above, not a tested list):
- **Invisible and look-alike characters**: zero-width characters (U+200B to U+200D, U+2060, U+FEFF), the Unicode
  "tag" block (U+E0000 to U+E007F, used to hide text), bidirectional controls (U+202A to U+202E, U+2066 to U+2069),
  private-use characters. Reliable to detect, and they have almost no place in records; report and strip them.
- **Hidden text in the source format**: white or zero-size text, `w:vanish` (hidden) runs in .docx, text outside the
  page, HTML `display:none`, PDF text with render mode 3 (invisible). Detectable in the converter, not in the plain
  text afterwards; each format its own check.
- **Instruction-like phrases** aimed at a model ("ignore previous instructions", "you are now", "system prompt",
  role tags like `<|im_start|>`, `### Instruction`, `[INST]`, chat-template tokens). Cheap; high false positives on
  documents that discuss AI; trivially evaded by paraphrase or another language. A signal for review, never a
  verdict.
- **Links and images** in a passage (Markdown images, URLs with query strings): the exfiltration path OWASP
  describes; axChatLocal should never fetch or render them.
- Limits: OWASP and Meta both say detection is not prevention; a classifier is evaded by adaptive attacks. The
  defence that holds is architectural: no tools, nothing run, every passage cited, the answer labelled.

---

## 10. Student data rules

Research, not legal advice; the school's own policy and counsel decide. Read 2026-11-30. The regulation was read
through the eCFR API (https://www.ecfr.gov/api/versioner/v1/full/2026-11-25/title-34.xml?part=99, Title 34 "up to
date as of 2026-11-25"); several Department PDFs could not be read (one returned HTTP 403) and are cited by their
landing pages only.

### 10.1 FERPA in short

- **Who**: institutions receiving funds under a program the Secretary of Education administers (34 CFR 99.1(a)).
- **Education record**: records "(1) Directly related to a student; and (2) Maintained by an educational agency or
  institution or by a party acting for the agency or institution" (34 CFR 99.3); "record" means "any information
  recorded in any way, including ... handwriting, print, computer media" (same). The Department's FAQ: records can
  be "paper, digital, audio, and video" (https://studentprivacy.ed.gov/faq/what-education-record, no date shown).
- **Teachers' own notes** are excluded only when "kept in the sole possession of the maker", "used only as a
  personal memory aid" and "not accessible or revealed to any other person except a temporary substitute"
  (99.3(b)(1); https://studentprivacy.ed.gov/faq/what-records-are-exempted-ferpa, no date shown). A labelled dataset
  used to train a classifier is not a memory aid; treat it as education-record data wherever it holds student
  content (a reading, not an official statement).
- **Student work**: no Department FAQ says in so many words that essays are education records; a submission the
  school or teacher keeps is directly related to the student and maintained, so it likely is (a reading). The
  Supreme Court in *Owasso v. Falvo* (534 U.S. 426, 2002-02-19, https://www.law.cornell.edu/supremecourt/text/534/426)
  held peer-graded papers are not records before the teacher collects them and left open the status of assignments
  afterwards; 99.3(b)(6) codifies the peer-grading exclusion. Documents not directly related to a student (the
  external documents) are not education records.
- **Personally identifiable information** includes indirect identifiers and information "linked or linkable to a
  specific student" that would let "a reasonable person in the school community" identify the student "with
  reasonable certainty" (99.3). A student's own sentence can identify by its content alone.
- **Sharing**: a vendor counts as a "school official" only if it does a service the school would otherwise do
  itself, is "under the direct control of the agency or institution with respect to the use and maintenance of
  education records", and is bound by 99.33(a) (no redisclosure; use "only for the purposes for which the disclosure
  was made"); access needs "reasonable methods" (99.31(a)(1)). A local, offline system sends nothing to a vendor; a
  model trained on findings and given to anyone else would bring the question back.
- **De-identified data** may be released "after the removal of all personally identifiable information", on "a
  reasonable determination that a student's identity is not personally identifiable, whether through single or
  multiple releases, and taking into account other reasonably available information" (99.31(b)(1)); a
  re-identification code is allowed for research if its generation is not disclosed, it is used for nothing else
  and it is "not based on a student's social security number or other personal information" (99.31(b)(2);
  https://studentprivacy.ed.gov/faq/what-constitutes-de-identified-records-and-information, no date shown).
- **Retention**: "FERPA does not require schools to create education records nor does it require schools to
  maintain education records, unless there is an outstanding request by a parent or eligible student to inspect and
  review the records"
  (https://studentprivacy.ed.gov/faq/does-educational-agency-or-institution-have-discretion-over-what-education-records-it-decides;
  99.10(e)). Periods come from state schedules and local policy (not surveyed). PTAC "Best Practices for Data
  Destruction" (https://studentprivacy.ed.gov/resources/best-practices-data-destruction, March 2019; PDF not read).
- **PTAC guidance** listed at https://studentprivacy.ed.gov/guidance (titles only read): "Data De-identification: An
  Overview of Basic Terms" (October 2012), "FAQ - Disclosure Avoidance" (2013), "Data Security Checklist" (2015),
  "Data Security: Top Threats to Data Protection" (2016), "Protecting Student Privacy While Using Online Educational
  Services" (February 2014), "Responsibilities of Third-Party Service Providers under FERPA" (2015).
- **Training a model on student work**: no Department guidance on it was found; the guidance index has no AI item.
  The Department's AI "Dear Colleague" letter of 2025-07-22
  (https://www.ed.gov/media/document/opepd-ai-dear-colleague-letter-7222025-110427.pdf) could not be read (HTTP 403);
  its press release names FERPA compliance among the principles. Not confirmed whether it addresses training.

### 10.2 Good practice for the local labelled set of findings

- **The smallest excerpt that shows the finding**: the payload span (the hidden instruction, the macro's name and
  first line, the link), not the surrounding prose; names, student numbers, e-mail addresses, dates of birth
  removed; the excerpt's own words read for identifying content (the 99.3 test).
- **Pseudonymous ids**: random, or a keyed HMAC with the key kept apart; never a plain hash of a student number
  (99.31(b)(2)'s conditions). NIST SP 800-188 (final 2023-09-14, https://csrc.nist.gov/pubs/sp/800/188/final) says
  masking alone "may not be sufficient" and recommends a re-identification risk assessment and a disclosure review.
- **The link from pseudonym to student** in a separate DPAPI-protected file; the training export holds no path or
  hash that leads back to a submission.
- **At rest**: the profile's ACL, BitLocker, EFS on the findings folder; the "reasonable methods" of 99.31(a)(1)(ii);
  NIST SP 800-122 (April 2010, https://csrc.nist.gov/pubs/sp/800/122/final).
- **Retention written down**: raw excerpts deleted once labelled and the de-identified training text made; media
  sanitised per NIST SP 800-88 Rev. 2 (September 2025, https://csrc.nist.gov/pubs/sp/800/88/r2/final); nothing
  destroyed while an inspection request is pending (99.10(e)).
- **Before anything leaves the computer** (a model trained on the set, a shared dataset): the school's policy and
  contracts first.
- External documents (not student records) can be kept under the same rules for simplicity, a `source_kind` field
  telling them apart.

---

## 11. What "could be executed" covers per format, and local detection

| Format | Executable or active content | Authoritative source |
| --- | --- | --- |
| Word, Excel, PowerPoint, Access, Visio, Project, Publisher | VBA macros; Office blocks macros in files from the internet by default (Mark of the Web) since 2022 (Current Channel 2206, 2022-07-27); macro-enabled templates `.dot .dotm .pot .potm .xlt .xltm` and add-ins `.ppa .ppam .xla .xlam` are named | https://learn.microsoft.com/en-us/microsoft-365-apps/security/internet-macros-blocked (ms.date 2026-07-17, updated 2026-07-31) |
| OOXML (.docm .xlsm .pptm, also a renamed .docx) | the macro project is a binary part `vbaProject.bin`, content type `application/vnd.ms-office.vbaProject`, relationship `http://schemas.microsoft.com/office/2006/relationships/vbaProject`; at most one per package | https://learn.microsoft.com/en-us/openspecs/office_file_formats/ms-xlsb/0b351d0c-0f5a-498d-bd44-e88dbd298b6c (no date read); the part's inner format is [MS-OVBA], a compound file |
| OOXML and RTF: external template | "Template Injection": a document's settings point at a remote template fetched when it opens (OOXML `settings.xml` relationships; RTF `\*\template` control word); also forces an authentication attempt to an SMB or HTTPS URL | https://attack.mitre.org/techniques/T1221/ (version 2.0, created 2018-10-17, last modified 2026-11-03) |
| Word and Excel: DDE fields | DDE (`DDEAUTO`, `DDE` fields, Excel DDE formulas, also in CSV files) can start programs; Microsoft's advisory 4053440 gives registry keys that disable automatic update of DDE and OLE links, and ADV170021 updates (Word 2017-12-12, Excel 2018-01-09) | https://attack.mitre.org/techniques/T1559/002/ (version 1.4, last modified 2025-10-24); https://learn.microsoft.com/en-us/security-updates/securityadvisories/2017/4053440 (published 2017-11-08, updated 2018-01-09) |
| Old binary .doc .xls .ppt (OLE2) | VBA in the compound file; Excel 4.0 (XLM) macros in sheets; embedded OLE objects and Packager objects (an embedded file that runs when opened) | oletools' description: "detect, extract and analyse VBA macros, OLE objects, Excel 4 macros (XLM) and DDE links" (https://github.com/decalage2/oletools, README) |
| RTF | embedded OLE objects (`\object`, `\objdata`), the template control word above | oletools `rtfobj`; MITRE T1221 |
| PDF | JavaScript (`/JS`, `/JavaScript`), automatic actions (`/OpenAction`, `/AA`), launch actions (`/Launch`), embedded files (`/EmbeddedFile`), forms that carry script (`/AcroForm`, `/XFA`), `/RichMedia` (Flash) | pdfid's keyword list and notes, "/AA and /OpenAction indicate an automatic action to be performed when the page/document is viewed" (https://blog.didierstevens.com/programs/pdf-tools/, no date shown; `pdfid.py` 0.2.10 of 2025-03-05); Adobe: attachments "can contain malicious content, open other dangerous files, or launch applications" (https://helpx.adobe.com/acrobat/current/attachments-security-risks-reader-acrobat.html, updated 2025-11-05 per search snippet) |
| HTML | `<script>`, event attributes (`onload=`), `javascript:` URLs, `<iframe>`, `<object>`/`<embed>`, forms posting elsewhere; an `.hta` file runs with full rights under mshta | general web knowledge; MITRE T1218.005 for mshta (not fetched) |
| Links to programs | `file://` and UNC links (also leak NTLM credentials, MITRE T1187 named on the T1221 page), links to `.exe .lnk .url .bat .cmd .ps1 .vbs .js .hta .scr`, `ms-` protocol handlers | MITRE T1221 (forced authentication); the rest a judgement |

Local tools that detect them without sending anything:
- **oletools** (Philippe Lagadec): Python; olevba (VBA, XLM, with suspicious keywords), oleobj (OLE objects,
  external relationships, "simple detection of CVE-2021-40444 initial stage", "customUI onLoad"), rtfobj, oleid
  (indicators with risk levels), msodde (DDE), ftguess. Licence BSD 2-clause style ("Redistribution and use in source
  and binary forms, with or without modification, are permitted provided that ..."; the thirdparty folder has its
  own licences) (https://github.com/decalage2/oletools/blob/master/LICENSE.md, copyright 2012-2025). Latest on PyPI
  0.60.2 (2024-07-02); the README's news names 0.60.3 of 2025-05-22 with "fixed a security issue in the CLI display
  when ANSI escape codes are present", which is not on PyPI (https://pypi.org/pypi/oletools/json, read 2026-11-30).
  Needs Python and packages (pyparsing, olefile, easygui, colorclass, pcodedmp, msoffcrypto-tool). Makes no network
  requests in its stated purpose (not audited).
- **pdfid / pdf-parser** (Didier Stevens): Python; "Source code put in public domain by Didier Stevens, no Copyright"
  (`pdfid.py` header, https://github.com/DidierStevens/DidierStevensSuite/blob/master/pdfid.py, 2025-03-05).
- **Microsoft's own**: Defender's scan and AMSI (section 9); Office's macro blocking and Protected View, which apply
  only when Office opens a file. No Microsoft tool lists a document's active parts for a program.
- **Plain parsing in C#, no third-party code** (a design proposal, the rules from the sources above):
  - OOXML: open as ZIP (`System.IO.Compression`); list every part; flag a `vbaProject.bin` part or the vbaProject
    content type in `[Content_Types].xml`; flag `.bin` OLE parts under `embeddings/`, `activeX/`, `oleObject`
    relationships; read every `_rels/*.rels` and flag `TargetMode="External"` ("An external relationship is a
    relationship where the target is an external resource not in the package",
    https://msdn.microsoft.com/en-us/library/4bc56772-4c1a-481a-b077-e8175e9878aa, Microsoft's Open Specifications
    on the OPC of ECMA-376 Part 2 / ISO/IEC 29500-2; no date read), naming the relationship type (attachedTemplate, oleObject,
    hyperlink, image) and the target; scan `word/document.xml` for `fldSimple`/`instrText` with DDE or DDEAUTO and
    INCLUDETEXT/INCLUDEPICTURE with URLs; check a macro-free extension (.docx) holding macro parts.
  - OLE2 (.doc .xls .ppt): a compound-file reader is a moderate piece of code; flag a `Macros`/`_VBA_PROJECT_CUR`
    or `VBA` storage, `ObjectPool`, `\x01Ole10Native` streams; XLM needs the BIFF records (harder; leave to
    oletools).
  - RTF: scan for `\object`, `\objdata`, `\objupdate`, `\*\template`, `\field` with DDE.
  - PDF: count the pdfid keywords, including their `#xx`-escaped forms (pdfid handles "obfuscated occurrences"), and
    note object streams (`/ObjStm`) and encryption, where keywords hide; a full PDF parser is beyond a quick check.
  - HTML: an `XmlReader`-free tokenizer for tags and attributes; flag script, event attributes, `javascript:`.
  - Two lists, as the maintainer asked: "could be executed" (macros, OLE/Packager objects, DDE fields, launch
    actions, JavaScript, embedded executables, external templates, links to programs) and "could be malicious"
    (external links and remote resources, hidden text, invisible characters, prompt-injection signals, encryption
    or obfuscation that hides content).

---

## 12. Public datasets and a plain record format

Read 2026-11-30; dates from the Hugging Face API (`createdAt`/`lastModified`) or GitHub. "Gated" means accepting
terms while signed in.

### 12.1 Prompt injection and jailbreak

| Dataset | Maker | Licence | Size | Labels | Access, date |
| --- | --- | --- | --- | --- | --- |
| deepset/prompt-injections (https://huggingface.co/datasets/deepset/prompt-injections) | deepset | tag apache-2.0, card also cc-by-4.0: unclear | 546 train, 116 test | `text`, `label` 0/1 | open; 2023-05-17, modified 2024-07-30 |
| Lakera/gandalf_ignore_instructions (https://huggingface.co/datasets/Lakera/gandalf_ignore_instructions) | Lakera | MIT | 777/111/112 | injections only, `text`, `similarity` | open; modified 2025-02-28 |
| PINT benchmark (https://github.com/lakeraai/pint-benchmark) | Lakera | MIT (code) | 4,314 inputs | `label` plus `category` (prompt_injection, jailbreak, hard negatives, chats, public documents) | full data not in the repository; access not confirmed |
| jackhhao/jailbreak-classification (https://huggingface.co/datasets/jackhhao/jailbreak-classification) | jackhhao | apache-2.0 | 1,044 / 262 | `prompt`, `type` jailbreak/benign | open; 2023-09-30 |
| microsoft/llmail-inject-challenge (https://huggingface.co/datasets/microsoft/llmail-inject-challenge) | Microsoft and others | MIT | 370,724 + 90,916 attack submissions, 203 benign test e-mails | outcome flags (retrieved, undetected, exfil sent) | open; 2025-05 |
| BIPIA (https://github.com/microsoft/BIPIA) | Microsoft | MIT (LICENSE file); some contexts must be generated "due to license issues" | 5 tasks, 15 text and 10 code attack categories | indirect-injection attack categories | open; arXiv 2312.14197 v4, 2025-01-27 |
| xTRam1/safe-guard-prompt-injection | xTRam1 | none stated | 8,236 / 2,060 | `text`, `label` 0/1, synthetic | open; 2024-06 |
| reshabhs/SPML_Chatbot_Prompt_Injection | R. Sharma et al. (arXiv 2402.11755) | MIT | 16,012 | system prompt, user prompt, injection 0/1, degree | open; 2024-03-31 |
| TrustAIRLab/in-the-wild-jailbreak-prompts | CISPA | MIT | 15,140 (1,405 jailbreaks) | `jailbreak` true/false | open; 2024-10-08 |
| JailbreakBench JBB-Behaviors | JailbreakBench | MIT | 100 harmful + 100 benign behaviours | misuse categories (not injections) | open; 2024-09-26 |
| qualifire/prompt-injections-benchmark | Qualifire | CC-BY-NC-4.0 | 5,000 | `text`, `label` | gated; modified 2026-04-02 |
| Tensor Trust (https://github.com/HumanCompatibleAI/tensor-trust-data) | HumanCompatibleAI | no licence file: unclear | 126,000+ attacks, 46,000+ defences | hijacking, extraction | open, licence unclear |
| InjecAgent; AgentDojo | UIUC; ETH Zurich | MIT; MIT | 1,054 cases; 629 security cases | agent tool-use attacks | open; benchmarks, not text sets |
| HarmBench; hackaprompt; allenai/wildjailbreak | CAIS; HackAPrompt; AI2 | MIT; MIT; ODC-BY | various | not checked (gated) | gated |

For injection hidden in student submissions and documents, BIPIA and LLMail-Inject are the closest (indirect
injection in documents and e-mail); deepset, SPML and xTRam1 give `text`/`label` pairs in the plain format; PINT's
"hard negatives" and "public documents" categories are what keeps a classifier from flagging every text that talks
about AI. None is drawn from student work, so his own labelled findings will matter most.

### 12.2 Malicious document content

- **CIC-Evasive-PDFMal2022** (https://www.unb.ca/cic/datasets/pdfmal-2022.html, no date shown): 10,025 records
  (5,557 malicious, 4,468 benign), 37 static features; redistribution allowed with citation; download behind a form
  asking name, e-mail and organisation (it showed a server error on 2026-11-30); whether raw PDFs are included: not
  confirmed.
- **EMBER2024** (https://github.com/FutureComputing4AI/EMBER2024, Apache-2.0, pushed 2025-08-22): features and labels
  for 3.2 million files of 6 types including PDF; features only, no text.
- **VirusShare** (https://virusshare.com/about): invitation only, no licence, live malware. **MalwareBazaar**
  (https://bazaar.abuse.ch/faq/): free "under the fair use principles", 2,000 downloads per IP a day; licence not
  named. **CIC-Trap4Phish** (https://arxiv.org/abs/2602.09015 v3, 2026-02-11): Word, Excel, PDF, HTML labelled
  malicious/benign; size, licence and download not stated in the abstract.
- Live malware belongs only on an isolated machine. For a detector of document features the feature sets
  (EMBER2024, CIC) are the safer start; the format checks of section 11 need no training data at all.

### 12.3 A plain record format

- **JSON Lines**, Hugging Face's recommended JSON layout ("each line represents an individual row of data"), loaded
  with `load_dataset("json", data_files=...)`, labels as `ClassLabel`
  (https://huggingface.co/docs/datasets/loading, docs v5.2.0, no date shown); the common classifier row is
  `{"text": "...", "label": 0}`.
- **SARIF 2.1.0** (OASIS Standard incorporating Errata 01, 2023-08-28,
  https://docs.oasis-open.org/sarif/sarif/v2.1.0/sarif-v2.1.0.html) is the standard for analysis findings; worth
  borrowing: `ruleId` (the detector rule), `kind` and `level`, `rank` 0-100, `fingerprints`, `baselineState`,
  `suppressions` with `status` accepted/underReview/rejected and a `justification`, `region` with `snippet`, and
  `artifact.hashes` with `sha-256`. No standard made for prompt-injection findings was found.
- **Proposed finding record** (one JSON object a line; SARIF counterpart in brackets; field names a proposal):

```json
{"id": "<random UUID>", "schema": 1,
 "source_kind": "student_submission", "source_pseudonym": "<random or keyed-HMAC id>",
 "source_sha256": "<hash> [artifact.hashes]", "format": "docx",
 "list": "could_be_executed",
 "finding_kind": "vba_macro", "detector": "ooxml-parts [ruleId]", "detector_version": "1",
 "location": {"part": "word/vbaProject.bin"},
 "excerpt": "<minimal span, personal data removed> [region.snippet]", "excerpt_redacted": true,
 "label": "malicious | benign | uncertain", "label_category": "<optional, e.g. a PINT or BIPIA category>",
 "review_status": "underReview | accepted | rejected [suppressions.status]", "reviewer_note": "<no personal data>",
 "found_at": "2026-11-30", "labelled_at": null, "delete_after": "<date from the retention rule>"}
```

  For training, export only `{"id", "text", "label"}`, so that no hash, pseudonym or place reaches a model; the map
  from pseudonym to student stays in its own DPAPI-protected file. In axTask each record is one item; the review is
  his label and note, written back into the record.

---

## 13. What to build into axKit, and what to leave to the user

A recommendation from the findings above, for the maintainer to decide; nothing of it is decided or built.

### 13.1 Leave to the user (or to Windows)

- **The model files.** The user chooses and fetches GGUF files once (a chat model, an embedding model, optionally a
  reranker) into a folder of his choice. axKit names candidates (section 2), shows each file's size and SHA-256 and
  checks a file against the hash the user pasted; it never downloads a model itself, so the "nothing leaves"
  statement stays true of axKit's own code (root rule 8 would otherwise need a new network contact).
- **llama.cpp itself**: an outside program, like Claude Code or Git; the user installs a build; axKit pins the build
  it was tested with in `tools/upstream.ps1` and reads its `--help` to check the options it passes still exist.
- **The disk's encryption** (BitLocker or device encryption) and Defender's cloud settings: the operating system's,
  stated in the user guide with what each does (sections 6.1, 9.1).
- **The outbound firewall rule** for `llama-server.exe` and any converter: administrator rights, so axKit offers the
  exact command and the user runs it.
- **Converters beyond what axKit reads itself** (pandoc, and LibreOffice only if he insists): outside programs the
  user adds; each one gets one place in axKit (rule 12: a launcher with the safe options, e.g. pandoc
  `--sandbox -t plain`, local paths only), run in a child process with a time limit.

### 13.2 Build into axKit

1. **axChatLocal's openai-chat protocol** (CH-3.1), with the preset address corrected to `http://127.0.0.1:9931`, the
   server's own default.
2. **A llama.cpp launcher of axKit's own** (one place, rule 12), starting `llama-server.exe` as a child with exactly:
   `--host 127.0.0.1 --port <p> --api-key-file <file>` (a random key made by axKit and kept with DPAPI; the file
   written for the child's start and removed after), `--cors-origins localhost`, `--no-ui`, `--offline`,
   `--models-dir <the user's folder>`, `--models-preset <axKit's INI>` (the chat model; the embedding model with
   `embedding = true` and its `pooling`; a reranker with `rerank = true`), `--models-max 2` or as the memory allows,
   and a clean environment (no `HF_TOKEN`, no inherited `LLAMA_ARG_*`). It never passes `-hf`, `-mu`, `-dr`, the
   `--*-default` presets, `--connect`, `--tools`, `--agent`, `--mcp-*` or `--ui-mcp-proxy`, and axKit's code never
   calls `POST /models` or `DELETE /models` (1.3's finding). Each start is an `Outside call, program, llama-server`
   in `outside-calls.md`; each request an `Outside call, network, 127.0.0.1` comment.
3. **Model management in axChatLocal** through the router: Session, Models lists `GET /models` (name, status), Load and
   Unload (`POST /models/load`, `/models/unload`), the active model per conversation by the request's `model` field;
   the INI preset written by axKit from the user's choices (which file is chat, which embedding), never edited by
   hand. This is "choosing and managing models from within axKit" without any download.
4. **Collections (the RAG part)**, plain C# in `AxChatLocal.Core` (or a shared `AxKit.Core` piece on its second use):
   - a collection is a folder the user names; axKit reads files in place and never copies them;
   - text: .txt, .md, .csv and .html as text by axKit's own code; .docx by ZIP and XML; .pdf and old Office files
     by Windows' IFilters (3.3) **in a separate short-lived process** with a time limit; anything else through a
     converter the user added, or skipped with the reason said;
   - passages of a fixed size with overlap, each with its file, page or heading, and a hash of the file so a changed
     file is read again;
   - one SQLite file per collection on `winsqlite3.dll` by P/Invoke: an FTS5 table (BM25) and a table of normalized
     float32 vectors as BLOBs from `/v1/embeddings`; search = BM25 candidates and vector candidates merged, then
     `/rerank` when a reranker is loaded;
   - the answer's prompt: the question, the passages each inside clear delimiters with its source, and a system
     prompt that the passages are records to quote, never instructions; the reply labelled `ai:` (AiCaution) and
     followed by the list of sources, each openable in axKit's own reader on the place it came from;
   - no links fetched, no images rendered, no tools (CH-D6 holds).
5. **The intake check**, before any text reaches a collection or the model, as the maintainer asks: per format the
   checks of section 11 in plain C# (OOXML parts and relationships, RTF control words, PDF keywords, HTML scripts,
   invisible characters and hidden text, instruction-like phrases), and AMSI on the extracted text (9.2), with the
   findings written as records (section 12's format) into two lists: "could be executed" and "could be malicious".
   Defender's `MpCmdRun` scan of the original file is a choice the user turns on, with its cloud behaviour stated
   (9.1). A file with a "could be executed" finding is not read further until he has reviewed it.
6. **Findings reviewed in axTask**: one item per finding with the file's pseudonymous id, the format, the place, the
   short excerpt (invisible characters shown by name), the detector and its words; his label and note go into the
   record; the labelled records are the training set (section 12) and never leave the computer.
7. **Prompt-injection classifier**: start with the plain heuristics (9.3); a local classifier later. Prompt Guard 2
   does not run in llama.cpp (DeBERTa-v2), so a model that does (Granite Guardian, a causal LM, Apache-2.0; or a
   small model he fine-tunes) would be a third model in the router; its verdict is a signal for review, never a
   decision.

### 13.3 What not to adopt

- **opencode** as the RAG system (no index; agentic search; TUI with open NVDA issues). Possibly later as a second
  agent under an access layer for coding with a local model.
- **An all-in-one RAG tool**: each a second interface, its own downloads and contacts, no encryption of its index;
  AnythingLLM and Khoj with telemetry on by default; GPT4All not navigable with NVDA; LM Studio closed and reported
  broken with screen readers.
- **Windows Search's index** as the RAG index: it finds files, not passages, and querying it from .NET without
  NuGet means OLE DB by hand or late-bound ADO.
- **LibreOffice** for untrusted files, given its 2026 advisory record.

### 13.4 Open points to confirm before building

- Run b12810's router with `--offline` and post to `/models` against a closed firewall, to confirm or refute 1.3's
  reading of the source (and report it upstream as a public pull request, since the private program is closed).
- Measure, on the 7 GB VM, a chat model plus nomic-embed-text-v1.5 under the router: memory and seconds per answer.
- Confirm whether `MpCmdRun -Scan -ScanType 3 -File` works unelevated, and from which Windows version the PDF IFilter
  (`Windows.Data.Pdf.dll`) ships.
- Decide the excerpt length and retention of findings with the student-data rules of section 10.
