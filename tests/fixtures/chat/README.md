# axChat's recordings

What a real chat server answered, byte for byte (docs/axChat/SPEC.md CH-9.1; root CLAUDE.md rule 12: each protocol is
tested from recordings, never from its documentation alone). One folder per protocol; the files of one recording:

- `<name>.http`: the answer's bytes as the server sent them: the status line, the headers, the chunked framing and
  the stream's lines. Never normalised (`.gitattributes`: `*.http -text`); never edited by hand.
- `<name>.http.chunks.txt`: one line per read, `offset length elapsedMs`, the elapsed time from the request's end
  (the format of the console recordings, `tests/Shared/Fixtures.Chunks`): the tests feed the stream in these pieces,
  and the window scripts' stand-in plays it in this timing.
- `<name>.http.request.txt`: the request the recorder sent; a key is written `<key>`, never itself.

Recorded with `tools/ChatRecord`, which connects to 127.0.0.1 alone, from llama.cpp's `llama-server.exe` build b12810
(`b12810-ca123ba76`), started with `--host 127.0.0.1 --port 9951 -m qwen2.5-0.5b-instruct-q4_k_m.gguf --api-key
fixture-key-not-secret --no-ui --offline -c 2048 -np 1 -t 2` on 2026-11-30, and stopped after the last one. The key is
a test key that protects nothing. The prompts are neutral; the answers are the model's (Qwen2.5 0.5B Instruct,
Apache-2.0) and the model's id in them is the path of its file in `C:\Temp`, nothing of the user's. Read every file
before committing it.

## openai-chat (llama.cpp server b12810)

| Recording | Request | Shows |
| :-- | :-- | :-- |
| `models.http` | GET `/v1/models` with the key | 200, the model list: `data[0].id` is the model file's path; llama.cpp adds an Ollama-like `models` member. One read. |
| `models-no-key.http` | GET `/v1/models` without a key | 401 `{"error":{"message":"Invalid API Key","type":"authentication_error","code":401}}`: the model list is behind the key too. |
| `wrong-key.http` | POST `/v1/chat/completions` with a wrong key | 401, the same words. |
| `loading.http` | POST `/v1/chat/completions` the moment the port opened | 503 `{"error":{"message":"Loading model","type":"unavailable_error","code":503}}`: the server's answer while no model is loaded yet. |
| `bad-request.http` | POST with `messages` a string | 400 `invalid_request_error`, "Expected 'messages' to be an array". |
| `not-found.http` | GET `/v1/nothing-here` | 404 `not_found_error`, "File Not Found": what a wrong address's path gives. |
| `too-long.http` | POST with a message of 6029 tokens | 400 `exceed_context_size_error` with `n_prompt_tokens` and `n_ctx`: the conversation longer than the model takes (CH-5.2). |
| `reply-short.http` | a one-sentence question, `stream: true`, `stream_options.include_usage` | 200 `text/event-stream`, chunked: a first delta with the role and `content: null`, a delta per token, `finish_reason: "stop"` with an empty delta, a chunk with `choices: []`, `usage` and `timings`, then `data: [DONE]`. 19 reads in 843 ms. |
| `reply-lines.http` | a Markdown heading, a list and a sentence | The same shape over 8.4 s and 210 reads: headings, list items and line breaks inside the deltas (`\n`), a line split across reads. |
| `reply-turns.http` | a conversation of two turns resent with a third message | The model answers from the turns before it (CH-5.1). |
| `reply-length.http` | `max_tokens: 8` | `finish_reason: "length"`: cut off at the length limit (CH-4.6). |
| `reply-stopped.http` | a long count, the connection closed 600 ms after the first byte | The stream as far as it came, ending inside a chunk with no `[DONE]`: what a stopped reply leaves (CH-4.5). |

Not recorded: `delta.reasoning_content` (Qwen2.5 has no thinking; the tests give one line of the documented shape and
say so), and a tool call (CH-D6).
