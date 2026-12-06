<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-test-a-shared-team-folder-in-csharp

Verdict: send back

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `team-folder.cs`, `verified.yml`, the console and agent sibling recipes, and a run of `verify.py` on windows with `.rel/p26/env.sh` and the pinned Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8: verified, 4 of 4 cases pass. Also checked against the `Curl.Api.xml` documentation in the pinned package, and a scratch copy of the program outside the recipe folder.

No fixes made and no case added. No recipe file other than this one was edited by hand.

## Findings

1. **The recipe says `Curl.Api` cannot send `STORE`. It can.** The pinned Surly.Curl.Api 0.4.0-preview.8 has `CurlRequest.CustomRequest` (`CURLOPT_CUSTOMREQUEST`, "sent unchanged, spaces and all", with IMAP `STORE` named in its documentation). In the scratch copy, a `CurlRequest` for `Shared/team` as Bob with `CustomRequest = @"STORE 1 +FLAGS (\Flagged)"` replaced the `Imap.SendAsync` call. The `Body` was `* 1 FETCH (FLAGS (\Flagged \Seen))`, Ann's search answered `* SEARCH 1`, the store listed UID 1 with `\Seen \Flagged`, and the program exited 0. The `curl-store` case passes only because it tries the wrong property: it proves that `HttpMethod` refuses spaces, not that the library cannot send the command (rubric 4, 5, 12).
   To satisfy: send `STORE` with `CustomRequest`. Replace the `curl-store` case with one that proves what is true, or drop it with its mode. Rewrite the solution claim if needed, the "Writing is `Curl.Api`'s part too, all but one command" paragraph, and the program's header and inline comments. The reviewer may not change the existing cases, so this goes to the author.

2. **The solution is not the simplest one (rubric 1, 3).** The `Imap` class, the hand-written `CRAM-MD5` login, and the `System.Net.Sockets` and `System.Security.Cryptography` imports exist only because of finding 1.
   To satisfy: remove them. `exit-codes`, `api-types` and `references` should then be rechecked; `rfc2195` stays only if the Discussion still says something about `CRAM-MD5`.

3. **The `smtp://` listener is never used.** No mode connects to it; the program only takes `BoundUrls[1]`. The Discussion's "two servers over one mail store" and "Over Simple Mail Transfer Protocol (SMTP) the same address is accepted and discarded" have no case in this recipe (rubric 3, 4).
   To satisfy: either add a mode and case that send to `team@example.com` over SMTP and show the folder unchanged, or remove the listener, `smtp` from `protocols`, and both sentences.

4. **Two more statements have no case (rubric 4).** "`SurlServerMail` ... reads the store without a client and sets no flag": the message is already `\Seen` when listed, so nothing shows that listing sets no flag. "so the password never crosses the wire": no case records the exchange.
   To satisfy: delete each statement, add a case for it, or, for the second, let it go with finding 2.

5. **The refusal does not say how to loosen it (rubric 7).** Carol is refused because she is not a member, but the Discussion does not say what would let her in.
   To satisfy: say that adding `carol@example.com` to the `team=` entry in `SharedFolders` makes her a member.

6. **Message numbers and UIDs are not told apart (rubric 6, 12).** `STORE 1` and `* SEARCH 1` are message sequence numbers; `;UID=1` is a unique identifier. The solution claim says the search "finds UID 1". With one message the two agree, but a reader who copies this into a fuller folder will be misled.
   To satisfy: say so in the Discussion, as the console and agent recipes do, and reword the claim when the cases are revised.

7. **Exit codes are not explained.** The Discussion does not say that the test exits 0 when the search answers `* SEARCH 1`, or that the other modes exit 1 on purpose and the printed line is what shows the result.
   To satisfy: add those two points.

8. **Acronyms and first use (rubric 9).** URL is never spelled out. CRAM-MD5 is never spelled out. SMTP appears as `smtp://` in the first Discussion paragraph and is spelled out only in the last.
   To satisfy: spell each out at first use, for those that remain after findings 1 to 3.

9. **The Problem asks for "a message delivered to it" (rubric 1, 2).** The recipe appends the message and then shows that delivery to the folder is refused.
   To satisfy: word the Problem as a message put in the folder.
