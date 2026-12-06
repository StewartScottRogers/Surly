<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socketio-log-in-to-a-namespace-in-csharp
Verdict: accept with fixes
Checked against `Book/REVIEW.md` and `Book/AI.md`, with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.11 (pin `.rel/p26`), dotnet 11.0.100, on Windows, 2026-12-06: `verify.py` reports `verified` (12 of 12 cases), `lint.py` reports 0 findings after my edits. Linux and macOS were not run.

## Findings

1. **The earlier send-back is satisfied.** The bearer case (`token-as-bearer-joins`), a wrong-token case and a plain-`socketio` case now exist, the false "no CurlAuthenticationOptions logs in" clause is gone, and the last Discussion paragraph says `XOAuth2Bearer` (`--oauth2-bearer`) joins.
2. **"Before any login is sent" had no case (Truth 5).** `untrusted-certificate` checks only exit 60 and `PeerFailedVerification`; the program never asks the server whether it judged a login in that scenario. I took the phrase out of the Discussion (minor fix 1). The case's own `claim:` in `recipe.yml` still says "before any login is sent", and I may not change it. To satisfy: the author either trims that claim or adds a server-side check (a `LoginJudged` query that times out) to the program and the case.
3. **"`Timeout` ... bounds the call all the same" has no case (Truth 4).** It is a plain restatement of what `-m` means and the program sets it, so I left it. Not blocking.
4. **Verified on Windows only.** `verified.yml` lists one platform. Not blocking for `new-protocols`; the factory's CI runs all three.

## Checked and sound

- Fitness: the Solution does what the Problem says (refused without a login, refused over plain `socketio`, accepted over `socketios`, no loosening option). Title and first sentence would be found by a search for a Socket.IO login from C#.
- Every other Discussion claim maps to a case: first-event return and body (`solution`); same refusal for wrong password, unknown user, no login (three cases); plain refusal and the loosening option (`plain-refuses-the-password`, `plaintext-option-loosens`); code 60 (`untrusted-certificate`); token as user name or password refused, bearer joins, wrong bearer refused, bearer over plain refused (four cases).
- Every option used (`AllowPlaintextAuthentication`, `CertificateFile`, `KeyFile`, `Accounts`, `RecordExchanges`, `CertificateAuthorityFile`, `Timeout`, `XOAuth2Bearer`) is explained as it works here. The default refusal over plain text is explained and its loosening option named.
- Reader: acronyms (TLS, JSON) are spelled out; the recipe stands without the others, the See Also entries are pointers. Voice is plain; no exclamation marks, "simply" or "just".
- Machine: case ids and claims are specific enough to port from.

## Minor fixes made (all in `recipe.adoc`; no case changed or added)

1. Removed "before any login is sent" from the code-60 sentence (finding 2).
2. Added "because the server will not take a token in the clear" to the bearer-over-plain-`socketio` sentence, which `bearer-over-plain-refused` states and the Discussion had left out (Truth 7).
