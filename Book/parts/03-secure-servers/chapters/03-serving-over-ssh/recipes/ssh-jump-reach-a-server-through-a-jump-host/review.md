<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-reach-a-server-through-a-jump-host

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, with `recipe.yml`, `recipe.adoc` and `verified.yml` read, `lint.py` at 0 findings for this recipe, and `verify.py ssh-jump-reach-a-server-through-a-jump-host` run on Windows against the p34 pins (Surl 0.1.18, Curl 0.4.0-preview.19): verified, all cases pass, including the one added below.

1. **Items 4 and 5, claims with no case: fixed.** Three statements had no case behind them. "The port 22 when left out" and "`curl` reads no SSH configuration file" were removed from the Discussion. "As for any SSH login" was removed too. The `empty-known-hosts` claim said the key is refused "before logging in", which its exit code does not prove; I cut that phrase from the claim (the claim's id, command and expectations are unchanged).
2. **Items 4 and 5, key checked before password: case added.** The Discussion and the `wrong-password` claim say the key check comes first. Nothing proved the order. I added the case `key-checked-before-login`: a mismatched known-hosts file with a wrong password exits 60, not 67. The Discussion now states this in one sentence. No existing case was changed.
3. **Item 5, "every scheme": fixed.** Only HTTP and SFTP were tested behind the jump host, so "every scheme" became "the two schemes tried".
4. **Item 7, the refusal's default: left for the author.** The Discussion says `surl` refuses every `direct-tcpip` channel and cites `surl-adr-0051`, but not why that is the default or whether any `surl` option allows forwarding. One sentence from that ADR would settle it.
5. **Item 6, `ssh -J` comparison: note only.** "As OpenSSH's `ssh -J` does" is an off-site comparison with no case. It is cited only through `curl-adr-1167` for the next sentence. Left as is.
6. **Items 2 and 11, the key versus the title: note only.** The key says "reach a server through a jump host", but the recipe cannot show that fetch, because the pinned `surl` will not forward. The title and the Problem say so honestly, and a key never changes. When `surl` forwards, the solution case should become the successful fetch and the present solution a claim.
7. **Item 14, paragraph length: note only.** The "So this recipe does not show..." paragraph and the one on other schemes run close to 60 words. They hold one idea each; left as is.

Items 1, 3, 8, 9, 10, 12 and 13 pass. Every option used is explained for this recipe. Acronyms (SSH, RFC, HTTP, TCP, SFTP) are spelled out on first use. The voice has no "just", "simply" or exclamation marks. The HTTP-proxy case is named and linked as the nearby problem. Case ids and claims name the exit codes and stderr text exactly.
