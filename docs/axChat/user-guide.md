# axChat user guide

axChat is a conversation with a language model, made for screen reader users: llama.cpp's server running on your own computer, or any server of the OpenAI-compatible chat API. You type a message, press Enter, and hear the reply a sentence at a time as the model writes it. The window is the one axClaude has, so its keys and its reading are the same.

**What the model writes is the model's.** Every reply stands under the label `ai:`. It is written by a language model, an AI: it can be wrong, and axKit has checked none of it. axChat runs nothing a reply holds: a command or code in a reply is text, and running it, or acting on what a reply says, is your own choice. Check what matters before you rely on it.

## Install

axChat is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axChat` and a console command `axChat`. Any axKit window starts one too: Alt+K, Access layers, axChat, or its key, which F1 lists.

axChat needs a chat server to talk to. For a model on your own computer, install llama.cpp's server (`llama-server.exe`, from the ggml-org project) and a model file in the GGUF form, and start it, for example `llama-server.exe --host 127.0.0.1 -m <your model file>`; its default address is `http://127.0.0.1:9931` in the build axKit was tested with (b12810). Starting and choosing the server from axChat itself comes in a later version.

## Start

The window's title is "axChat", and the connection form opens over it:

- **Choose the kind of server**: llama.cpp server, or OpenAI-compatible server for any other server of that API.
- **Type the server's address**: llama.cpp's address is filled in; the last server that answered is filled in at the next start.
- **Type the server's key**, or leave it empty for a server without one. The field hides what you type. Once the server has accepted a key, axChat keeps it for your Windows account, and the field says so: leave it empty to use it.
- **Go** (Enter): axChat asks the server for its models. With one, it is taken; with several, a list of them stands in the message field's place: choose one with Enter. Then "Connected to llama.cpp server, model ..." and the focus is in the message field.

If the server does not answer, the form comes back titled "Not connected", saying why in the server's own words where it gave some: "The key was not accepted", "No chat API answered at this address", "The server did not answer within 10 seconds". Change what is needed and press Go again. Escape leaves the form; Session, Connect to opens it again.

Plain `http://` addresses are taken only for your computer and your local network (localhost, `127.0.0.1`, a private address such as `192.168.1.20`, a `.local` name). Any other server must have an `https://` address, so that nothing you send crosses the internet unencrypted.

## The conversation

- Type a message in the **message field** and press **Enter** (or Ctrl+Enter); Shift+Enter makes a new line. The message is sent with the whole conversation before it, since the servers remember nothing between requests, and the field empties.
- While the model reads your message the working music plays; the reply's sound comes with its first words. The reply arrives into the conversation as it is written, under `ai:`, and is spoken a sentence at a time; **Done** is said when it ends.
- **Ctrl+I** stops the reply at once: what came stays, with the line `stopped` under it, and "Stopped" is said.
- When the end is not the model's own, a line says so: "Cut off at the length limit", "The model refused", or "Failed:" and the server's words. A message that got no reply goes back into the empty field, to send again; when you have typed something else in the field meanwhile, that stays, and the message is written out at the end of the conversation instead. Either is said.
- **F8** says the model, how long the last reply took and its tokens, and the tokens of the conversation.
- **Escape** in the field sends nothing; it says which keys do.
- **Ctrl+N** starts a new conversation with the same server, after a question: the old one is kept nowhere. The new conversation starts with the caution about the model's replies, as the first one did.
- Session, Connect to another server's address while a conversation is going asks the same question first, so that your conversation is never sent to another server without your word: New conversation (Enter) connects there with an empty conversation; No (Escape) stays connected as before, the conversation kept.
- **Ctrl+S** (Session, Save conversation as text) saves the conversation as the window shows it. axChat keeps no conversation by itself: it lives in the window until you close it.

In the conversation (Alt+2, or Tab), the letters are axClaude's: **i** and **o** go to the next message and reply, **c** to the next reply's first line, **h** to the next heading (a reply's headings are headings), **p** to the next paragraph, **e** to the next error, **d** to the next line that ends a reply the model did not end, **s** to the next line of axChat's own; Shift with the letter goes back. **l** says the line number, **m** bookmarks the line, **Enter** quotes the line into the message field, **Escape** goes back to the field. Alt+1 is the message field and Alt+3 the latest reply.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Connect to; Exit (Alt+F4); Forget the kept key; New conversation (Ctrl+N); Save conversation as text (Ctrl+S).
- **Actions**: Say the details (F8); Send the message (Ctrl+Enter); Stop the reply (Ctrl+I).
- **Navigation**: Conversation (Alt+2); Find (Ctrl+F); Find next (F3); Find previous (Shift+F3); Latest response (Alt+3); Message field (Alt+1); Next bookmark (K in the conversation); Previous bookmark (Shift+K in the conversation).
- **Context**: Bookmark this line (Ctrl+K, or M in the conversation); Copy the selection (Ctrl+C in the conversation); Quote this line into the message (Enter in the conversation).
- **Options**: Check for updates at start; Edit app keys file; Keep a log of events; Open the sounds folder; Show the model's thinking; Speak replies; Developer (Open settings file); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Enter (Send: Enter in the message field); Tab (Switch between the view and the field); Escape (The guard: Escape sends nothing).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

Options, Speak replies turns the spoken replies off and on (on at first). Options, Show the model's thinking shows the thinking of a model that gives it apart, under `thinking:` (off at first). Options, Text sets the font and its size. axChat's settings file, `%APPDATA%\AxKit\axChat.json`, holds the last server's kind, address and model and these options, never a key and never a word of the conversation. Session, Forget the kept key removes the key kept for the server.

## Privacy

axChat sends nothing before you press Go, and nothing while the window is idle. It talks only to the address you typed: on Go, the server's list of models; for each message, the conversation so far. A server on your computer or local network is reached directly, never through a proxy; a server on the internet receives your words under its own terms. Your key goes only to that server and is kept for your Windows account alone, never in a settings file; a key the server refuses is forgotten. axChat's log holds numbers only, never a message, a reply, an address or a key.

Nothing of the conversation leaves the window by axKit's own means. AI tools such as Claude Code cannot see an axChat window or run its commands; AI help (Shift+F1) is not offered in it and says so; and a report (F4) from it carries its commands and the titles of its notices alone, never a message or a reply, as its form says when it opens. Help, About, Privacy says all of axKit's.

## Updates

Help, Check for updates.

## If something goes wrong

Options, Developer, Copy diagnostics copies what helps a bug report; it holds no address, key, message or reply.

## About

Help, About.

## Disclaimer

axChat comes with no warranty; see the licence in Help, About. The replies are a language model's and can be wrong.
