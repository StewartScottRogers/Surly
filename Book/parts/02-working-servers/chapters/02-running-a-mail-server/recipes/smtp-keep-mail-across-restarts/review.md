<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-keep-mail-across-restarts
Verdict: send back
Checked against Book/REVIEW.md with the pinned programs in `.rel/p23` (surl 0.1.16, curl 8.22.0) on windows, 2026-12-03: `lint.py` 0 findings, `verify.py` 10 of 10 cases pass (including the one added here), `build.py` run, and the generated `run.sh` run from a copy in an empty directory (exit 7).

## Findings

1. **Blocking: the Solution fails when a reader runs it** (rubric 1 and 8). The Solution block and `run.sh` start only the `kept` server, on ports 8080 and 8081. The `seed` commands they include also send to ports 8082 and 8083, which belong to the `memory` server. The first `curl` command stops with `curl: (7) Failed to connect to 127.0.0.1:8082`, and `run.sh` exits 7. The `memory` server's command appears only after the claims table. `verify.py` passes because it starts both servers.
   To satisfy: every command in the Solution block and `run.sh` reaches a server that the block has started, and `run.sh` and `run.ps1` exit 0. For example, keep `seed` to the `kept` server and put the sending and waiting for the `memory` server into a place that does not enter the Solution. `memory-before` is an existing case, so the author has to decide how it gets its message. Check the C# and agent twins for the same fault if they share this shape; they were not reviewed here.

2. **Blocking: the Solution never restarts the server** (rubric 1). The text says the server "is then stopped outright and started again with the same command", but the block shows one `surl` start, then the STORE, then the fetch. No command stops it or starts it again. The `solution` case does restart it, so the printed output is proved for a sequence the reader is not shown.
   To satisfy: the Solution block and the run scripts show the stop and the second start before the fetch. If `build.py` cannot write a case's `restart:` there, that is a factory (mechanic) task, and this recipe waits for it.

3. The Solution and Discussion speak the test harness's language (rubric 8 and 10): "before the cases run", "The `restart:` of a case", "The flag the test set", "a fixture puts a file in it". A reader of the page has no cases or `restart:` key. Line 18, "In a real test the server is yours to stop and start", reads as an apology for finding 2.
   To satisfy: say what the reader does: send, wait, flag, stop `surl`, start it again, fetch.

4. The Problem states the answer: "kept on disk under `--directory` in `.surl/mail`" (rubric 2 and 11). A reader with the problem does not yet know either name.
   To satisfy: a Problem such as "You want mail sent to `surl` to still be there after the server is restarted, and to read it over Internet Message Access Protocol (IMAP)."

5. The `on-disk` claim says the index is "beside the lock file". The paths it checks are `data/.surl/mail/index` and `data/.surl/lock`, so the index is one folder below the lock (rubric 12). The Discussion words it correctly. I did not change the existing case.
   To satisfy: the author rewords the claim to give both paths.

## Added case

- `directory-missing`: the Discussion said `data` must exist and no case proved it. The new case runs `surl --directory nosuch ...` and expects exit 37 and `surl: (37) Could not open directory nosuch`. It passes on windows. I added `37` to `exit-codes`.

## Minor fixes made

1. `recipe.adoc`: the Discussion now says what happens with a folder that is not there (exit `37`), matching the added case, and the next sentence begins "Given one that is".
2. `recipe.adoc`: spelled out Uniform Resource Locators (URLs) on first use in the Discussion (rubric 9).
3. `recipe.adoc`: replaced "The message the shop sent, with a Simple Mail Transfer Protocol (SMTP) client" with "The message the shop sent over Simple Mail Transfer Protocol (SMTP)".

`verify.py` and `build.py` rewrote `verified.yml` and the generated files; none was edited by hand.
