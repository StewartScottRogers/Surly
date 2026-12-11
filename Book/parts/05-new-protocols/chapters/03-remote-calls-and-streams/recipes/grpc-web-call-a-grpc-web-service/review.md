<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpc-web-call-a-grpc-web-service

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc` and `verified.yml` (status `verified`, all 15 cases `pass`, surl 0.1.18 and curl 8.23.0, Windows only, 2026-12-10), with `build/lint.py` run after the fix. `verify.py` was not re-run: the recipe's cases did not change, and the fix touches prose only.

1. Fixed (item 9). "JSON" in the paragraph that says when to use another recipe was not spelled out. It now reads "JavaScript Object Notation (JSON)". This is the only change.
2. Not fixed, for the author (item 7). `surl`'s HTTP server refuses the `POST` with `401` because it "wants a login", but the Discussion does not name the option that would lift the refusal (`--allow-uploads` with `--user`, or `--allow-anonymous`, as other recipes use them). It does not need to: the point is that `surl` has no gRPC-Web service, and a write would not make it one. What would satisfy the item: one clause saying the loosening options would turn the call into a file write, not a gRPC-Web call, backed by a case. That case would need a fourth server, so this review does not add it.
3. Note (item 5). "`curl` asks for no compression" has no case: the `/echo/Request` answer does not report `grpc-accept-encoding`. The sentence cites <<curl-adr-1132>>, which is enough for the rubric. Reporting that header from the stand-in would change the expected output of three existing cases, so this review leaves it.
4. Note (lint). The See Also points at `grpc-web-call-a-grpc-web-service-in-csharp` and `grpc-web-call-a-grpc-web-service-from-an-agent`, which do not exist yet. Lint reports both. They should resolve when the two sibling recipes are written. If either is dropped, remove its line.
5. Note (platforms). Only Windows has run the cases, as the comment at the head of `recipe.yml` says. This is allowed for a recipe in `new-protocols`, but it has to run on all three platforms before it moves forward (`AI.md`, "To add a protocol").

Everything else passes. The Problem is the reader's and can be found by search. The Solution is the shortest working command (`-s` only). Every Discussion claim restates a case or cites a source. Every option used is explained for this call. The stand-in service and its limits are stated plainly. The recipe says when another recipe fits better (gRPC, Connect). No Discussion paragraph is over 55 words. The voice is dry, with no exclamation marks, "simply" or "just".
