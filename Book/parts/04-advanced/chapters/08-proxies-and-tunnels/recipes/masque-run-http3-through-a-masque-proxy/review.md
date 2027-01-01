<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-run-http3-through-a-masque-proxy

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc` and `verified.yml`. `lint.py` reported 0 findings before and after the fixes. `verify.py masque-run-http3-through-a-masque-proxy` was re-run on Windows with the newest pins (surl 0.1.18, curl 8.23.0 / Curl v0.4.0-preview.17) and returned `verified`, all 14 cases passing. No case was changed or added.

1. **Item 9, acronyms (fixed).** HTTP was first used in the Problem but spelled out only in the Discussion. MASQUE was first used in the Solution ("it has no MASQUE proxy") but spelled out only in the Discussion. Each is now spelled out at its first use, in the Problem and the Solution, the way sibling recipes in this chapter do. The later spell-outs were removed. QUIC is a name, not an acronym, and is left as it is.
2. **Item 14, paragraph length (fixed).** Seven Discussion paragraphs ran over 60 words. Four of them were split at an idea boundary:
   - the opening paragraph (77 words): HTTP/3's need for UDP, then what MASQUE is;
   - the CONNECT-IP paragraph (68): how it works, then why it needs an address;
   - the `--http3-only` paragraph (68): the two options, then the advice for a proxy-only network;
   - the template paragraph (71): the exit `2` refusals, then `https` templates.

   Three paragraphs of 65 words each, one idea each, are left as they are: the upgrade, the CONNECT-UDP name and the proxy refusals.
3. **Item 4, a claim with no case (fixed).** "On a network that lets nothing out but the proxy, that fallback fails instead" had no case. It now says there is "no direct road for that fallback to take". This restates the Problem's premise and does not report an outcome that was never run.
4. **Items 4 and 5, untested citation (fixed).** "An `https` template reaches the proxy over TLS, and `--cacert` and the other TLS options apply to it" rests on `<<curl-adr-1153>>` alone, because the fixture proxy speaks plain `http`. The citation stays. The paragraph now says outright that this recipe does not test it. A case would need a TLS-speaking fixture proxy, so it is left for a revision if the author wants one.
5. **Item 5, note only.** In `connect-ip-needs-an-address`, the case proves exit `6` and `Could not resolve host`, which is the local resolver failing. It does not separately prove "before the proxy is asked", for example by checking that the proxy saw no request. The reason comes from `<<curl-adr-1122>>` and agrees with the message, so this is acceptable as it stands.
6. **Item 3, note only.** `-w "HTTP/%{http_version}\n"` in the Solution is there for proof rather than need. It is kept because it shows the reader that the transfer was HTTP/3, which is the Problem's point, and the Discussion says what it does.
7. **Items 1, 2, 6, 7, 8, 10, 11, 12, 13: no finding.**
   - The Solution solves the Problem, and the Problem is in the reader's words and searchable.
   - Every option on both sides is explained as it is used here.
   - The proxy's refusals (`403`, `404`, no listener) are explained, along with the exit codes.
   - The recipe reads on its own, the voice is dry, and it uses no "simply", "just" or exclamation marks.
   - The case ids and claims are specific enough to port.
   - The recipe says when it is the wrong one (a TCP-only proxy, or no proxy needed) and links `https-tunnel-through-a-proxy` and `https-serve-http3`.
8. **Platforms.** `verified.yml` covers Windows only, which the comment at the head of `recipe.yml` says. Linux and macOS runs are needed before `published`. That is the verifier's job, not a fault in the recipe.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4: removed "or because a redirect leads to `http://`", which had no case.
2. Item 4: cited `curl-manual` for what `--http3` does without `--masque`; added it to `references`.
3. AI.md: added `kill %1 %2`. See Also now lists every key the Discussion cites.
