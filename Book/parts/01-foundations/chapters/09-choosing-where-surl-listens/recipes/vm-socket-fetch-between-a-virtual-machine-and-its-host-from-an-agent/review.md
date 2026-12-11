<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: vm-socket-fetch-between-a-virtual-machine-and-its-host-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, using `recipe.yml`, `recipe.adoc`, `through-a-vm-socket.cs`, the `hv-relay.ps1` fixture and `verified.yml` (status `verified` on Windows, 2026-12-11, all four cases pass: curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0). `lint.py` reports nothing for this recipe. Verify was not re-run, because `verified.yml` is from today and the cases were not changed.

1. **Item 13, fixed.** The when-not-to-use paragraph told the reader to "call the `transfer` tool" but gave no link. I added a pointer to `<<http-compare-the-transfer-and-curl-tools-from-an-agent>>` at the end of that sentence. This was the only change. Lint is still clean for this recipe.
2. **Items 1, 3 (no change).** The solution case fetches through a Hyper-V socket and gets 200, which is the Problem as stated. The options used are `-sS`, `--vm-socket` and `-w "%{http_code}\n"`, and none is there only to make the test pass. The relay is a stand-in for a real guest. The prose says so, and says a real guest needs no relay.
3. **Items 4, 5 (no change).** Each Discussion claim is a case or is cited:
   - The Host header and port 1 are `host-and-port-are-only-names`.
   - Exit 7 and the GUID written out for `loopback` are `nothing-listening`.
   - Exit 2 and the two forms the value can take are `not-an-address`.
   - The vsock form (context id and port) has no case. It is cited to `curl-adr-1109`, and curl's refusal message names it.
   - The Discussion also says plainly that no case runs inside a virtual machine or on Linux.
   - "Refused before anything is opened" follows from exit 2, which means a bad command line.
4. **Items 6, 7 (no change).** Every option and tool used (`-s`, `-S`, `-w`, `--vm-socket`, `start_server`, `get_exchanges`, `stop_server`) is described in terms of what it does here. Both refusals come from curl, not the server. The Discussion gives the reason for each: nothing listening, and a malformed value.
5. **Items 2, 8 to 12, 14 (no change).**
   - Item 2: the Problem is in the reader's words and names the no-network guest.
   - Item 8: the recipe reads alone. Cross-references are pointers only.
   - Item 9: every acronym is spelled out on first use: AI, HTTP, MCP, vsock, SDK, VM, TCP, GUID.
   - Item 10: the voice is dry, with no "simply", "just" or exclamation marks.
   - Item 12: the case ids and claims are specific enough to port.
   - Item 14: the longest Discussion paragraph is 54 words.
