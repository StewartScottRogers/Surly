<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-11-testing-an-app-against-a-stand-in

Verdict: accept with fixes

Scope: the 17 rewritten programs in chapter 11, each diffed against HEAD. Every one was checked against the human-readable-csharp skill, for any change in what it does or prints, for its recipe.adoc wording, and for untouched Surl/Curl API names, `#:package` lines and tests. Every recipe has a `verified.yml` dated 2026-12-07 that is newer than its rewritten program, with every case passing.

## Fixes made

1. http-test-a-wait-with-a-fake-clock, `wait.cs`: `var realTime = Stopwatch.StartNew();` is now `Stopwatch realTime = ...`. The skill allows `var` only when the right-hand side shows the type, and a method call does not.
2. tftp-check-a-device-fetched-its-config-from-an-agent, `check-fetch.cs`: same fix in `Check`, `var waited` is now `Stopwatch waited`.
3. tftp-check-a-device-fetched-its-config-in-csharp, `check-fetch.cs`: same fix in `Check`, `var waited` is now `Stopwatch waited`.
4. smtp-fail-a-test-on-mail-to-another-domain-in-csharp, `foreign-mail.cs`: in `RecipientReply`, the local `int recipientLine` holds an index, not a line, so it is now `recipientLineIndex`.

None of the four fixes changes behaviour. They were made after the verify run, so the next verify pass should cover these three recipes again.

## Findings with no change needed

5. Behaviour is unchanged in all 17 programs:
   - Scenario switches that once branched on `which` inside a shared case are now one case per scenario. Each takes the same steps in the same order. This covers mqtt `misspelt`/`misspelt-kept`, `replaced`/`earlier` and `wrong`/`twice` in both programs, ftp-cleaned-up-in-csharp `clean`/`kept`, and the http-wait scenario ladder.
   - smtp-wait `didAppFailBeforeAnyMail` still short-circuits before it reads `app.ExitCode`.
   - The tftp-in-csharp retry loop still waits 200 ms between attempts.
   - The old `lastBlock = -1` sentinel is now `dataPackets.Count > 0`. That is the same in practice, because the old form could only match an acknowledgement of block 65535.
6. Only usings were added: `using System.Diagnostics;` in both tftp programs. No `#:package` line, Surl.Api, Curl.Api or MCP tool name, and no argument or tool-argument key, was changed. None of these programs uses MSTest.
7. Every identifier that recipe.adoc puts in code markup still matches the programs:
   - `Upload`, `Cleanup`, `Export`, `Send`, `Delivered` and `Imap` keep their names.
   - The other marked names are API, tool or option names: `Flags`, `arguments`, `reply`, `http`, `tftp`, `sent`, `name`.
   - `broken` appears only in the plain shell recipe ftp-check-an-app-uploaded-the-right-file, which this lane did not reflow.
8. All seven from-an-agent programs now share the same `StartHost(command, rootVariable)` helper. The repeated `StdioClientTransport` blocks are gone, and the environment each host gets is unchanged.
9. The two tftp programs replace magic opcode numbers with named constants (`ReadRequestOpcode`, `DataOpcode`, and so on) and use `NumberField` for the two-byte field. The from-agent version keeps the old meaning of `Opcode` as `packet[1]`, and the in-csharp version keeps its big-endian read. The output is the same.
10. The `mcp.json` files in the from-an-agent folders show as modified only because of line endings (CRLF). Their content does not differ from HEAD, and none of them embeds program source.
