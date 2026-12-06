<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-a-flaky-endpoint-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc, flaky.cs and verified.yml (verified 2026-12-05 on windows, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11, 4 of 4 cases pass). I did not re-run verify.py.

1. Fixed (item 4): the Discussion said the reply "must fit its protocol's error shape, an HTTP status from 400 to 599". No case covers that refusal. I cut the sentence and kept only what the solution shows, that `Scheme = "http"` tells the rule its protocol. If the author wants the refusal explained (item 7), add a case that builds a rule with a status outside 400 to 599 and state what the library throws.
2. Fixed (item 5): "numbered `f1`, `f2` and so on" generalised from one rule. Now "the first is `f1`".
3. Fixed (item 4): "so the client can use the connection again" had no case. Removed the reason; the disposal stays, since the program does it.
4. Fixed (item 5): "every exchange and every event" is now "its exchanges and events".
5. Left, for the author (item 4): "as `surl --fault error;reply=503` does" and "as `curl --retry` does without `--retry-delay`" restate the console programs and rest on <<surl-readme>> and <<curl-manual>>, not on a case here. The sibling console recipe tests them; acceptable as pointers.
6. Fitness (items 1 to 3): the Problem is the reader's and searchable; the Solution is the minimum the two APIs offer. The retry loop is the program's own because `Curl.Api` has no retry option, and the Discussion says so. Cases cover success, no retry, too few retries and a non-transient status, with specific ids and claims (items 11, 12). The voice is plain, with no banned words and no exclamation marks. HTTP is spelled out on first use.
