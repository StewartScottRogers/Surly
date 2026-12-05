<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-expire-tokens-with-a-response-override
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, expire.cs and verified.yml, with the .rel/p23 pins (surl 0.1.16, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8) on windows: after the fixes, verify.py reports verified, 6 of 6 cases pass, and lint.py reports 0 findings. A throwaway copy of expire.cs, not kept, printed each path the override was asked about and every header and body of the 401s.

## Findings
All fixed by the reviewer.

1. "`surl` issues no tokens" was too wide: the container registry issues them, as the first See Also recipe shows. Narrowed to an `https://` listener.
2. "Every `https` request ... once its head is read" was wrong, in the Discussion and in the program's comment: the throwaway copy showed the override is not asked about calls with no token or a wrong one. The `token-still-good` case agrees (a call with no token after the lifetime is spent adds no fault event). Both reworded.
3. "`token.txt` ... is served only to a login" had no case. Added a missing case, `token-needs-login` (argument `locked`), with its branch and header line in expire.cs, and narrowed the sentence to a fetch with no login. The existing cases are unchanged.
4. "The override's carries the same ones" and "a client cannot tell the two apart" went past `token-still-good`, which compares the status and the challenge scheme names only. Narrowed to that. The sentence also read as if HTTP asked for those five challenges; it requires at least one. (In the throwaway copy the headers and bodies differed only in date and Digest nonce; no case holds that.)
5. "`RecordExchanges` keeps the events the last case reads" pointed at the wrong case. Reworded.
6. The Discussion never said which argument runs which path. Added one sentence.
7. `Files`, `SelfSignedCertificatePem` and `Interlocked` were used but not explained. Added. "The count is all the state the test keeps" now says the override, since the client keeps a token too.
8. API was spelled out after its first use, and URL and TLS not at all. Fixed; HTTP is now spelled out at its first use.

## Note for the verifier or author
- `token-still-good` compares scheme names, not realm or nonce; its claim says "the same WWW-Authenticate challenges". Left as written, since a reviewer does not change cases.
