<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel-in-csharp

Verdict: accept with fixes

Checked against Surly.Surl.Api 0.1.17 and Surly.Curl.Api 0.4.0-preview.13 on dotnet 11.0.100 (p29 environment), windows, 2026-12-07: `verify.py` on this recipe, verified, 6 of 6 cases pass; `lint.py` after the fixes, 0 findings; `build.py --only` after the fixes, rendered. The prose was read against `recipe.yml`, `parallel.cs` and `REVIEW.md`.

## Findings

1. Fixed. HTTP was never named or spelled out in the prose, and the Problem did not say which protocol the files come over (rubric 2, 9, 11). The Problem now reads "over HTTP (Hypertext Transfer Protocol)".
2. Fixed. SHA-256 appears unexpanded in the generated claims block, from the claim of case `solution` (rubric 9). The Discussion now names it on first use, "SHA-256 (Secure Hash Algorithm 2, 256-bit)", before the claims block. The case was not changed.
3. Left, carried from the 2026-12-05 review. The claim of case `no-cap` says the client opens a connection for each concurrent request. The case proves the 503s and the missing files, not that part: the uncapped run prints no connection count. The Discussion does not repeat the claim, so no prose is untrue. To satisfy it: print the connection count for the uncapped run and check it is above 8, or narrow the claim to the 503s and the missing files.
4. Left, carried from the 2026-12-05 review. The pattern of case `a-503-does-not-throw` accepts a 503 count of 0, so on its own it does not show that a 503 came back without an exception (rubric 12). A port reading this case alone could pass it with no 503 at all. To satisfy it: require `503 Service Unavailable: [1-9]\d*` in the pattern.
5. Left, minor. The Discussion's reason a cap of 8 can still meet a `503` ("any connection the client replaces has to reach the server after the server has finished counting the old one") is a mechanism no case shows; case `equal-cap-fills-the-limit` checks only the connection counts. The sentence is framed as why that case claims nothing about statuses, which is fair, but it is an explanation, not a proven result (rubric 4). To satisfy it: mark it as the likely cause, or drop it and keep "Whether that happens depends on timing".

The fixes are to wording only. No case was added or changed. Findings 3 and 4 need a change to an existing case or to what the program prints, and a reviewer may not make that. The stated defaults (`MaxConnectionsPerAddress` 100, `MaxConnectionsPerHost` 0, meaning no limit) rest on the packages' XML documentation, as the earlier review checked. Fitness, voice and standalone reading pass: the Solution does what the Problem asks, the options used are each explained for this program, the 503 refusal says why it is the default and which setting loosens it, and there is no "simply", "just" or exclamation mark.
