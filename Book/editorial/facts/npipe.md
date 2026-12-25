<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# npipe facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, windows. Linux and macOS not run.

## Listen URLs and readiness
`surl --named-pipe <name>` with exactly one listen URL of a stream scheme; its host and port open nothing. Status line: `Listening on http://localhost:80/ over npipe:////./pipe/<name>`. Off Windows surl exits 45, so a console recipe cannot use `servers:` (verify counts an exited server as broken on Linux and macOS): start surl from a script in the case.

## Server options that matter
`<name>` is bare or `\\.\pipe\<name>`; `*` makes one up (`surl-` and 32 hexadecimal digits). Surl.Api: `NamedPipe`, `BoundNamedPipe`; surl-mcp: `--named-pipe` in `arguments`, `named_pipe` in the answer.

## Secure by default
Only the same Windows account on the same machine can open the pipe (Surl ADR-0217, not probed). A name that exists: 45. Two listen URLs, `tftp`, `/` in the name, `--unix-socket` too: 2.

## Client: curl
`--npipe \\.\pipe\<name>` (the prefix is required, backslashes only). No such pipe: 7. curl-mcp needs the pipe in `CURL_MCP_SOCKETS` (`\\.\pipe\surl-*`), else `PathRefused`; `transfer` has no field for it.

## Gotchas
- No quoting of `\\.\pipe\` survives cmd, sh and PowerShell alike: let a script write it.
- `https` over the pipe works (`--self-signed`, curl `-k`). `ftp` starts, but a transfer ends in curl 13: the data connection needs a port.
- The recorded client is `npipe:<name>`.

## Recipes
`npipe-serve-on-a-named-pipe` and twins; `npipe-fetch-over-a-named-pipe` and twins (a relay plays another service).
