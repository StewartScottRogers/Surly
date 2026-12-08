<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-async-names-06-08-messages-between-services

Verdict: accept

Reviewed by a fresh reviewer lane on 2026-12-08 against the human-readable-csharp skill. Checked with a token diff of every changed line, a scan of every method declaration, and a search of each recipe's recipe.adoc, recipe.yml and review.md for the old names. No fixes were made.

1. All 15 recipes, every changed `*.cs` file: the only change is a rename from `Name` to `NameAsync` on methods the program declares itself, which brings them in line with the skill's naming rule. Apart from the identifiers, no punctuation, string literal, argument or line changed, and the line count is the same (347 lines in, 347 out). Each new `...Async` name has a local declaration that returns `Task` or `Task<T>`, so no Surl or Curl API name was renamed.
2. All 15 recipes, every program: no declared method returns `Task` without the `Async` suffix, and none has the suffix without returning a `Task`. There is no `async void`.
3. All 15 recipes, every program: nothing printed changed. The renamed calls inside `Console.WriteLine($"...{await XAsync(...)}")` sit in interpolation holes, so the printed text stays the same. Each recipe's `verified.yml` from today reads `status: verified` with every case passing.
4. All 15 recipes, recipe.adoc: none of the old method names appears in prose. The names in backticks that do not appear in code are protocol words (`CONNECT`, `PING`, `GET`) or Surl and Curl type and error names (`SurlServerMessages`, `HttpReturnedError`), and those are unchanged. In `kafka-check-a-consumer-saw-every-record/review.md`, "Curl" refers to the product, not the local `CurlAsync` method.
5. All 15 recipes, `#:package` lines: unchanged at `Surly.Surl.Api@0.1.18`, `Surly.Curl.Api@0.4.0-preview.15` and `ModelContextProtocol.Core@2.4.0`. None of these programs uses MSTest, and no test framework was added. Note: the seven `mcp.json` files that show as modified in the `-from-an-agent` recipes (plus `kafka-check-a-consumer-saw-every-record`) differ only in line endings (CRLF). The content is identical, so this review leaves them alone.
