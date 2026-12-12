<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-reach-a-server-through-a-jump-host-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml, and re-running `verify.py` for this key (verified: Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19, six cases pass). I read the SSH channel paragraph of Surl's ADR-0051 (v0.1.18) for item 7. Lint reports nothing for this recipe after the fixes.

Findings:

1. Item 4, fixed. "`CurlException.Code` carries the same number as the command's exit code" has no case: the cases print codes but never compare them with a command's exit status. Reworded to say only that `SendAsync` throws a `CurlException` whose `Code` is the number the cases show.
2. Item 5, fixed. "Before any password is sent" for the key check went beyond the `unknown-key` claim, which says "before any login". Reworded to match the case.
3. Item 9, fixed. "The ADR" was used without a spelled-out first use. It now reads "architecture decision record (ADR)".
4. Item 7, fixed in part. The old text said the ADR "gives its reasons"; ADR-0051 lists the refused types (`direct-tcpip`, `forwarded-tcpip`, `x11`) and the code (1) but states no reason. The Discussion now says that, and that no option this recipe sets loosens the refusal. It still gives no reason for the default and names no loosening option, because none is documented in the pinned version. If the author knows one, it needs a case first.
5. Item 14, fixed. The forward paragraph (about 75 words) is split into two.
6. Item 1, no change. The Solution ends in a refusal, not a fetch; the Problem is framed as "which of the three things stops it", and the Discussion says plainly that a working jump cannot be shown with the pinned `Surl.Api`. The framing holds.
7. Item 4, noted, not changed. "As OpenSSH's `ssh -J` does" and "as for any SSH login" are comparisons with no case behind them. They are cited or low-risk, so I left them; the author may cut them.
8. Items 2, 3, 6, 8, 10, 11, 12, 13: no findings. Both options used (`--ssh-jump`, `--knownhosts`) are explained as used here, the HTTP proxy recipe is named for the nearby problem, the voice is right, and the case ids and claims are specific enough for a port.

Cases changed: none. Cases added: none.
