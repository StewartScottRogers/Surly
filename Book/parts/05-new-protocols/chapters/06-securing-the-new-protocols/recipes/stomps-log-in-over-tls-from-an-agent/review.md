<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomps-log-in-over-tls-from-an-agent
Verdict: accept with fixes
Checked on 2026-12-05 on Windows against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `program.cs`, `verified.yml` and the console recipe `stomps-log-in-over-tls`; `verify.py` passes 9 of 9 cases (the author's 7 and 2 added here) with `.rel/p23` (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, run with `--no-write`) and with `.rel/p26` (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.11, the newest, which wrote the present `verified.yml`); `lint.py` (0 findings) and `build.py --only` pass. A hand probe on p26 listed the `transfer` tool's fields and ran a few extra requests.

## Findings

1. Fitness (1, 2, 11), fixed: the Problem asked to see "a wrong password told from no password at all", the opposite of what the cases prove. It now asks for a refusal that does not say whether the password was wrong or missing, as the console recipe does.
2. Truth (4), fixed: "`transfer` tool has no field for a login or a certificate to trust" was false; it has `caFile`. The sentence now says it has no field for a user name and password. In the probe, `transfer` also sent a message with the login written in the URL; the program still uses the `curl` tool with `-u`, and the prose claims nothing about the URL form.
3. Truth (5), fixed, **case added** `refusal-message`: the Discussion quoted the whole error line, but the cases there match only `Authentication failed`. The new case matches the whole line for a wrong password, and the prose now says which part all three refusals share.
4. Refusals (7), fixed, **case added** `anonymous-option-loosens`: nothing said why a client with no login is refused or what would change it. Added an `anonymous` word to `program.cs` (it adds `--allow-anonymous`, with its comment lines) and the matching Discussion sentences.
5. Truth (4, 5), fixed: "the server does not check a password that crosses the network readable" has no case that could show it; it now says the server will not take a password in the clear. Added that the refusal answers `CONNECT`, so the password has already crossed the network by then (a restatement of the protocol, as in the console recipe).
6. Truth (4, 5), fixed: "`standardError`, which is null when empty" was false in the probe, where a successful send gave an object with empty `content`. Fixed in the prose and the `program.cs` comment; the code already reads both forms. "Without taking it", about `browse_queue`, had no case and is removed (the probe did see the message still there on a second call).
7. Fitness (1), fixed: the Solution block runs only the accepted login. The Solution text now gives the arguments that show each refusal.
8. Reader (9), fixed: Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) are spelled out at first use in the Discussion.
9. Note, no change: "never sends the login" for an untrusted certificate is not observed directly. It follows from exit 60, a failed certificate check during the TLS handshake.
10. For the author, not changed: the title "STOMP Logins over TLS from an Agent" is not a verb phrase and leaves two acronyms unexpanded, against the default in `Factory/Policy/Defaults.md`. Sibling titles have the same form.
11. For the author, not changed: in the probe, a server started with `--allow-anonymous` also accepted a wrong password. `surl --help all` describes the option as "Accept most logins or none", so this is not filed as a fault. The added case and prose cover only the client with no login.
12. Note, no change: `mcp.json` names curl-mcp 0.4.0-preview.8, while `verified.yml` was written from the preview.11 run and records only `0.4.0.0`.
13. Not covered: Linux and macOS were not run. `verified.yml` records `windows` only.

The author's seven cases are unchanged. The edits are in `recipe.yml` (the two added cases), `program.cs` (findings 4 and 6) and `recipe.adoc` (findings 1 to 8). `verified.yml` was rewritten by `verify.py`, and the build regenerated the generated files.
