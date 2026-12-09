<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: abfss-use-a-data-lake-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc, program.cs and verified.yml (all 12 cases pass; pins 0.1.18 and 0.4.0-preview.15 match the `#:package` lines). I did not re-run verify.py.

1. Truth (4, 5): the Discussion said the read-only put is `403 AuthorizationPermissionMismatch`. The `uploads-off` case proves only `403`; only `listing-off` proves the code name. Fixed: put is now "a `403`", listing keeps the code name. Minor fix, made.
2. Truth (5): "`surl` never makes one [a file system]" had no case ("never"). Fixed to what `missing-file-system` proves: the program makes `data` by keeping a file under it, and `nowhere` has none. Minor fix, made.
3. Truth (5): "stop when it disposes them" had no case. Reworded to state what the program does (`await using`). Minor fix, made.
4. Fitness (3), no change: the read-only server and the no-certificate start exist only for refusal cases, but the Discussion explains each and the Problem is still solved by the first server. Acceptable.
5. Truth (7), left as is: the `403` refusals are explained as "off until asked for", naming `AllowUploads` and `ListDirectories`. Satisfied.
6. Reader (8, 9), no change: acronyms are spelled out on first use; the cross-reference to the console recipe is a pointer only.

No cases were changed or added.
