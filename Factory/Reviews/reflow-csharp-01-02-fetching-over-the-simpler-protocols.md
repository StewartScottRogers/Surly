<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-01-02-fetching-over-the-simpler-protocols

Verdict: accept with fixes

I read all 18 rewritten programs against the human-readable-csharp skill and against the code they replaced. No program changes what it prints or the code it exits with. `verify.py` gives `verified` for all 18 keys (pins p28: Surl v0.1.16, Curl v0.4.0-preview.13, win-x64), with the reviewer's fixes in place. The diff touches no `#:package` line, no Surl or Curl API name, and no MSTest code. Its only new `using` is `System.Diagnostics`, which replaces the fully qualified `System.Diagnostics.Stopwatch`. Each `recipe.adoc` names only API types, tool names and protocol words, never a program-local helper, so the renames leave the prose correct. Where the prose describes behaviour, such as `after_exchange_id` being "the last it saw", it still holds.

## Fixes made by the reviewer

1. dict-match-words-by-prefix-in-csharp, `program.cs`: renamed `CreateGlossaryServer` to `CreateGlossaryOptions`. The method returns `SurlServerOptions`, and `SurlServer.StartAsync` starts the server, so the old name described the wrong thing.
2. ws-list-a-folder-over-websocket-in-csharp, `list-folder.cs`: renamed the local `listing` to `firstMessage`. For the `hello.txt` case the first message is the file itself (`Binary, hello from surl`), not a listing.
3. ws-receive-a-large-file-in-frames-from-an-agent, `program.cs`: in the comment on `ReadSettledRecordAsync`, changed "holds more than enough exchanges" to "holds every exchange". The check is `>= minimumExchangeCount`, which is the old `> files.Count`.

## Findings that need no change

4. tftp-choose-a-block-size-in-csharp, `block-size.cs`: `FetchAndCompareAsync` now disposes the `CurlClient` before `WaitForEveryExchangeToEndAsync` runs. Before, the client lived until the program ended. That matches the comment ("a moment after the client has gone"), and output is unchanged and verified. The change is noted because object lifetime moved.
5. gopher-walk-menus-into-subfolders-from-an-agent and gopher-walk-menus-into-subfolders-in-csharp, `program.cs`: in `WalkToFirstFileAsync`, a deepest menu with no file entry now throws `InvalidOperationException("The deepest menu lists no file.")` where it used to throw LINQ's `First()` exception. No case reaches this path, and the exception type is the same.
6. ftp-choose-passive-or-active-mode-in-csharp, `choose-mode.cs`: `FetchFileAsync` disposes the body and then the client before the exchange wait, as the old nested `await using` block did. The ordering is correct.
7. The from-an-agent programs that read a newest exchange (`ftp-choose-how-curl-walks-folders-from-an-agent`, `ftp-choose-passive-or-active-mode-from-an-agent`) moved their state (`lastExchangeId`) into a small sealed class (`FolderWalk`, `ModeFetcher`). The polling loops (`for` with `await Task.Delay` as the step, turned into `while` with the delay last) keep the same order of checks and the same 10 s bound. The same is true of every `WaitForEveryExchangeToEndAsync`.
8. Skill conformance: names are domain words, booleans read as questions (`isSettled`, `hasEveryExchangeEnded`, `shouldShowClientCwd`), `var` appears only beside a visible `new`, guard clauses replace the old `if`/`else` pairs, and dense one-liners (the TFTP `Describe` switch, the WebSocket frame `foreach`) are now named steps. Two small points are left as they are: `if (!firstMatch.Success)` in both dict programs could be a pattern, and `isRootOnly` in ws-list-a-folder-over-websocket-in-csharp could be named for what it selects. Neither hurts reading.
