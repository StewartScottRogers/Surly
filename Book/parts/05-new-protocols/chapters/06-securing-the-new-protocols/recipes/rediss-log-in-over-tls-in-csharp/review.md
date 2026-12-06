<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: rediss-log-in-over-tls-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, program.cs, verified.yml, the console recipe rediss-log-in-over-tls, and runs on Windows on 2026-12-05 with .rel/p26/env.sh (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8 as the program pins them): the 7 original cases passed `verify.py --no-write` before the fixes.

## Findings

1. Fixed. Truth (5), Machine (12): the Discussion said an unknown user and a wrong password get "the same answer", and quoted the `Redis server answered HELLO with error:` prefix, but the cases matched only the word `WRONGPASS` or `NOAUTH`. Added missing cases `wrong-password-full-error`, `unknown-user-full-error`, `plain-wrong-password-same`, `plain-right-password-full-error` and `no-login-hello-error`.
2. Fixed. Reader (7): the `NOAUTH` refusal did not say why it is the default or which option loosens it. Added an `anonymous` argument and `AllowAnonymous` to program.cs (off unless the argument is given), the missing case `anonymous-option-loosens`, and the sentences in the Discussion.
3. Fixed. Fitness (1): the Problem says the password must not cross the network in clear, and the Discussion did not say that a refusal over plain `redis` comes after the client has sent it. Added two sentences.
4. Fixed. Reader (9) and (6): spelled out Uniform Resource Locator (URL), said what `HELLO` is and what `Origin` holds, named `LoginDenied`, narrowed "every login refusal" to the refusals here, and dropped "does not check" a plain-text password, which no case can show, for "will not take".
5. Left. Truth (4): "before any login is sent" in `untrusted-certificate` is not observed by the case, which shows exit 60 and `PeerFailedVerification`. It rests on the Transport Layer Security handshake finishing before application data (<<rfc8446>>). The case is unchanged.
6. Not covered: Linux and macOS were not run here.

After the fixes, on Windows: lint.py 0 findings, `verify.py --no-write` verified with all 13 cases, `build.py --only` rendered the recipe. verified.yml was not written by this review and lists the original 7 cases until verify.py records the run.

No case that was there before was changed.
