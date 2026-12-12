<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: connect-rpc-call-a-connect-service-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs, connect-server.py and verified.yml (all six cases pass, 2026-12-11, Surly.Curl.Api 0.4.0-preview.19). I did not re-run verify. lint.py reports no finding for this recipe.

1. Fitness (1 to 3): the Problem is a C# test calling a Connect service with JSON and reading each reply. The Solution does exactly that, with `--connect-rpc` as an extension option. It is the simplest route: no option exists only to pass the test. No finding.
2. Truth (4 to 7): every Discussion claim maps to a case (`solution`, `what-is-sent`, `unary-error-is-a-response`, `stream-error-throws`, `stream-without-end`, `bad-call-type`), except the following. Each is cited or hedged, so I left them:
   - "Curl.Api speaks only the JSON codec... shows nothing of the end-of-stream metadata" rests on curl-adr-1139 alone, with no case.
   - "`surl` has no Connect server" rests on surl-readme alone.
   - "The console `curl` turns a missing `-d` into `{}`" has no case in this recipe. The recipe says so, and it points to the console twin.
3. Reader (8 to 10): the recipe stands alone. JSON, RPC, HTTP and URL are spelled out on first use. I found no exclamation marks, "simply" or "just". The cross-references (`connect-rpc-call-a-connect-service`, `-from-an-agent`, `grpc-read-a-server-stream-in-csharp`) all exist. Item 13 is met: the Discussion names the console recipe and the gRPC recipe as the alternatives.
4. Machine (11, 12): the Problem is specific enough to decide from the index. The case claims name the status, header, flag and exception code, so a port could implement from them.
5. Item 14 (minor fix, made by me): six Discussion paragraphs ran over 60 words or held two ideas. I split them in recipe.adoc without changing any word:
   - The `CurlClient` paragraph became unary, then streaming, then the echo procedures.
   - The failed-streaming paragraph became the status 200 and code 22 case, then code 8, then code 2.
   - The "no `Surl.Api` server" paragraph became the claim about `surl`, then the stand-in, then its procedures.
6. Cases: I added none and changed none.
