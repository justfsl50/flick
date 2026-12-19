# AI apps and editors

Hold right and drag. For app scrolling, hold right, tap left once and scroll with the default Windows first setting. Desktop profiles follow the foreground process. Web apps use the browser profile and terminal agents use the terminal profile. Flick does not inspect prompts or type commands into a shell.

| Windows desktop app | Up | Lower right | App scroll |
| --- | --- | --- | --- |
| Cursor | New file | Agent panel (Ctrl+I) | Editors |
| VS Code and Insiders | New file | Chat (Ctrl+Alt+I) | Editors |
| Windsurf | New file | Cascade (Ctrl+L) | Editors |
| Kiro IDE | New file | Chat (Ctrl+L) | Editors |
| Antigravity app | New conversation | Focus prompt (Ctrl+L) | Conversations |
| Antigravity IDE | New file | Focus prompt (Ctrl+L) | Editors |
| ChatGPT and Codex | New chat | Sidebar (Ctrl+B) | Chats or tabs |
| Claude Desktop | New chat | Sidebar (Ctrl+B) | Chats |

The lower-right editor gesture replaces F11 on unchanged profiles. Edited profiles retain their previous bindings. A shortcut may depend on focus, layout or extensions. With selected text, some editors can attach that selection to a prompt. No preset sends the prompt, accepts edits or approves a tool call. The chat apps leave Down off to avoid closing the window.

## Sources and scope

- [OpenAI desktop commands](https://learn.chatgpt.com/docs/reference/commands) cover chat navigation, commands and sidebar. ChatGPT and Codex already had separate desktop profiles in 1.9.
- [Antigravity app shortcuts](https://antigravity.google/docs/cheatsheet/) cover conversations and prompt focus. The separate Antigravity IDE and Kiro IDE use VS Code-style editor defaults, which can differ by version. See [Kiro chat](https://kiro.dev/docs/ide/chat/).
- [Cursor shortcut reference](https://cursor.com/docs/configuration/kbd), [VS Code Chat](https://code.visualstudio.com/docs/agents/run/chat-view) and [Cascade](https://docs.windsurf.com/windsurf/cascade/cascade) depend on the installed editor and keymap. An agent-only window can interpret New differently.
- [Claude Desktop shortcut reference](https://www.gianlu.it/formazione/interfaccia-claude-web-desktop-eng.html) is a community reference. Check your installed version if shortcuts differ.

## Experimental helpers

macOS includes New for Claude, ChatGPT, Codex and Antigravity, conversation switching for ChatGPT, Codex and Antigravity, and app-specific Find actions. Linux X11 adds Antigravity conversation navigation with side buttons and selected New and Find actions in compatible editors. Ctrl+wheel cannot send Alt-only navigation. Wayland requires compositor bindings. Neither helper includes the Windows compass.
