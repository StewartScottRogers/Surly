<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-recover-from-a-dropped-connection

Verdict: accept with fixes

Checked on 2026-12-04 against `Book/REVIEW.md`, with the pinned surl 0.1.16 and curl 8.22.0 (Surl release v0.1.16, Curl release v0.4.0-preview.8, `.rel/p23`) on Windows: lint 0 findings, verify 7 of 7 cases pass, build succeeds. Also read `surl --aihelp testing` and the pinned curl's help for `--retry` and `--retry-all-errors`. Linux and macOS were not run in this review.

## Findings

1. Fixed, case added: the Discussion says a `drop` without `stage` acts at the `accept` stage, and no case showed it. Added `path-needs-command-stage`: `drop;path=/hello.txt;times=1` is refused, exit 2, `key path cannot be given at stage accept`.
2. Fixed, case added: "one `surl` holds a folder at a time" had no case. Added `folder-held`: a second `surl` on `site` exits 124, `is in use by another surl process`.
3. Fixed: `exit-codes` in `recipe.yml` now reads `[0, 2, 56, 124]` to cover the two added cases. The five earlier cases are unchanged.
4. Fixed: "every request after the first is served from `site`" is now "later requests are served from `site`"; `once-only` tries one later request.
5. Left as is: the spending of `times` at the `accept` stage is proved only by matching the text of `surl --aihelp testing` (`accept-stage-spends`), not by observing a dropped probe.
6. Left as is: what transient means, and the warning against `--retry-all-errors` by default, rest on the cited curl manual. The pinned curl's help says both.
7. Left for the author: the Solution block creates `strict` and `once` and their files, which only the Discussion's servers use. The build writes every fixture there, and the servers need separate folders.
8. Not claimed: with `-sS --retry 1 --retry-all-errors`, the pinned curl writes the first attempt's `curl: (56) Recv failure: Connection was reset` to stderr and exits 0. The recipe uses `-s` alone, so its Solution is unaffected. Not compared with upstream curl.
