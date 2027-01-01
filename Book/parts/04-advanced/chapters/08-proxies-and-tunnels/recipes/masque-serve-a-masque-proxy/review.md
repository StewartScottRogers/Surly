<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. Item 4: "a fetch over TCP fails with exit 7" had no case; added `tcp-is-not-carried`.
2. Removed "can be given more than once" (no case) and exit code 2 (no case) from `exit-codes`.
3. Added how to stop the two background servers (`kill %1 %2`).

## Earlier review

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. The reader was not told why `-k` is used and not `--cacert`; the reason stood only in a comment of `recipe.yml`. The Discussion now gives it: the reviewer's own run with `--cacert` failed 6 times in 20 (five exit 56, one timeout), and with `-k` 0 times in 20.
2. `-k` turns off the check of the server behind the proxy too, a check a reader with a real server needs. `--proxy-insecure` did not limit it to the proxy: still exit 60. The Discussion now says so and keeps `-k` to tests, and a case, `without-k`, shows exit 60.
3. It did not say that a TCP fetch goes past the proxy, which is why `--http3-only` matters. Added, with a reference to the recipe that proves it.
4. The log line names no account, so it cannot count "who" got through. Reworded.

Minor, left as it is:

- No case proves the exit 56 fault, since it comes and goes. At the next re-pin, try `--cacert` again and drop `-k` if it holds.
- Surl's `masque` help says a wrong login is `403`; the upgrade request is answered `407`, as the cases show. Nothing here tests a wrong login in a CONNECT over HTTP/3.
- `a-range-allowed` needs a route to 192.0.2.1, so it would fail on a machine with no network.
- A password in `--proxy-user` can be read in the process list. `--proxy-user-file` exists and is not mentioned.
