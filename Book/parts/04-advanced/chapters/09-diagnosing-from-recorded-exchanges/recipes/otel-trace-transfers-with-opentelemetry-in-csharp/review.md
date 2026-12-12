<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-trace-transfers-with-opentelemetry-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, verified.yml and program.cs; cross-reference keys and bibliography keys confirmed to exist. verify.py not re-run: verified.yml records all five cases passing, on Windows only.

1. Fixed (items 4, 5): the Discussion said the span holds the full URL, so the query goes to the collector. No case checks the URL attribute, so it was a guess. Removed the paragraph and its advice about secrets. To restore it, add a case that asserts `url.full` in the span, then re-add the paragraph.
2. Fixed (item 14): the `join` paragraph ran to about 70 words. Split into two paragraphs; the advice about giving a parent-id meant for `curl`'s span is now its own paragraph. Wording otherwise unchanged.
3. Fixed (item 4): "which is when a test most wants it" was opinion, not a case. Removed.
4. Not fixed, for the author (item 4): "`curl` makes new ids for the request and marks it sampled" is only shown for the one request in `solution`. It is a restatement of that case, so acceptable.
5. Not fixed, for the author: verified.yml lists only Windows. Per the project's rule the recipe is not published until Linux and macOS pass in CI.

Fitness (1 to 3): the Solution does what the Problem states; the Problem is in the reader's words; `otel-endpoint` is the only option used. Acronyms (OTLP, URL, W3C, JSON) are spelled out on first use (6, 9). Voice is clean (10). When-not-to-use is present and linked (13). Cases carry specific ids and claims (11, 12). Cases were not changed and none were added.
