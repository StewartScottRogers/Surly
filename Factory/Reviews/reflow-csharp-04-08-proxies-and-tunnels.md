<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-04-08-proxies-and-tunnels

Verdict: accept

Scope: the fourteen programs below. Each was read against the human-readable-csharp skill, its old version (`git diff`), its recipe.yml expectations and its recipe.adoc. Every recipe has a `verified.yml` dated 2026-12-07, written after the `.cs` was last changed, with every case `pass` (Windows). No fixes were made. The nits below are left as they are, because each one is cosmetic and changing it would make the fresh verification stale.

1. http-fail-a-proxy-tunnel-from-an-agent, `tunnel-refused.cs`. Accept. `which` is now `scenario`. The two host starts are folded into `StartHost`. The `codes`/`forced` branch moved to `RunCurlTool` and still prints standard output for `codes` and trimmed standard error for `forced`. `DescribeTransfer` keeps both line formats. `seen` still prints the `fault_applied` lines and then the exchange count at the https origin. Early returns and the exit code are unchanged.

2. http-fail-a-proxy-tunnel-in-csharp, `tunnel-refused.cs`. Accept. `Fetch` returns the same status-and-body line or `CurlException` line. `seen` still stops the server before it reads the `by fault rule` log line and counts the exchanges at `secureOriginUrl`.

3. http-require-a-proxy-login-from-an-agent, `proxy-login.cs`. Accept. `Curl` became `RunCurl`, and `Offer` became `DescribeOffer`, which now uses a guard clause and `algorithmMarker.Length` in place of the literal 10. The output is the same. `no-login` and `basic-http` share `TransferThroughProxy` and pass the same proxy URLs as before. In `events`, the proxy is still read before the origin. recipe.adoc names only tool and field names, and those are unchanged.

4. http-require-a-proxy-login-in-csharp, `proxy-login.cs`. Accept. The result tuple became `record ProxiedAnswer(Status, Text, Offers)`, declared after the top-level statements. Every `switch` case calls `Fetch` with the same proxy, login, method and label. `Show` prints the same line. `ShowJudgedLogins` keeps the `{Scheme} {Mechanism} {Account}: accepted|refused` format. `FindEvents`, `SurlEventQuery`, `SurlEventKind.LoginJudged` and `LoginJudgedEvent` are still the names recipe.adoc uses.

5. http-run-a-test-proxy-from-an-agent, `run-a-proxy.cs`. Accept. The wait loop moved to `WaitForWholeRequestHeads` and keeps the same 10 s deadline, 100 ms delay and whole-head test. `server_id` is now read once at the top, even for `every-origin`, where it was not read before. The answer always carries it, so nothing changes. The exit code is still 1 on a tool error.

6. http-run-a-test-proxy-in-csharp, `run-a-proxy.cs`. Accept. The `allowed`/`every-origin` arguments are now a `switch` expression that adds the same words in the same order. `FetchAndShow` returns false where the old code returned 1 from its `catch`, and the caller still returns 1. The `Via:` and `Proxy-Connection:` filter is unchanged.

7. https-run-an-https-proxy-from-an-agent, `https-proxy.cs`. Accept. `TransferFields` picks the secure origin for exactly `both`, `swapped` and `origin-unchecked`, as the old `switch` did, and sets the same `proxyCaFile`/`caFile`/`insecure` fields. The success line still has no `tool error`, and the failure line still has it. `IsReceivedText` keeps the `received` and `text` test.

8. https-run-an-https-proxy-in-csharp, `https-proxy.cs`. Accept. The trust variables were renamed (`trustsProxyCertificate`, `trustsOriginCertificate`, `skipsCheck`, `trustsNothing`). The scenario table maps to the same pairs. The `no-certificate` path is now a `static` local function and prints the same two possible lines. The CurlException line still has no message, as before.

9. https-tunnel-through-a-proxy-from-an-agent, `tunnel.cs`. Accept. `Transfer` still prints the last line of the failure text. `HasAnswered`, `ChunkText` and `FirstLineInDirection` match the old lambdas. Nit: `DescribeExchange` returns `void` and prints, while `Describe*` in the sibling programs returns a string, so `ShowExchange` would match better. Nit: `tunnelChunks` is built but the printed total is still `chunks.Count - 2`. That preserves the old output exactly, but `tunnelChunks.Count` would read better.

10. https-tunnel-through-a-proxy-in-csharp, `tunnel.cs`. Accept. On a `CurlException` the program still prints and exits 0 without the `seen` lines: `hasFetched` now gates them. `TrustFor` gives the origin `server.pem` unless the case is `untrusted`, and gives the proxy `server.pem` only for `https-proxy`, as before. The wait condition, the `Single` lookups and the `#N` log-line filter are unchanged.

11. socks5-relay-through-a-socks-proxy-from-an-agent, `socks.cs`. Accept. The chunk tuple became `record RecordedChunk(IsSent, IsText, Bytes)`. `HasSettled`, `IsSocksRequest` and `DescribeWhatWasAsked` keep the old tests: `FindLastIndex` of -1 still skips nothing, and the address-type `switch` still yields `3`, then `1`, then the fallback. The exit code is printed as an `int`, which gives the same text as the raw `JsonElement`. Nit: `DescribeSocksExchange` prints rather than returns, the same naming mismatch as finding 9. Nit: the comment above `IsSocksRequest` ends "its reply is the next sent chunk", which describes code in `DescribeSocksExchange`.

12. socks5-relay-through-a-socks-proxy-in-csharp, `socks.cs`. Accept. `doesServerHaveAccount` and `shouldClientLogIn` name the two old `is` tests, and their case lists are the same. The proxy scheme, target URL, `Resolve` entry and log-line filter are unchanged.

13. socks5-require-a-socks-login-from-an-agent, `socks-login.cs`. Accept. `mode`/`login` became `serverMode`/`loginKind`. The chunk tuple became `record SocksChunk(IsSent, Bytes)`. The three sections (fetch, `login_judged`, replies) run in the same order and print the same lines, including `login_judged: none`.

14. socks5-require-a-socks-login-in-csharp, `socks-login.cs`. Accept. The long `Where` condition became `IsAboutTheLogin`, with the same five tests. The log lines are still trimmed before both the filter and the `socks-pw` check.

General: no Surl or Curl API name, MCP tool name, field name, `#:package` line, `using` line or MSTest usage changed. No recipe.adoc names a local variable that was renamed; the backticked names in all fourteen are API, tool, field or protocol names that are still present. The skill is met throughout. Names state domain intent (`scenario`, `proxyUrl`, `secureOriginUrl`, `judgedLogin`). `var` appears only beside `new`. Branches are guard clauses with early returns. LINQ chains put one operation per line. Booleans read as questions. The comments that remain explain why. The other changed files (`mcp.json`, `run.ps1`, `run.sh`) differ only in line endings and are not in `git status`.
