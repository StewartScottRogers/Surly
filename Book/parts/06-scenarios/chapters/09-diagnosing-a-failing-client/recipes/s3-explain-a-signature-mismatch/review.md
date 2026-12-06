<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-explain-a-signature-mismatch
Verdict: accept with fixes
Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc, explain-signature.cs and verified.yml (verified 2026-12-05 on windows: surl-mcp 0.1.16, curl-mcp 0.4.0.0; solution, secret and right all pass); the cross-referenced recipe keys and the bibliography key were looked up and exist.

1. Fixed (minor): "access key ID" in the Discussion used an unspelled abbreviation; now "access key identifier" (item 9). Other acronyms (S3, TLS, SigV4 written out as Signature Version 4) are spelled out on first use.
2. Fitness (1 to 3): the Problem is the reader's, and the Solution does exactly it: reads the signed request from the record, re-signs under three readings, names the one that matches. The solution client is a hand-rolled signer because curl's own signing never signs the wrong path; the Discussion says so ("an app with its own signer"). No option exists only to pass the test.
3. Truth (4 to 6): every Discussion claim is a case or a restatement of one. The solution case covers the 403, the scope, the signed headers and the three readings; `secret` covers the wrong-secret 403 and "no reading matches"; `right` covers 200 and the match. Every option and tool argument used (`--cert`, `--key`, `--user`, `files`, `-H`, `--connect-to`, `--cacert`, `-w`, `-s`, `-S`, `-u`, `--aws-sigv4`, `wait_for_event`, `get_exchanges`) appears with what it does here.
4. Item 7 (refusals): the Discussion says the answer alone does not say which part failed, but not why the server gives one undifferentiated `403` or whether any surl option loosens it. `surl --help` shows no signature-checking switch beyond `--user`, so nothing to cite, and I added no case. Not blocking; if the author wants it, add a case, then a sentence. Related: the old review noted surl's `SignatureDoesNotMatch` body carries no CanonicalRequest or StringToSign as Amazon's does; the prose rightly does not claim it.
5. Item 5: "the record holds them decrypted" is shown by the program reading plaintext request heads from `chunks`, so it is supported, but only for this TLS case; the wording does not generalise.
6. Reader (8 to 10): readable alone; See Also entries are pointers (all four keys exist). Voice is plain and dry; no exclamation marks, "simply" or "just".
7. Machine (11, 12): the Problem sentence is enough for an index decision. Case ids are specific and the expected stdout pins the diagnosis lines, so a port can implement from them. One gap: the claim of the `path` case is long; acceptable.

No cases changed or added.
