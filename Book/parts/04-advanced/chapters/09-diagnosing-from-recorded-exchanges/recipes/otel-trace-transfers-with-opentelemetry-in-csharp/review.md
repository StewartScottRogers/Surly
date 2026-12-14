<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-trace-transfers-with-opentelemetry-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14 and the human-readable C# rules, reading recipe.yml, recipe.adoc, verified.yml, program.cs (with its uncommitted change to the stand-in collector) and the Curl bug report 2026-12-13T2231. `verify.py` run against `.rel/p36` (Surl v0.1.18, Curl v0.4.0-preview.22): verified four times of four, on Windows.

1. Fixed (item 14): the paragraph on what the collector got ran to 64 words. Split after "kind 3, client.", and "Its trace-id" became "The span's trace-id".
2. Fixed (item 10): the advice beginning "So give a parent-id" stood alone after an unrelated sentence. Joined it to the `join` paragraph, before "The program's `join` scenario does this." (57 words).
3. No change needed: the collector now counts an export once it is kept, before it answers, and survives a sender that hangs up. No case was changed or added.
4. Not fixed, for the author: `curl` closes its connection to the collector before reading the whole answer (the bug report above). The Discussion does not say so, and there is no case for it (item 4), so no sentence was added. A reader's own collector may see a failed write; the span is still delivered, per that report.
5. Not fixed, for the author: verified.yml lists only Windows. The failures that prompted the collector change showed in CI on Linux and Windows, so it is not confirmed there until CI runs again.
6. Not fixed, optional: `FreePort` and `StandInCollector.TcpPort` in program.cs are the same code. Passing the port to the collector's constructor would remove one.

Fitness (1 to 3): the Solution does what the Problem states, the Problem is in the reader's words, and `otel-endpoint` is the only extension option used. Acronyms are spelled out on first use (9). When not to use it is present and linked (13). Case ids and claims are specific (11, 12).
