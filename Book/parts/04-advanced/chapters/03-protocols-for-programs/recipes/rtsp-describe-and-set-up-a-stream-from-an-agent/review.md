<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: rtsp-describe-and-set-up-a-stream-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` and `Book/AI.md`. I read `recipe.yml`, `recipe.adoc`, `describe-and-set-up.cs`, `mcp.json` and `verified.yml`, and Surl's ADR-0074 at tag v0.1.18 (decision 5), the source `<<surl-adr-0074>>` cites. I re-ran `verify.py` on Windows on the `.rel/p33` pin (Surl v0.1.18, Curl v0.4.0-preview.17, the commits in `build/pins.yml`): `verified`, and all 6 cases pass. `lint.py` reports 0 findings after my fix. The earlier review sent this recipe back twice. Both of those findings are now resolved:

1. Resolved (rubrics 1 and 3, earlier finding 1): the `solution` case's `SETUP` now asks for `RTP/AVP/TCP;unicast;interleaved=0-1` and gets `200`, so a reader who runs the Solution has set up a stream. The UDP request and its `461` have their own case, `udp-refused`. The Discussion says which case shows which.
2. Resolved (rubric 7, earlier finding 2): the Discussion now says that no option of the RTSP server turns UDP on, so no `start_server` argument can. It gives the reason (libcurl reads RTP only interleaved) and cites `<<surl-adr-0074>>`. I checked that ADR at v0.1.18, decision 5. It says the first alternative that is `RTP/AVP/TCP` and not `multicast` is taken, and anything else is `461 Unsupported Transport`, unconditionally, because "libcurl's receive reads only interleaved data". The claim and the citation match.
3. Fixed (rubric 1, a minor one): the Discussion said the session description is "what the stream offers, and what the agent reports". The Problem asks the agent to report what the stream offers, but the Solution's `walk` run prints only statuses and request lines. The session description is printed only by the `description` case. I changed the sentence to say so: the agent reports it from the body of the `DESCRIBE` answer, as the `description` case does, and the `walk` run prints only each answer's status and request line. The author may prefer to have `walk` print the media line too, so the Solution itself does all the Problem asks. That would change a case, so I left it alone. It does not block acceptance.
4. Note (rubric 4), no change: "whose Real-time Transport Protocol (RTP) payloads are the file's bytes" has no case and cites `<<surl-readme>>`. The earlier review found that the README packaged in the pinned tools says nothing about RTSP. ADR-0074 is a firmer source. Its bibliography entry is narrowed to decision 5, though, so I did not switch the citation. Nothing in this recipe depends on the payload bytes.

Also checked, with no change needed:

- Rubrics 2 and 11: the Problem is one sentence, in the reader's terms. The title names both what is done and the surface. Together they are enough to pick this recipe from the index.
- Rubrics 4 and 5: every other claim restates a case: the three statuses and `effectiveMethod`s, the three request lines with `OPTIONS *`, the session description, the `Session` and `Transport` headers, the `461`, the `PLAY` refusal with no exchange, and `transfer`'s own description of `method`. The untested methods (`PAUSE`, `TEARDOWN`, `RECORD`) are attributed to the refusal's text and the schema text, and the Discussion says only `PLAY` is tried. "Whatever it is started with" and multicast rest on the ADR citation.
- Rubric 6: every field and option is said with what it does here: `url`, `method`, `headers` (`Accept`, `Transport`), `listen_urls` with port 0, `files`, the two `*_ROOT` variables, `get_exchanges`, `statusCode`, `info.effectiveMethod`, `IsError` and `failure.kind`.
- Rubric 8: the four cross-references exist (`rtsp-describe-and-set-up-a-stream`, `-in-csharp`, `rtsp-play-a-stream-with-libcurl`, `http-see-what-the-client-sent-from-an-agent`). Each is a pointer, not a prerequisite.
- Rubric 9: AI, RTSP, MCP, SDK, URL, URI, SDP, JSON, RTP, UDP and RFC are spelled out on first use.
- Rubric 10: the voice is dry, with no exclamation marks and no "simply" or "just".
- Rubric 12: the case ids are specific, and the claims pin exact request lines, statuses, header shapes (16 upper-case hexadecimal digits, `;timeout=60`, `ssrc`), the whole session description and the refusal's text. A port could implement from them.
- `mcp.json` pins `Surly.Curl.Mcp@0.4.0-preview.17` and `Surly.Surl.Mcp@0.1.18`, which matches `build/pins.yml`.
- No case was added or changed. The recipe is verified on Windows only. Linux and macOS come with the next whole-book verify.
