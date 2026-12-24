<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-serve-on-a-named-pipe-from-an-agent

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 4 of 4 cases that apply to Windows pass, twice in a row; lint clean.
2. The `windows-only` case was not run; it is for CI.
3. curl-mcp needs CURL_MCP_SOCKETS before the agent starts; the generated mcp.json does not carry it, so the Discussion says so.
