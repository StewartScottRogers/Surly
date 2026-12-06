<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socketio-log-in-to-a-namespace
Verdict: accept with fixes
Checked against `Book/REVIEW.md` on 2026-12-05 on Windows: 9 of 9 cases pass with surl 0.1.16 and the Curl 0.4.0-preview.11 programs (`.rel/p26`, the newest, reporting curl 8.23.0), and again with the 0.4.0-preview.8 programs that `build/packages.yml` pins (`.rel/p23`, reporting curl 8.22.0), which is the run left in `verified.yml`. Lint (0 findings) and build pass after the fixes.

## Findings

1. Reader (9), fixed: `JSON` was not spelled out. The Discussion now says JavaScript Object Notation (JSON) on first use.
2. Truth (4, 5), fixed: the token paragraph said a token client sends its token in the join as a `token`, and cited the Socket.IO protocol for it. No case here sends one, and the protocol leaves the contents of the login to the server. The sentence now says only that `--user :tok123` is a token with an empty user name, citing the Surl README. The C# sibling, `socketio-log-in-to-a-namespace-in-csharp`, has the same sentence; it was not changed from this task.
3. Truth (5), fixed: "the password would cross the network readable, so `surl` does not check it" read as though the refusal kept the password off the network. It does not: `curl` has sent it by then. The sentence now says a password sent that way crosses the network readable, so `surl` refuses it unchecked.
4. Truth (4), no change: only `wrong-password` asserts the whole error line; the other refusal cases assert `Not authorized` alone. A manual run of the wrong-password, unknown-user, no-login, plain `socketio://` and `-u tok123:` commands printed the identical full line, so "every refusal is the same" holds for what `curl` prints. `surl -v` does tell them apart in its own log (`RefusedCredentials`, `RefusedAnonymous`, `RefusedPlaintext`), which the prose does not deny.
5. Truth (4), no change: `untrusted-certificate` asserts exit 60 and empty output, not that the login was never sent. A manual run showed the `surl -v` log ending at a failed TLS handshake with no request received, so the claim holds.
6. Fitness (1 to 3), Reader (8, 10), Machine (11, 12): no findings. The solution uses no loosening option, the refusals asked for in the Problem each have a case, and the recipe reads alone.
7. Not covered: Linux and macOS were not run here.

No case was added or changed.
