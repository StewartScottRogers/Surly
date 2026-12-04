<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-keep-a-queue-across-restarts-in-process
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, keep-queue.cs, the Surl.Api source of the newest pin (`.rel/p23/src`: SurlServerMessages.cs, SurlQueuePage.cs, SurlQueueMessage.cs, SurlServerOptions.cs, the data directory lock), and `lint.py` (0 findings), `verify.py` (Surly.Surl.Api 0.1.16, dotnet 11.0.100, windows, 2026-12-04: 7 of 7 cases pass) and `build.py` after the fixes.

## Findings
1. Fixed, and a case added: the Discussion and the claim of `unknown-queue-refused` said the refused `EnqueueAsync` does not create the queue, but that case only showed the refusal. Added case `refused-queue-not-created`, with a `nocreate` mode and its header comment line in keep-queue.cs, and `SurlNotFoundException` in `api-types`. The Discussion now says browsing the name afterwards throws it. The six earlier cases are unchanged.
2. Fixed: the Discussion did not say how to get the refused queue. Added "To have the queue, name it in `Queues`."
3. Fixed: Uniform Resource Locator (URL) was not spelled out on first use in the Discussion.
4. Fixed: the Discussion did not say what the program's exit code means. Added that it exits `1` after either refusal; "The program deletes the folder" became "It deletes the folder" in the sentence that follows.
5. No change needed: `BrowseQueueAsync` taking nothing is shown by `solution`, which browses `jobs` before the restart and still finds all three after it. The lock file named in the last Discussion sentence is confirmed by the Surl source (`.surl/lock`) and explains the program's cleanup order.
