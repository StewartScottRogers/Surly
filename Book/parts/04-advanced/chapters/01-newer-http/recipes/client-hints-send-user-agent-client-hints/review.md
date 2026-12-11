<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: client-hints-send-user-agent-client-hints

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14) and Book/AI.md, with `python3 build/verify.py client-hints-send-user-agent-client-hints` run on Windows against the p33 pins (surl 0.1.18, curl 8.23.0): all 10 cases pass, including the one added below. Lint is clean apart from finding 6.

1. **Item 4, a claim with no case. Added a case.** The Discussion said `surl` "sends no `Accept-CH` header", and no case showed it. Added case `surl-asks-for-no-hints` at the end of `recipe.yml`: `curl -s -D - -o {{null}} --client-hints` on `hello.txt?accept-ch` must print a `200` status line and no `Accept-CH:` header. Added `-D` to `curl-options` and explained it in the Discussion. Verify passes. The existing cases are unchanged; the comment above `servers:` now says "each case that reads the trace" instead of "each case after the second", because the new case reads no trace.

2. **Items 4 and 5, claims beyond the test. Fixed.** The Discussion said the `Sec-CH-UA-Platform` value "differs between Windows, Linux and macOS". `verified.yml` covers Windows only, and the case matches any quoted name, so that sentence was cut. The Discussion also said `--http1.1` "changes nothing about which hints are sent". No case sends the hints over HTTP/2, so that clause was cut too. "Never whether the transfer succeeds" now says "not whether", since the nine exit-0 cases support "not" but no case or citation supports "never".

3. **Item 13, when not to use it. Fixed.** The Discussion now says that `--client-hints` sends the three low-entropy hints and no other, and that a hint beyond them, such as `Sec-CH-UA-Full-Version-List`, has to be set with `-H`. The `what-arrives` case backs "no other hint": its pattern requires the blank line straight after the three hints.

4. **Item 14, paragraph length. Fixed.** Six of the seven Discussion paragraphs ran 75 to 110 words, and several held two ideas. They are now 13 paragraphs, one idea each, at 61 words or fewer. The wording is the author's except for the fixes listed here.

5. **Item 9, unexplained notation. Fixed.** `?0` and `?1` now say what they mean: not mobile and mobile.

6. **Item 8, links to recipes that do not exist yet. For the author.** See Also links to `client-hints-send-user-agent-client-hints-in-csharp` and `-from-an-agent`, the two other recipes in this triplet. `editorial/plan.yml` plans both but neither has been written yet, so lint reports two dangling references. This is the normal state while the rest of a triplet is still being written. The recipe should not publish until both exist or the links are removed.

7. **Item 7, the loosening option. For the author; not fixed.** `curl` withholds the hints from a plain-`http` URL whose host is not loopback. That is the default and the Discussion says why: it is where a browser would send them. It does not name a way to send them there anyway. `-H` is the likely answer, but no case shows `-H` hints going to a plain-`http` name, so I did not add the claim. A case like `not-over-plain-http-to-a-name` with `-H "Sec-CH-UA-Mobile: ?0"`, checking that the hint arrives, would allow one sentence.

8. **Item 2, the Problem. Note only.** The Problem names `--client-hints`, which a reader who does not know the option would not search for. The rest of the sentence ("send the same hints", "`Sec-CH-UA`") is enough for a search to find it, so I left it.

Items 1, 3, 6, 10, 11 and 12 pass. The solution is the bare option. `--http1.1`, `--resolve` and the trace-in-site layout are there only for the test, and the recipe says so for each. Every option is explained as it is used here. The voice has no exclamation marks, "simply" or "just". The case ids and patterns are specific enough to port.
