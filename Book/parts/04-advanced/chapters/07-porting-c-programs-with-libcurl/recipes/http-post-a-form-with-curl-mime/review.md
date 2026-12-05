<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-post-a-form-with-curl-mime

Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, post-form.cs and verified.yml, and by `verify.py` with the pins in `.rel/p23` (surl 0.1.16, Surly.Libcurl 0.4.0-preview.8, dotnet 11.0.100): 8 of 8 cases pass on windows. The C program in the Discussion was read, not compiled or run. Linux and macOS were not run.

## Findings

All fixed by the reviewer.

1. Added case `refused-post` (a missing case): the Discussion claimed the `405 Method Not Allowed` status line and `Allow: GET, HEAD`, and no case read either from the server.
2. Added case `one-post` (a missing case): "before anything is sent" for the unreadable file had only the exit code behind it. The trace holds one `POST /reports` after all earlier cases.
3. "The trace shows the port sent what the C program sends" claimed a comparison no case makes. Now "The trace shows what the port sent".
4. "It is random per transfer" had no case. Now says to leave the boundary out because libcurl chooses it.
5. The `401` without `--allow-anonymous` and the start-up warning had no case. Both sentences removed. Both behaviours were seen in a manual run on surl 0.1.16.
6. Rubric 7: the Discussion did not say why the refusal is the default or which loosening option bears on it. Added, with `--allow-uploads` as `surl --help` describes it. A manual run with it still answered `405` to this POST, with `PUT` added to `Allow`; no case covers that, and the Discussion does not claim it.
7. Rubric 6: `CurlOption.Url` and `CurlOption.Writefunction` were not both named with what they do here. Added.
8. "Once a request is read, a POST is answered 405" stated a general order of events. Narrowed to "this POST". In the manual run with `--allow-uploads`, surl answered before it received the body.

## Left as is

- The earlier self-review's concern stands: the cases pass on windows only, and an early close on the `405` could behave differently on Linux or macOS. Watch CI.
