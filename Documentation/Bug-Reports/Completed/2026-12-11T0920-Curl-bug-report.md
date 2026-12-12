# Curl bug report, 2026-12-11 09:20

Found while writing the book's batch-18 agent recipes (ADR-0023). Build: curl-mcp from nuget.org, Surly.Curl.Mcp 0.4.0-preview.17 (Curl 3e981616e1), win-x64. Re-run on 2026-12-11 before this report was written. Not filed before; the earlier reports of this batch are 2026-12-10T2315 (BL-6716 to BL-6718) and 2026-12-11T0530 (BL-6724).

| # | Area | Finding | Severity |
|---|---|---|---|
| 1 | curl-mcp, `curl` tool | `--npipe` is refused as `PathRefused`, "outside CURL_MCP_ROOT": the pipe name is checked as a file path, so no named pipe can ever be used through curl-mcp | Normal: `--npipe` cannot be used by an agent |

## 1. curl-mcp checks `--npipe`'s value as a file path

A named pipe (`\\.\pipe\<name>`) is not a file and never lies inside `CURL_MCP_ROOT`, so the root check refuses every `--npipe` value before curl runs. Setting `CURL_MCP_ROOT=\\.\pipe\` instead makes the host fail with "An error occurred invoking 'curl'.". The `transfer` tool has no field for a pipe.

Repro, with the pinned curl as the MCP client (any MCP client does the same):

```
export CURL_MCP_ROOT="$PWD"
curl -s "mcp+stdio://localhost/<path to Curl.Mcp.exe>" \
  -d '{"name":"curl","arguments":{"args":["-sS","--npipe","\\\\.\\pipe\\surly-probe","http://localhost/hello.txt"]}}'
curl -sS --npipe '\\.\pipe\surly-probe' http://localhost/hello.txt; echo "exit $?"
```

Observed:

```
{"exitCode":null, ..., "failure":{"kind":"PathRefused","text":"Refused --npipe: --npipe '\\\\.\\pipe\\surly-probe' resolves to '\\\\.\\pipe\\surly-probe', which is outside CURL_MCP_ROOT (...)."}, "isError":true, ...}
curl: (7) Failed to connect to the named pipe \\.\pipe\surly-probe: The named pipe was not found
exit 7
```

Expected: the `curl` tool passes `--npipe` to curl as the command line does (exit 7 here, since no pipe is listening, and a transfer when one is). `--npipe` names a pipe, not a file to read or write, so it should not go through the CURL_MCP_ROOT path check; `--unix-socket` and `--abstract-unix-socket` may need the same look.

Book task that waits on this: `npipe-fetch-over-a-named-pipe-from-an-agent` (task 0471), parked until a curl-mcp release has it.

## Filed

2026-12-11, by the Curl session: item 1 as BL-6729, being worked. Curl will not simply pass pipe names through, since a local pipe or socket can reach privileged services (the Docker engine's pipe, for one): an ADR will set one rule for `--npipe`, `--unix-socket` and `--abstract-unix-socket`, likely refused by default and allowed when named in an opt-in environment variable, with a clear refusal for a bad CURL_MCP_ROOT. It goes in the preview after v0.4.0-preview.18. The npipe agent recipe (0471) will then show the opt-in.
