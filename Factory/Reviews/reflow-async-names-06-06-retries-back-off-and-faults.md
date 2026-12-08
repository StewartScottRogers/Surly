<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-06-retries-back-off-and-faults

Verdict: accept

Scope: the 24 recipes in Book/parts/06-scenarios/chapters/06-retries-back-off-and-faults/recipes, one changed program each (24 `.cs` files, 288 lines in, 288 out). No other file in these folders changed. Reviewer made no fixes.

1. All 24 recipes, every `.cs` file: each changed line differs from the line it replaces only by the suffix `Async` added to an identifier. The check was a character diff of each removed/added pair. Nothing else in the code moved, so behaviour is unchanged.
2. All 24 recipes: every renamed identifier is a local function declared in the same file, `async Task`/`Task<T>`. Each declaration and each of its calls was renamed together. No call to the old name is left, so every program still compiles. No Surl, Curl or ModelContextProtocol API name was touched; names such as `SendAsync` in smtp-resend-after-a-dropped-connection-* and `CallSurlAsync` in the agent recipes are the recipes' own local functions.
3. All 24 recipes: no Task- or ValueTask-returning local function is left without the `Async` suffix. The renames follow the skill's naming rule and C# convention, and they do not conflict with its other rules.
4. Output: no method name reaches stdout. There is no `nameof` or `CallerMemberName`, and the renamed calls inside interpolated strings print only their results. Examples are http-fail-only-the-third-request/program.cs:75 and :136, smtp-resend-after-a-dropped-connection-from-an-agent/resend.cs:58 and :80, smtp-resend-after-a-dropped-connection-in-csharp/resend.cs:66 and :77, and surl-count-the-faults-that-fired/count-faults.cs:79 and :90. The expectations in recipe.yml still hold.
5. recipe.adoc, recipe.yml and any `.md` file in each folder: none names an old, pre-rename function, so the prose still matches the programs. None of these files changed.
6. Packages and tests: the `#:package` lines are unchanged: ModelContextProtocol.Core@2.4.0 ×11, Surly.Curl.Api@0.4.0-preview.15 ×13 and Surly.Surl.Api@0.1.18 ×13. No MSTest attribute changed, and no xUnit appears anywhere.
7. Note, no action needed. smtp-catch-a-duplicate-from-a-lost-reply-from-an-agent/lost-reply.cs `PrintWhatEachExchangeSentAfterThe354Async` and smtp-chaos-test-a-mail-sender/chaos.cs `CountBytesSentUpToThe354Async` now put "354" right before "Async". This is still clear and follows the rule, so it was left as it is.
