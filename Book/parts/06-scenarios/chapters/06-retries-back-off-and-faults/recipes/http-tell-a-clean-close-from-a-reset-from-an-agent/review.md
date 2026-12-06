<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tell-a-clean-close-from-a-reset-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, with recipe.yml, recipe.adoc, program.cs and verified.yml read in full (verified 2026-12-05 on windows only: surl-mcp 0.1.16, curl-mcp 0.4.0.0, 6 of 6 cases pass; I did not re-run verify) and `build/lint.py` clean after my fixes.

## Findings

1. Fixed (minor, rubric 4 and 5): the Discussion said a graceful close ends "with a FIN (over TLS, Transport Layer Security, after a `close_notify`)". No case uses TLS or looks at packets, and FIN was not spelled out. Removed the parenthetical; the text now says "ends the connection the normal way".
2. Fixed (minor, rubric 4): "Faults are off unless an agent adds them, since a server that misbehaves on purpose looks broken to every other client" had no case and gave a reason the test did not prove. Removed the sentence.
3. Fixed (minor, rubric 4 and 5): the clean-close paragraph claimed a `Content-Length` of 2,000,000 and that the count was one to "resume from". No case checks the header or a resume. It now says the status was `200` and that the count is one an agent can rely on, which `clean-keeps-every-byte-sent` supports.
4. Fixed (minor, rubric 4): the reset paragraph explained the shortfall as "a reset throws away what had reached the client's socket and was not yet read". That is a mechanism no case proves. Replaced with what `reset-keeps-at-most-what-was-sent` shows: no more than the bytes sent, how many varies with timing and platform. Also reworded the unclear "read only that bound into it".
5. Fixed (minor, rubric 4): "records an exchange's end a moment after the client sees it" stated as fact; softened to "may record", since only the wait is exercised, not the timing.
6. Fixed (minor, rubric 9): "listen URLs" now spells out Uniform Resource Locators on first use. MCP, HTTP and the other acronyms were already spelled out.
7. Fixed (minor, rubric 2): Problem said "end one both ways", which is ambiguous; it now says "cut a download off both ways".
8. Left alone, for the author: the reset cases (`reset`, `reset-keeps-at-most-what-was-sent`, `reset-rule-named`) and the Linux half of every claim are verified on windows only. verified.yml lists no Linux run, and macOS is excluded for a stated reason (platforms.md, Curl BL-5799). The Discussion says the reset cases "run on Windows and Linux"; that is true of the case platforms, but a Linux pass is not yet recorded.
9. Left alone: the `reset` case accepts `-w 000 0 0` as well as `200 213 N`, so the case ids are fine for a port, but the Discussion does not mention the `000 0 0` outcome. An agent could meet it, and the prose is silent. Not a send-back, since the Discussion makes no claim about it.
10. Checked and fine: the Solution solves the Problem as stated, and every option used (`-s`, `-S`, `--max-time`, `-o`, `-w`, `close`, `after-bytes`, `listener`, `kinds`) appears with what it does here. There are no exclamation marks, "simply" or "just". The See Also pointers are not prerequisites. The case ids and claims name exact exit codes, byte counts, event kinds and rule ids, enough for a port to implement from them.
