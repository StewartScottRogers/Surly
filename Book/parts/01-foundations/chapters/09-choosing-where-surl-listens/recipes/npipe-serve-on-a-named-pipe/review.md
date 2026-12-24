<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-serve-on-a-named-pipe

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, a minor finding fixed.**

1. Fixed: the Discussion told the reader to type the two commands "as they are", but the word `PIPE` in the second is replaced by the script. It now says what to type.
2. Accepted: that only the same account on the same machine can open the pipe has a citation (Surl ADR-0217, decision 6) and no case; a case would need a second account.
3. `windows-only` was not run here. Its text and exit code agree with Surl's source, which reads the option on every platform and refuses it at the bind.
