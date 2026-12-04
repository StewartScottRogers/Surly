<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-share-a-folder-between-mailboxes-from-an-agent
Verdict: accept with fixes
Checked against the pins in `.rel/p23` on 2026-12-03: surl-mcp 0.1.16 (Surl v0.1.16, d865bc0e1) and curl-mcp from Curl v0.4.0-preview.8 (e3ec942795), with ModelContextProtocol.Core 2.4.0: 4 of 4 cases pass on windows; lint reports 0 findings. Not run on linux or macOS. No case was added or changed.
## Findings
1. Fixed: "the folder is stored once for its members" claimed storage that no case tests. It now says both members open the same folder.
2. Fixed: "no option opens it to someone the list leaves out" was a claim about every option with no case, and "To her the folder does not exist" went further than the cases, none of which compares Carol's answer with that for a folder nobody made. The Discussion now says the folder goes to the listed members, that this is the default, and that adding Carol's address to the `--shared-folder` list lets her in.
3. Fixed: "a non-zero exit makes the call a tool error, with the same JSON" has no case, and the program does not look at it. Removed.
4. Fixed: "Membership is fixed when the server starts" has no case. The sentence now says only that `surl` checks the member list at start, which the `typo` case shows.
5. Fixed: Model Context Protocol (MCP), Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) were not spelled out, and "both hosts" did not say which. The Solution sentence now names `surl-mcp` and `curl-mcp`.
6. Fixed: the `rfc9051` citation was attached to the removed sentence. It now supports `LIST`, `STATUS` and `APPEND` being IMAP commands.
