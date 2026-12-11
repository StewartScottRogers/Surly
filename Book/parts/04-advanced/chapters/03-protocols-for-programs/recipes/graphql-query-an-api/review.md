<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: graphql-query-an-api

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14). The reviewer ran it with Surl v0.1.18 and Curl v0.4.0-preview.17 (`.rel/p33`, Windows only): `lint.py` is clean for this recipe apart from the four planned cross-references, `verify.py graphql-query-an-api` is `verified` with 14 of 14 cases passing, and `build.py --only` renders it.

1. **Item 7, case added.** `surl` refuses the `POST` with `401`, and the Discussion said why but did not name an option that would loosen the refusal. The reviewer tried one by hand: `surl --user alice:s3cret --allow-uploads --directory .` still refuses the logged-in `POST`, this time with `403 Forbidden`. So no option loosens it. **Added** a server `surl-open` on `{{port3}}` and a case `surl-open-still-refuses` (exit 22, `returned error: 403`). Also added `--user`, `--allow-uploads` and `--directory` to `surl-options` and `-u` to `curl-options`, plus a Discussion paragraph saying that no option loosens the refusal. The existing cases are unchanged.
2. **Item 5, fixed.** The Discussion said `--connect-rpc` and `--grpc-web` also replace the body and clash with `--graphql`. Only `--jsonrpc` has a case, so the sentence now names `--jsonrpc` alone. ADR-1262 is still cited.
3. **Items 4 and 5, fixed.** Two claims had no case and no citation, so they were changed:
   - "Some refuse introspection altogether in production" was removed.
   - "Subscriptions … run over WebSocket" now says only that a subscription keeps the connection open for results (citing `graphql-spec`), that `--graphql` does not send one, and points to the WebSocket recipe.
4. **Item 9, fixed.** Spelled out two acronyms on first use: Uniform Resource Locator (URL), and JavaScript Object Notation remote procedure call (JSON-RPC).
5. **Item 2, fixed.** The Problem ended "with `--graphql`", which is the answer and not the reader's words. It now ends "and ask the API to describe its schema."
6. **Item 14, fixed.** Split two long paragraphs:
   - The `errors` paragraph (about 75 words) is now two. The second covers data and errors together and adds that the data goes to standard output and the reason to standard error, which the `error-with-a-path` case shows.
   - The stand-in server paragraph (about 80 words) is now two. Two paragraphs are still a little over 60 words (`--graphql` reading the file, 64; the stand-in, 65). Each holds one idea, so they are left as they are.
7. **Item 8, note for the author, not a defect.** Four cross-references point to recipes that are planned in `editorial/plan.yml` but not written yet: `graphql-query-an-api-in-csharp`, `graphql-query-an-api-from-an-agent`, `jsonrpc-call-a-method` and `ws-subprotocol-speak-a-subprotocol-over-websocket`. The recipe reads alone without them. Lint will stop warning once they exist.
8. **Platforms, note.** Every case has been run on Windows only. Linux and macOS are left for the verifier.

Items 1, 3, 6, 10, 11, 12 and 13 pass as written:
- The Solution is `curl -s` plus two options, and it solves the Problem.
- Every option is explained as it is used here.
- The voice is dry, with no banned words.
- The case ids and claims are specific enough to port from.
- The recipe says when to use JSON-RPC or WebSocket instead.
