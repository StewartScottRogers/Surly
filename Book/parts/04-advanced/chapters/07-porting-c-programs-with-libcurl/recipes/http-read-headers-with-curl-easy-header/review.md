<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-read-headers-with-curl-easy-header

Verdict: accept with fixes

Checked against recipe.yml, recipe.adoc, headers.cs and verified.yml; after the fixes below, `lint.py` reports 0 findings and `verify.py` passes 6 of 6 cases on windows with the `.rel/p23` pins (surl 0.1.16, dotnet 11.0.100, Surly.Libcurl 0.4.0-preview.8), 2026-12-05.

## Findings

1. Fixed (rubric 4). "The rest is a line for a line" left out that the port prints a usage message when run with no arguments, which the C listing does not. The Discussion now says so, and reads "line for line". No case runs the port without arguments; the sentence describes the source, and no exit code is claimed for it.
2. Fixed (rubric 5). The Discussion gave the text of the 404 body as `404 Not Found`. The port discards the body and the `not-found` case proves only `Content-Length: 14`. It now says a short text body of 14 bytes.
3. Fixed (rubric 5). "The header API does not care about the status" generalized from one status. It now says only that after a 404 the headers are read through the same calls.
4. Fixed (rubric 9). "API" was used without being spelled out. It is spelled out in the sentence rewritten for finding 3.
5. Fixed (rubric 5). "A connection that fails is `CURLE_COULDNT_CONNECT`, 7" covered every connection failure. The `nothing-listening` case covers a port nothing listens on, and the sentence now says that.
6. Not changed. The C listing is not compiled or run by `verify.py`, and no C compiler was on the path for this review. That the C program and the port give the same answers rests on reading the two side by side and on libcurl's documented `CURLHcode` numbers.

No case was added or changed.
