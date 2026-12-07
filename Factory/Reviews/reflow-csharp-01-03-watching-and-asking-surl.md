<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-01-03-watching-and-asking-surl

Verdict: accept with fixes

Scope: the four programs below and the one changed line of a recipe.adoc. Each was read against the human-readable-csharp skill, its diff from HEAD, its recipe.yml cases and its recipe.adoc. After the reviewer's fixes, `verify.py --no-write` against the pinned builds (`.rel/p28`) reports all four recipes verified, every case. The `mcp.json` files that show as modified differ from HEAD only in line endings (`git diff --ignore-all-space` is empty). Neither the author nor the reviewer touched them.

Fixes made by the reviewer:

- F1. All four programs: `var waited = Stopwatch.StartNew();` became `Stopwatch waited = Stopwatch.StartNew();`. The skill allows `var` only when the right-hand side is a constructor that shows the type. A factory method call does not.
- F2. http-see-both-sides-of-a-request-in-csharp, `both-sides.cs`: `bool isBody = !...; if (isBody)` became `bool isHead = ...; if (!isHead)`. It now matches the agent sibling's `PrintChunkIfHead` and the method's own name.
- F3. http-see-both-sides-of-a-request-from-an-agent, `both-sides.cs`: in `PrintLoginVerdictsAsync`, the ternary inside the interpolation moved out into `string verdict`. It now reads like the other side labels in the file (`side`, `direction`).

Findings:

1. http-check-headers-reach-the-server-from-an-agent, `check-headers.cs`: behaviour unchanged.
   - Hosts, `start_server` arguments, header order and values, `sendEmpty` and `userAgent` all match the old code for each case.
   - The `(JsonNode)` casts were dropped. `JsonArray.Add<T>` passes a `JsonNode` through unchanged, and the `repeated-header` and `empty-accept-removes` cases pass.
   - The polling loop keeps the 100 ms spacing, the 10 s cap, `after_exchange_id` 0, and the "ends with reply and two identical answers" test. The old `after` parameter, always 0, was removed.
   - `EndsWithReply` changed from property patterns to guard clauses with the same result.
   - Output lines and exit code are unchanged. recipe.adoc names no renamed identifier.
2. http-check-headers-reach-the-server-in-csharp, `check-headers.cs` and `recipe.adoc`: behaviour unchanged.
   - Headers are built in the same order: the key used to be inserted at index 0, and is now added first.
   - `EmptyHeaders` and `RemovedHeaders` are set for the same cases.
   - Every head is still printed: the pass flag is gathered with no short-circuit. `Accept` is still counted but not required.
   - The wait keeps the old condition.
   - recipe.adoc: `Build` became `BuildRequest`, which matches the code. Every other name the prose uses is still present.
3. http-see-both-sides-of-a-request-from-an-agent, `both-sides.cs`: behaviour unchanged.
   - The server and curl arguments are in the same order for each case, and the output sections are in the same order.
   - `verbose[0] == '>'` became `StartsWith('>')`. This is equivalent because only lines starting with `> ` or `< ` pass the filter.
   - Tool and field names are untouched, and recipe.adoc needed no change.
4. http-see-both-sides-of-a-request-in-csharp, `both-sides.cs`: behaviour unchanged.
   - `var server` became `SurlServer server`, still without `await using`, as before.
   - `BuildUpload` builds the same `PUT` and adds the same Digest login unless the case is `no-login`.
   - The log is read after `StopAsync`, with the same three filters.
   - Every API name in recipe.adoc is still in the code.
5. All four: no Surl or Curl API name, MCP tool or field name, `#:package` line or header comment changed, and there is no xUnit.
   - Names state intent: `scenario`, `workingFolder`, `serverId`, `requestHead`.
   - Booleans read as questions.
   - Guard clauses replace `continue` and the pattern chains, and nesting stays at two levels or fewer.
   - LINQ chains put one operation per line.
   - The comments that remain say why.
   - One nit, left as is: in the C# check-headers test, `if (!didThisHeadPass) { didEveryHeaderArriveOnce = false; }` is a running flag. A LINQ `All` would short-circuit and skip printing later heads, so the loop has to stay.
