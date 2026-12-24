<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-serve-on-a-named-pipe-from-an-agent

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept.**

1. `CURL_MCP_SOCKETS`, which the person who starts `curl-mcp` has to set, is explained and has the refusal as a case.
2. The wildcard `surl-*` admits any pipe whose name starts so. The Discussion says what the entry covers.
3. `windows-only` was not run here. Its text agrees with Surl's source.
