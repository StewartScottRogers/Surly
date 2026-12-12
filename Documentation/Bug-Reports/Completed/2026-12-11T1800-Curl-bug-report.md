# Curl bug report, 2026-12-11 18:00

Found while revising the book's `ws-repl-try-a-websocket-server-by-hand-from-an-agent` against **curl-mcp 0.4.0-preview.19** from nuget.org (Curl 9ed47f879c), win-x64; preview.17 does the same. It breaks the recipe on Linux, macOS and Windows in the book's CI. Earlier reports this batch: 2026-12-10T2315, 2026-12-11T0530, 2026-12-11T0920, 2026-12-11T1720.

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | curl-mcp, `curl` tool, `--ws-repl` | The REPL ignores the tool's `stdin`: it reads the host process's own standard input (the MCP transport), so it never sends a message and the call times out | High: `--ws-repl` cannot be used by an agent |

## 1. `--ws-repl` reads the MCP host's stdin, not the tool's

The `curl` tool's description says `stdin` is what curl reads, and `-d @-` does read it. But the WebSocket REPL reads a static `Console.OpenStandardInput()` (source `Curl.Extension.WebSocketRepl`, `WebSocketReplExtension.cs:20` at 9ed47f879c), which in curl-mcp is the MCP transport. That never ends, so the REPL waits until `-m` runs out, after the upgrade, without sending a frame, not even the close.

Repro:

```
surl --ws-echo ws://127.0.0.1:18765/ &
curl -s "mcp+stdio://localhost/<path to Curl.Mcp.exe>" \
  -d '{"name":"curl","arguments":{"args":["-sS","-m","5","--ws-repl","ws://127.0.0.1:18765/chat"],"stdin":"hello\n"}}'
printf 'hello\n' | curl -sS -m 5 --ws-repl ws://127.0.0.1:18765/chat; echo "exit $?"
```

Observed: the tool gives `exitCode` 28, "Connection timed out after 5005 milliseconds", empty `standardOutput`; surl's exchanges show the upgrade and no frames. The console prints `hello` and exits 0.

Expected: the REPL reads the same input the other options do, the tool's `stdin` in curl-mcp (and the process's stdin on the command line), and ends the session at its end, as the console does.

Book task that waits on this: 0528 (`revise-ws-repl-try-a-websocket-server-by-hand-from-an-agent-timeout`). The recipe now claims only what the tool does today (the upgrade, exit 28, no frames); its six reply cases come back when a curl-mcp release reads `stdin`.

## Filed

2026-12-11, by the Curl session: item 1 as BL-6735 (High), being worked. Extensions will get the transfer's own stdin through the extension contracts, so `--ws-repl` reads the `curl` tool's `stdin` in curl-mcp and the process's stdin on the command line. A sweep found no other extension reading the console's stdin. It goes in the next preview.
