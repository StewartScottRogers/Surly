<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-06-driving-a-stand-in-from-an-agent

Verdict: accept with fixes

How this was checked:

- Behaviour: each of the 21 rewritten programs was read against its original, scenario by scenario, with recipe.yml's expectations in view. No printed line, exit code, tool call or call order changed.
- Printed strings: every string literal of the old and new programs was compared. Each difference is a literal split into named locals that join back to the same text.
- Header lines: `#:package` lines are untouched. The only header change is in http-hand-a-file-between-two-servers-from-an-agent: one new `using System.Text;` replaces the fully qualified `System.Text.Encoding`.
- Names: the `surl-mcp` and `curl-mcp` tool names and their argument and answer field names are untouched. No recipe here uses MSTest, and none was added.
- Compiling: all 21 programs compile with `dotnet build` (SDK 11.0.100), with no errors and no CS warnings. uploads.cs was compiled again after fix 3.
- Recorded runs: 20 of the 21 `.generated/claims.adoc` files are newer than their programs, and every claim in them passes (✔). The 21st, http-accept-uploads-from-an-agent, is older only because of fix 3, which renames one local and changes no output.

1. http-put-and-delete-files-from-an-agent, `recipe.adoc`: **fixed.** The prose said the program keeps `server_id` and the `bound_urls` entry "in two variables". The program now keeps them in a `StandIn` record, so the sentence now says "together in a `StandIn` record".
2. http-reset-and-snapshot-from-an-agent, `recipe.adoc`: **fixed.** It had the same sentence, and it got the same correction, because reset.cs also uses a `StandIn` record.
3. http-accept-uploads-from-an-agent, `uploads.cs`: **fixed.** In `PutAsync`, a string named `exitCode` held the text `"exit N, "` or nothing, not an exit code. It is renamed `exitPart`. Output is the same.
4. pop3-retrieve-and-delete-from-an-agent, `retrieve-and-delete.cs`: correct. The old `Delete1` moved the global `seen` cursor on. The new `DeleteFirstMessageAsync` does not pass the new sequence back. That is safe: every case deletes once, and `events` takes its `after_sequence` from before the deletion, as the old code did.
5. http-hand-a-file-between-two-servers-from-an-agent, `program.cs`: correct. `isFtpSameAsUpload` compares the FTP bytes with the HTTP bytes, as the old line did. The HTTP bytes were already checked against the upload by hash.
6. mqtt-publish-from-an-agent, `publish.cs`: correct. `client-refused` now shares the `subscriber` case label. The two old cases made the same two calls, and the broker setup still decides which one is refused.
7. smtp-catch-a-refused-seed-from-an-agent, `seed-or-correct.cs`: correct. The old single `Single(...)` that tested two conditions is now `Where(...)` on the domain, then `Single(...)` on the user name. It picks the same mailbox.
8. The other programs are correct and need no change:
   - http-follow-events-as-they-come-from-an-agent: the endless loop is now `for (...; hasMore; ...)`.
   - http-reset-and-snapshot-from-an-agent: `exchanges-stay` is composed from the `solution` and `reset-to-start` helpers, and makes the same calls in the same order. `not-on-disk` still checks the answer against the first server's IDs, as before.
   - mqtt-read-a-retained-message-from-an-agent: the cursor moved into a `BrokerSession` class.
   - The rest are straight extractions.
9. Every other recipe's prose names no local identifier the author renamed. The backticked words in recipe.adoc that match old code are tool fields or printed text, not locals: `url`, `to`, `owner`, `kind`, `ftp`, `http`. No change was needed.
10. Nits, left as they are:
    - Three lines still put several property reads into one interpolation: the `event:` line in retrieve-and-delete.cs, the `curl to` line in confirm-delivery.cs, and the `list_messages:` line in seed.cs.
    - walk-mailbox.cs keeps `for (int page = 1; ; page++)` with a `break`, where follow-events gave its loop a condition.
    - wait.cs passes `serverUrl` through every helper only so `DescribeEvent` can print `listen_url=url`.

    None of these hides behaviour, and none is worth sending the work back.
