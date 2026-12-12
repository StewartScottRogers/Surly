<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-open-a-websocket-over-http2

Verdict: accept

Checked against `Book/REVIEW.md` (items 1 to 14), `Book/AI.md`, `recipe.yml`, `recipe.adoc`, `verified.yml` and the fixture. I ran `verify.py ws-extended-connect-open-a-websocket-over-http2` on Windows with the pins in `.rel/p34` (surl 0.1.18, curl v0.4.0-preview.19): `verified`, all 11 cases pass, including `over-tls`, which failed under the earlier pin.

1. **Earlier finding closed: `over-tls` (items 1, 5).** The earlier review sent this back because the pinned `curl` never offered ALPN on `wss://`. With preview.19 it does, the case passes, and the Discussion's claim about ALPN now has a passing case. Nothing to file.

2. **No fixes were needed in the prose.** I changed no wording, no case and no fixture, and added no case. The nits below are left for the author's choice.

3. **Nit: "answers pings" (item 4).** The Discussion says `curl` "answers pings". No case sends a ping. The claim restates the `--extended-help` line checked by `curl-describes-ws-extended-connect`, so it stands as a restatement. A port should treat it as documented behaviour, not tested behaviour.

4. **Nit: "One that does not is never asked" (items 5, 12).** `setting-not-advertised` proves exit 16 and the message. It does not prove that no extended CONNECT reached `bare-front`. A port should read the claim as "exit 16 with this message".

5. **Nit: HTTP and QUIC in the Problem and Solution (item 9).** HTTP is spelled out at the head of the Discussion, not in the one-sentence Problem. Spelling it out there would hurt search and the index (items 2, 11). QUIC is a protocol name and is left as it is.

Items 1 to 3, 6 to 8, 10, 11, 13 and 14 pass. Every option used is explained as it works here. The HTTP/1.1 case and the HTTP/3-only case each have a "wrong recipe" pointer. The paragraphs are short, one idea each. The voice is plain, with no exclamation marks, "simply" or "just". Cases are specific enough for a port to implement from the claims and the fixture.
