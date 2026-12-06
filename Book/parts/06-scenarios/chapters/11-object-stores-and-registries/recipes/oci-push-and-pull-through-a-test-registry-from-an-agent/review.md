<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-push-and-pull-through-a-test-registry-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, reading recipe.yml, recipe.adoc, push-and-pull.cs and verified.yml (status verified, 5 of 5 cases pass on windows, 2026-12-06, surl-mcp 0.1.16, curl-mcp 0.4.0.0); I did not re-run verify.py.

1. Fixed (minor): "SHA-256" was used without being spelled out (rubric 9). The first use now reads "Secure Hash Algorithm 256-bit (SHA-256) digest"; the third use says "digest" too.
2. Fixed (minor): "The listener is Transport Layer Security (TLS) from the first byte" claimed more than any case shows (rubric 5); no case connects in plain text. Now "The listener speaks Transport Layer Security (TLS)".
3. Not changed: the claim that the registry refuses a manifest naming a blob it does not hold, and that `--allow-uploads` is what lets a login push, have no case here. Both are cased and explained in the sibling recipe `oci-check-an-image-landed`, which the Discussion cites for the first. Acceptable as a pointer (rubric 8); a later revision could cite it for `--allow-uploads` as well (rubric 7).
4. Not changed: "answers as though the blob were not there" for the overwritten layer is the observed result (case changed-layer-not-served); the Discussion does not say why the registry does this, and the case does not show it. It stays as an observation, which is what the Discussion makes it.
5. Fitness checks pass: the Problem is in the reader's words and the Solution is the one program that checks three digests then each blob; every other claim (tag moved, pinned by digest, unknown tag, 404 MANIFEST_UNKNOWN, 404 BLOB_UNKNOWN) has a case with an exact expected output a port could implement from. No exclamation marks, "simply" or "just". The See Also targets exist.
