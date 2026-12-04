<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-refuse-an-oversized-request-head-in-csharp

Verdict: send back

Checked against Book/REVIEW.md and the pinned releases in `.rel/p23` (Surly.Surl.Api 0.1.16, Surl release v0.1.16; Surly.Curl.Api 0.4.0-preview.8; dotnet 11.0.100) on windows, 2026-12-04: lint reports 0 findings and `verify.py` passes all 4 cases. Linux and macOS were not run.

## Findings

No fixes were made and no case was added or changed. Only this file was written by hand; `verify.py` wrote `verified.yml`.

1. The Discussion says `SurlServerOptions` has no property for this limit. It has one in the pinned 0.1.16: `MaxRequestHeadBytes` (bytes, or `null` for 100 KiB; `--max-request-head`; below 1 is misuse). The program's comment says the same wrong thing, and the `AdditionalArguments` workaround is not the simplest solution (rubric 3 and 5). I ran a temporary copy of the program with `if (strict) options.MaxRequestHeadBytes = 1024;` in place of the two `Add` calls: all four argument sets printed the expected output and exit codes. To satisfy: use the property in `refuse-big-heads.cs`; rewrite its comment, the Solution sentence and the Discussion; rewrite the `solution` claim in `recipe.yml`, which says "set through AdditionalArguments" and which a reviewer may not change; drop `1k` from the prose or tie it to the console recipe.
2. "The answer is still `431` whatever the request asks for" rests on one request for one file. To satisfy: say only that `hello.txt` being in `Files` does not save the request.
3. "With a 36-byte text body, `431 Request Header Fields Too Large` and a newline": the cases read only the length. To satisfy: add a case that prints the body (for example a third argument, leaving the present cases' output alone), or say only that the body is 36 bytes.
4. "`CurlRequest.Headers` holds the extra headers its request sends, in order": no case shows order. To satisfy: remove "in order".
5. "As `curl` exits `0` for it on the console" and "as `curl -f` would" are not proved here. To satisfy: cite `curl-manual` for `-f` and add it to `references:`, and drop the exit `0` comparison or point to <<http-refuse-an-oversized-request-head>>, which has the case.
6. "`surl` does not keep the connection for another request" is a fair reading of `Connection: close`. No change needed beyond keeping the two together.
7. The Solution says the `Cookie` header is 1,200 bytes long, and the Discussion that the header's length is the first argument. The header value is `session=` followed by that many `x`. To satisfy: say so in both, and in the program's comment.
8. The refusal is not explained as a limit the reader can loosen (rubric 7). To satisfy: say to give `MaxRequestHeadBytes` a larger value, or leave it `null` for surl's 100 KiB default (the property's documentation; `surl --aihelp limits` prints 100k).
9. No source is named for `431`. To satisfy: cite `rfc6585`, spelling out Request for Comments (RFC), and add it to `references:`. Spell out kibibyte (KiB) at its first use.
10. `api-types` and the See Also are sound; the title and Problem answer the search. The 1 KiB boundary is not tested to the byte, and need not be: the head's length depends on the port in `Host`.
