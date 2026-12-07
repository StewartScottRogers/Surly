<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-13-proxies-certificates-and-host-keys

Verdict: accept with fixes

Scope: the nine programs in part 06, chapter 13, read in full against `git diff`. All nine have a `verified.yml` dated 2026-12-07 with every case passing. No `#:package` or `using` line changed. No Surl or Curl API name changed, and there is no MSTest code in these programs. Each `recipe.adoc` names only API types, MCP tools and command-line options, never a program's local names, so the renames leave the prose correct.

1. sftp-keep-a-pinned-host-key-across-restarts-in-csharp, `program.cs`, `StartAndFetch`: the rewrite replaced `keyFile is not null` with a `bool hasKeyFile`. That hides the null check from the compiler, so the author had to add `keyFile!`. **Fixed:** the null checks are back in the original form (`ThrowawayHostKey = keyFile is null`, `if (keyFile is not null)`), and `!` is gone. Behaviour is the same.
2. http-record-what-a-proxy-passed-on, `program.cs`: `RequestsReceivedBy` now runs after the `reasons` branch instead of before it. It only reads `server.Exchanges` and has no side effects, so the output is unchanged. The new `record RecordedRequest` still deconstructs in `foreach ((string head, string status) ...)`. `DidReachOrigin` now evaluates both conditions instead of short-circuiting, which is harmless because both are pure. No change needed.
3. https-trust-a-test-ca-end-to-end-from-an-agent and -in-csharp, `trust-ca.cs`: the trust rules match their originals.
   - Agent: `is not ("no-ca" or "insecure")` matches the old pair of `!=` tests.
   - C#: `shouldTrustTestCa = mode != "no-ca"` keeps the CA in insecure mode, as before.
   - Both: the early returns after a refused SMTPS send are kept (`wasMailSent` / `sent.ExitCode`).

   No change needed. Nit, not fixed: the C# program's `SurlEventQuery` local `annMailboxChanged` reads like a bool.
4. socks5-reach-test-services-through-socks-from-an-agent and -in-csharp, `through-socks.cs`: `DescribePort` checks the ports in the same order as the old nested ternaries. In the C# program, comparing with `int? passivePort` gives the same result as the old `passive.Success && ...` guard. The RFC 1928 offsets in `HostAndPortOf` equal the old `request[4]` arithmetic, including operator precedence. No change needed.
5. http-prove-a-client-uses-its-proxy-from-an-agent and -in-csharp, and sftp-keep-a-pinned-host-key-across-restarts-from-an-agent, `program.cs`:
   - Calls happen in the same order and the output strings are the same.
   - `didEveryRequestUseProxy = headsDirect == 0` is equivalent to the old `atOrigin.Count == proxied`.
   - The sftp scenario `switch` expression returns the same codes as the old `switch` statement.
   - The C# sftp `StartWithNoHostKey` still disposes the server, and its start exception still reaches the outer `catch`.

   They follow the skill. No change needed.
