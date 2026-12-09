<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4a-let-the-proxy-resolve-the-name-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md, Book/AI.md, and recipe.yml, recipe.adoc, socks4a.cs and verified.yml; `verify.py` re-run against the newest `.rel/p*` pins: verified (all three cases pass).

1. Fitness (1-3): the Problem is the reader's, the Solution is the one `CurlClient` with a `socks4a://` proxy fetching `localhost` by name, and the options used are the minimum. `Resolve` and `Timeout` are in the program; `Resolve` is needed by the two extra cases, and `Timeout` is a stated ceiling. No change.
2. Truth (4-5), minor, fixed: the Discussion said the server "connects only to loopback origins" as a flat fact, and that the request "is plain HTTP" between client and origin. Neither has a case. I reworded the first to "is documented to" with the existing `surl-readme` citation, and noted that no case tries a non-loopback name. I reworded the second to say the request is an HTTP request that SOCKS carries, which the solution case shows (status 200 and the body). The cases are untouched. If the author wants the loopback claim as a proven fact, a case with a name resolving to a non-loopback address would be needed.
3. Truth (6-7): every option used (`Proxy`, `Resolve`, `Timeout`, `ListenUrls`, `Files`, `BoundUrls`, `Log`, `LogLevel`) appears with its role here. The refusal (5B, `HostNotFound`, `CurlException` 97 Proxy, message ending `(91)`) has a case, and the Discussion says why: the server cannot resolve a name only the client knows. 91 is 0x5B, correct.
4. Reader (8-10): readable alone; SOCKS, SOCKS4a, HTTP and IP are spelled out on first use. No exclamation marks, "simply" or "just". Voice is right.
5. Machine (11-12): the Problem and title decide relevance from the index. Case ids and claims name exact log lines and exit values, enough for a port.
