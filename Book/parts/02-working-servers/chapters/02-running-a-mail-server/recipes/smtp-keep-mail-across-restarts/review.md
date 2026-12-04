<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-keep-mail-across-restarts
Verdict: accept with fixes
Checked against Book/REVIEW.md with the pinned programs in `.rel/p23` (surl 0.1.16, curl 8.22.0 from Curl v0.4.0-preview.8) on windows, 2026-12-03: `lint.py` 0 findings, `verify.py` 13 of 13 cases pass (including the one added here), `build.py` run. The generated `run.sh` and `run.ps1`, each copied alone into an empty directory and run with the pinned `curl` first on `PATH`, exit 0 and print `Your order is on its way.` and `* SEARCH 1`. A second `sh keep.sh` on the same `store` printed the same and exited 0.

## Findings

The five findings of the earlier review are resolved: the Solution reaches only servers it starts, it shows the stop and the second start, the prose no longer speaks of the test harness, the Problem no longer states the answer, and the `on-disk` claim gives both paths.

1. Fixed: the Discussion said a message not yet stored counts as a failed fetch, and no case showed that such a fetch fails (rubric 4). Added a case and named the exit code.
2. Fixed: `POSIX` was not spelled out (rubric 9).
3. Note, no change needed: "Delivery is asynchronous" has no case of its own. It is the reason the script waits, and the C# and agent recipes for this task say the same. A case could not force the delay reliably.

## Added case

- `not-yet-stored`: a fetch of `INBOX;UID=99`, a message that is not there, on the `kept` server expects exit 78. It passes on windows. It stands for a message not yet delivered. I added `78` to `exit-codes`. No existing case was changed.

## Minor fixes made

1. `recipe.adoc`: "a POSIX shell" is now "a Portable Operating System Interface (POSIX) shell".
2. `recipe.adoc`: "which a message not yet stored is" is now "a fetch of a message not yet stored among them (exit `78`)".

`verify.py` and `build.py` rewrote `verified.yml` and the generated files; none was edited by hand. Only windows was run.
