<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-03-01-requiring-a-login

Verdict: accept with fixes

1. http-lock-out-one-account-from-an-agent, lock-out.cs (`ShowEvents`): the ternary sat inside the interpolation (`{(isAccepted ? "accepted" : "refused")}`), where the C# twin names it `verdict`. Fixed: `string verdict = isAccepted ? "accepted" : "refused";` and the line prints `{verdict}`. Output unchanged; re-verified, all 6 cases pass.
2. http-sign-requests-with-aws-sigv4-from-an-agent, sign.cs (`ShowLoginEvents`): same fix as finding 1. Output unchanged; re-verified, all 9 cases pass.
3. All six programs: behaviour and output read the same as before. Every curl argument, MCP tool name, tool argument key, request order and printed string is preserved. The `default-wrong` `is var head ? … : ""` in the agent sign.cs was always true, so making it a plain statement changes nothing. The lock-out agent's rule text is built the same way as before. Local functions moved after `return 0;` in the two in-csharp lock-out and sigv4 programs are still in scope. Each recipe's verified.yml (written after the rewrite) passes every case in recipe.yml.
4. recipe.adoc: the two renames that prose named are carried through: `Show` became `ShowLoginAttempt` (http-accept-basic-only-over-https-in-csharp) and `Faults.Remove(id)` became `Faults.Remove(faultId)` (http-lock-out-one-account-in-csharp). No other recipe.adoc names a renamed identifier.
5. Untouched: `#:package` lines, Surl.Api, Curl.Api and MCP API names, and the tool names used by surl-mcp and curl-mcp. None of these recipes has tests, so MSTest does not apply.
6. Not fixed (nit): http-sign-requests-with-aws-sigv4-in-csharp, sign.cs keeps the literal `"aws:amz:us-east-1:s3"` as `Signed`'s default, while the agent twin names it `UsEastS3Scope`. It reads clearly either way.
