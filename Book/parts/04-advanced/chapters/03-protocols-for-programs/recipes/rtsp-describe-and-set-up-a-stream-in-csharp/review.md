<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: rtsp-describe-and-set-up-a-stream-in-csharp

Verdict: accept

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md. Files read: `recipe.yml`, `recipe.adoc`, `rtsp-session.cs` and `verified.yml`. I re-ran `python3 Book/build/verify.py rtsp-describe-and-set-up-a-stream-in-csharp` on 2026-12-10 after `source .rel/p33/env.sh` (Surly.Surl.Api 0.1.18, Surly.Curl.Api 0.4.0-preview.17, .NET 11.0.100, Windows). The result was `verified`, all four cases passed, and `verified.yml` did not change. `lint.py` reports nothing for this recipe. I made no fixes and added no case.

1. **Verify passes now, so the earlier send-back is resolved (Truth, items 4 and 5).** `describe-status` passes on Curl.Api 0.4.0-preview.17: `CurlResponse.StatusCode` is 200 for the answer to `DESCRIBE`. The Discussion says "is in", not "should be in". Every claim in the Discussion is a case or a plain restatement of one: the SDP media line and the `;timeout=60` Session header (`solution`), 454 for an ID the server never gave (`unknown-session`), no `Session` header and 454 when the ID is left out (`forgotten-session`), and `application/sdp` with status 200 (`describe-status`).

2. **The title still names a different task from the Problem (Fitness, item 2; Machine, item 11). This does not block the accept.** The title, "Describing and Setting Up an RTSP Stream in C#", is the name in the plan. The Problem and the solution case are about carrying the session ID from `SETUP` to `PLAY`. The recipe's first sentence and its `PLAY` and `TEARDOWN` cases make it findable, and `DESCRIBE` and `SETUP` are both in the Solution, so the title is not wrong, only narrower than the recipe. The author already has the question (Decisions-Inbox 0371: keep the title, or retitle to "Carrying an RTSP Session from SETUP to PLAY in C#"), so I left the title alone.

3. **One explanation in the Discussion has no citation (Truth, item 4). This is minor.** "`CurlClient` makes a new easy handle for each request" is the reason the Discussion gives for `forgotten-session`, and it is part of that case's claim. The case proves what can be seen (a fresh `CurlRequest` without `SessionId` sends no `Session` header). It does not prove the reason, and I found no public Curl.Api document that states it. The sentence is reasonable and goes no further than the test does, so I left it. A future revision could cite the Curl.Api documentation for it once that documentation says so.

4. **Checked and sound.**
   - Fitness (items 1 and 3): the Solution does what the Problem asks and no more. Every option the test sets is needed: `Transport` for `SETUP`, and `RecordExchanges` to read `PLAY`'s `Session` header from the server's side, which is the point of the Problem.
   - Every option is in the Discussion, with what it does here (item 6): `ListenUrls` on port 0, `Files`, `RecordExchanges`, `BoundUrl`, `Request`, `StreamUri`, `Transport`, `SessionId`, `Info.RtspSessionId`, `--filter` and `--no-ansi`.
   - The refusal (item 7): the Discussion gives RFC 2326 as the reason 454 is the default, and says that no `SurlServerOptions` member loosens it, citing the Surl README.
   - Reader (items 8 to 10): the recipe can be read on its own, and its cross-references are pointers. RTSP, SDP, RTP and HTTP are each spelled out on first use. The voice is plain, with no exclamation marks, "simply" or "just".
   - Machine (item 12): the case ids and claims name the API members, statuses and header values exactly, so a port could be written from them.
   - The tests use MSTest, not xUnit. The `#:package` lines match `verified.yml` and the p33 pins.
   - `verified.yml` lists Windows only. The other two platforms are the verifier's job at release, not a finding against the recipe.
