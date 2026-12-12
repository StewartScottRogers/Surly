<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpc-web-call-a-grpc-web-service-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs, the generated solution and verified.yml (all seven cases `pass`, Windows only, Surly.Curl.Api 0.4.0-preview.19). I did not re-run verify.py; the recorded run is today's. Cross-reference targets and bibliography keys all exist.

1. Fixed (item 4): the Discussion said Surl's gRPC server answers a gRPC-Web call with `grpc-status 12` and its HTTP server takes the `POST` as a write. No case backs either claim; they are guesses. I cut the paragraph to "`surl` and `Surl.Api` have no gRPC-Web service, so they are not in this recipe", which the recipe.yml header comment supports.
2. Fixed (item 14): four Discussion paragraphs ran past 60 words (the gRPC introduction, the request-message paragraph, the non-zero status paragraph, the Surl paragraph). Each is now split at its second idea. No wording changed except finding 1.
3. Fixed (item 9): "HTTP" was used before it was spelled out (only "HTTP/2" was). First use now reads "Hypertext Transfer Protocol (HTTP) version 2 (HTTP/2)".
4. Not fixed, for the author (items 4 and 12): the claims in `what-is-sent` and `plain-post-is-not-framed` say the request is a `POST`, but the program's output never shows the method; the stand-in service answers any method. A port could send a `GET` and pass. Have the program add `context.Request.HttpMethod` to the `service saw:` line and put `POST` in the expected stdout of the solution, `what-is-sent`, and `plain-post-is-not-framed`. I did not change the cases or program.
5. Not fixed (item 5): "Any other status makes `SendAsync` throw" generalizes from statuses 3 and 12, tested in two cases. Either cite the gRPC status-code list or say "a non-zero status, such as 3 or 12". Minor.
6. Not fixed (code comment): the usage line in program.cs lists a `sent` scenario that does not exist; it falls through to the default. The `what-is-sent` case uses `greet`. Minor.
7. Noted: verified on Windows only. The recipe.yml header says so; the status will need the Linux and macOS runs before the recipe leaves `new-protocols`.

Fitness (1 to 3), reader (8, 10, 13) and machine (11) pass. The Problem is in the reader's words, the title and first sentence would be found by a search for gRPC-Web in C#, the one option used is explained, and the recipe names the shell, agent and gRPC alternatives. No exclamation marks, "simply" or "just".
