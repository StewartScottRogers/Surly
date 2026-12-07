<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-05-driving-a-stand-in-from-csharp

Verdict: accept with fixes

Behaviour: every rewritten program was read against its original, scenario by scenario, and against recipe.yml. No output, exit code, or call order changed. Every `.generated/claims.adoc` is newer than its program and shows no failed claim. `#:package` lines, Surl and Curl API names (`SurlServer`, `SurlServerOptions`, `CurlRequest`, `SurlEventQuery`, `SurlMailboxInfo` and so on) are untouched. No recipe here uses MSTest, and none was added.

1. http-list-a-folder-page-by-page-in-process, `program.cs`: **fixed.** `PageThroughLogsAsync` read `page.Entries[^1].Name` twice: once into `lastName` for the printed line, then again for the paging cursor. The cursor now reuses the variable: `afterName = lastName;`. Behaviour is the same. Re-run with the p28 pins: `pages` gives 3 pages, 250 names, in order; `exact` gives 2 pages, 200 names, in order.
2. http-wait-for-an-upload-in-process, `recipe.adoc`: correct. The prose now names `UploadReportAsync`, the method's new name.
3. imap-resync-after-a-restore-in-process, `recipe.adoc`: correct. The prose now names `SyncAsync`. The rewritten `SyncAsync` drops the cache only when it cannot be trusted, then computes the first UID to fetch. That is the same as the old two-branch version, since an emptied cache always starts from UID 1.
4. imap-page-through-a-large-mailbox-in-process, `page-mailbox.cs`: correct. The nested ternary for the message count is now a switch expression. The between-pages change still happens only after page 1, and only when more pages follow (`isAfterFirstPageWithMoreToCome`). The old code also skipped it when page 1 was the last page.
5. Every other recipe's prose (`recipe.adoc`) names no local identifier the author renamed. The three backticked names that match old locals are `clean`, `Payload` and `data`. `clean` is still the snapshot's name in http-reset-and-snapshot. `Payload` in mqtt-publish is `SurlRetainedMessage.Payload`, an API property. `data` in surl-refuse-to-reset is the folder on disk. No change needed.
6. Nits, left as they are:
   - ftp-list-and-upload-in-csharp (`list-and-upload.cs`), http-seed-a-file-tree-for-a-test (`program.cs`) and mqtt-publish-a-retained-reading-in-process (`program.cs`): `RunScenarioAsync(string scenario)` shadows the top-level `scenario`. This is legal and harmless.
   - imap-resync (`resync.cs`) and mqtt-publish (`program.cs`): a few `Console.WriteLine` calls still put `await` inside the interpolation.
   - http-seed-a-file-tree-for-a-test (`program.cs`): `PrintTreeAsync` guards with `!entry.IsFolder`, where a pattern would also do.

   None of these is worth churn in a printed program.
