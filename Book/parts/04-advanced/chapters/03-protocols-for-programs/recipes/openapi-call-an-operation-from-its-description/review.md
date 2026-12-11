<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: openapi-call-an-operation-from-its-description

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, with `recipe.yml`, `recipe.adoc` and `verified.yml` read in full, and `python3 build/verify.py openapi-call-an-operation-from-its-description` re-run on Windows with the pins in `.rel/p33` (surl 0.1.18, curl 8.23.0): `verified`, all 16 cases pass. No case was changed or added.

1. Items 2 and 11, fixed. The Problem named the answer (`--openapi` and `--operation`), which a reader with this problem does not know yet. It now reads "want to call one of its operations by its operation id, without working out the path, query and body by hand."
2. Item 4, fixed. "Every argument of the form `name=value` after `--openapi` is a parameter" contradicted the `json-body` paragraph, where a `name=value` that names no parameter becomes a body property. It now says each is a parameter or, for an operation with a body, a body property. "after `--openapi`" was dropped: the `one-operation` case puts `id=1` after `--operation`.
3. Item 5, fixed. The Discussion said `--openapi`, `--operation` and `--openapi-server` are all refused in a `-K` configuration file. Only `--openapi` has a case (`not-in-a-config-file`), so the sentence now claims that option alone. A case for each of the other two would let the sentence say all three again.
4. Item 7, fixed. The `401` from `surl` for the `POST` named no way out. The paragraph now points to <<http-accept-uploads>> for letting a client store something.
5. Item 4, fixed. "`findBooks` takes a query parameter" changed to "two query parameters": `author` and `tag` are both in the query.
6. Item 14, fixed. Two Discussion paragraphs ran to 62 words. The server paragraph is split before the trailing-slash sentence, and the value-types paragraph before "A value that is not a literal of that type".
7. Item 12, not fixed (cases are not the reviewer's to change). The case id `other-methods` covers `DELETE` alone; `delete-method` would say what a port must do. The claim itself is specific enough.
8. Not fixed, for the author. `lint.py` reports two See Also links, <<openapi-call-an-operation-from-its-description-in-csharp>> and <<openapi-call-an-operation-from-its-description-from-an-agent>>, that point at no recipe yet. They resolve when those planned recipes are written; until then, publishing this one leaves two dead links.
9. Item 9, fixed. JSON-RPC was not spelled out; it is now "JSON-RPC (JSON Remote Procedure Call)" on first use.
10. Not fixed, for the author. `verified.yml` lists `windows` only, as the `recipe.yml` header says. Linux and macOS runs are still owed.

Items 1, 3, 6, 8, 10 and 13 pass. The Solution does what the Problem asks. Every option has its sentence. Every other acronym (API, YAML, HTTP, URL, JSON) is spelled out on first use. The voice is dry, and the closing paragraphs name JSON-RPC and GraphQL as the nearby alternatives.
