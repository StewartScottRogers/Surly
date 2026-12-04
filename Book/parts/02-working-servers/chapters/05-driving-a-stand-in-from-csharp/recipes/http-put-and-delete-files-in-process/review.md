<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-put-and-delete-files-in-process

Verdict: send back

Checked against `Book/REVIEW.md`; `verify.py` on windows with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (the 7 original cases passed, then all 8 with the added one); `lint.py` (0 findings); and the Surl README and `Surl.Api` source under `.rel/p23/src`.

## Findings

1. **Blocks acceptance.** The claim of case `hidden-refused` says "A path whose name starts with a dot is never served". That is false: `SurlServerOptions.ServeDotFiles` (`--serve-dot-files`) serves such names, and with it on, `PutAsync("/.env", ...)` is accepted and a client's `GET` is `200`. A reviewer may not change an existing case, and the claim is printed in the recipe's claims block. To satisfy: reword the claim, for example "By default a path whose name starts with a dot is hidden, and PutAsync refuses it with SurlSeedRefusedException, NotPermitted." The case's program and expected output can stay. (`.surl` is the name that is never served, per <<surl-readme>>; claim that only with a case.)
2. The Discussion does not say which loosening option would let a client's own `DELETE` through (rubric 7). In a scratch copy of `files.cs` with `AllowUploads` and `AllowAnonymous` both on, the client's `DELETE` of `hello.txt` was answered `405`, not a success. To satisfy: add a case for what a client's `DELETE` gets with the loosening options on, and one sentence in the Discussion saying so; or, if some configuration does let it delete, show that one instead.

## Minor fixes made

3. Added a missing case, `dot-files-served`: with `ServeDotFiles` on, the put of `/.env` is accepted and the `GET` is `200`. For it, `files.cs` gained the `dot-files` scenario, its header comment line, and `ServeDotFiles = which == "dot-files"` in the options. The existing cases are unchanged.
4. `recipe.adoc`: replaced "is never served ... rather than store a file no client could fetch" with the default refusal and the `ServeDotFiles` option that loosens it.
5. `recipe.adoc`: said that `hello.txt` is served from `options.Files`; it was used without being introduced.
6. `recipe.adoc`: said why the client's `DELETE` is `401` (the secure default wants a login for methods other than `GET` and `HEAD`), citing <<surl-readme>>.
7. `recipe.adoc`: said that the program catches the refusals and still exits `0`.

## Passed

8. The solution does what the Problem asks. The put, delete, overwrite, folder, event and `Absent` claims each match a case.
