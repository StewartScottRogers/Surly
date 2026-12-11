<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: connect-rpc-call-a-connect-service

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, with `lint.py` (passes; two "yet" notes only) and `verify.py connect-rpc-call-a-connect-service` re-run on Windows with the p33 pins (Surl 0.1.18, Curl v0.4.0-preview.17): verified, 14 of 14 cases pass.

1. Item 14, fixed. Three Discussion paragraphs ran past 60 words (67, 84 and 66). Each is split at its natural seam: the call-type paragraph before "A server-streaming method", the streaming-data paragraph before "`-d @names.json`", and the failure paragraph after the "Error Codes" citation. Every paragraph is now 60 words or fewer. No wording changed in the split.
2. Item 5, fixed. "A streaming reply always has the status `200`" claimed more than the one case shows. It now reads "A failed streaming call here still comes back with the status `200`", which is what `stream-error-fails` proves.
3. Item 4, fixed. "and every Connect server accepts JSON" had no case and no citation behind it. Removed. The rest of that sentence, that `curl` has no schema to build a Protocol Buffers message from, stands.
4. Item 8, no change. See Also points at `connect-rpc-call-a-connect-service-in-csharp` and `connect-rpc-call-a-connect-service-from-an-agent`, which are not written yet. They are planned (Backlog tasks 0442 and 0486), and lint reports them as "yet" notes, not errors. The links resolve once those recipes land. If either task is dropped, remove its line.
5. Items 1 to 3, 6, 7 and 9 to 13 hold. The Solution does exactly the Problem: one unary call and one server-streaming call, with only `-s` added. Every option used is explained as it acts here. The `surl` refusal (`401` to a `POST` it takes as a write) is explained, and the Discussion says no `surl` option would make it a Connect server. JSON, RPC, HTTP and URL are spelled out on first use. The voice has no "just", "simply" or exclamation marks. The case ids and claims carry the exact headers, envelope bytes, exit codes and error texts a port would need. The when-not-to-use paragraph names gRPC and JSON-RPC with links.
6. Note for the author, no change. `verified.yml` records Windows only. Before the recipe leaves Part 5, it needs Linux and macOS runs (AI.md, "To add a protocol").

No cases were changed or added.
