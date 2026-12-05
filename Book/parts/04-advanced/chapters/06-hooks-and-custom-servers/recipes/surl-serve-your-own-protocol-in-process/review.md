<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-serve-your-own-protocol-in-process

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `own-protocol.cs`, the README and XML documentation in the `Surly.Surl.Api` 0.1.16 package, and a fresh `verify.py` run on 2026-12-04 (Windows, .NET 11.0.100, pins in `.rel/p23`): 6 of 6 cases pass.

## Findings

1. Fixed. The Discussion said the drop rule "is `--fault "drop;listener=...;times=1"`". No case runs that word, and the package README says `AdditionalArguments` cannot name a custom scheme, so a reader could not pass it. The sentence now describes the rule, and a new sentence says where a rule for a custom scheme goes, citing `surl-readme`.
2. Fixed. "Enforcing it is the server's own work" claimed more than the `limit` case shows. It now says the enforcing here is `EchoServer`'s code, and that the count includes the line ending, as the program does it.
3. Fixed. The refusal of `http` did not say why it is the default or whether an option changes it (rubric 7). Added: no option loosens it, and a claimed scheme is refused whether or not it is turned on, citing `surl-readme`.

No cases were added or changed. `own-protocol.cs`, `recipe.yml` and the generated files were not edited by hand.
