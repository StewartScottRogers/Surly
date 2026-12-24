<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sse-serve-a-file-as-events

Verdict: accept, with findings the reviewer fixed

An independent review: the reviewer did not write this recipe. Judged against `Book/REVIEW.md` with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. All 13 cases pass; lint is clean. Linux and macOS have not run.

1. Fixed: the Discussion drew the wrong conclusion from the headers being counted in the 300 bytes. It now says where the count starts.
2. The cut is not a matter of speed. Counted on the wire, event 2 starts at about byte 240 and ends at about 340, so 300 has some 60 bytes before it and 40 after. The response head has no field whose length depends on the system. A new response header of more than 40 bytes would need another number.
3. Two console facts were probed by hand and have no case: a connection that sends nothing spends the fault rule's one time, and `surl` warns on start that it misbehaves. The `cut` server is therefore `ready: none`; `verify.py` then waits for `surl`'s own "Listening on" line, so a slow start does no harm.
