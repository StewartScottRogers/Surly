<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-push-and-pull-through-a-test-registry-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, build-and-deploy.cs and verified.yml, and re-ran `verify.py` on the newest .rel pin (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11): verified, 6 of 6 cases pass. This is a fresh review; the earlier self-review is replaced.
## Findings
1. Fixed (minor, rubric 9): "SHA-256" was not spelled out; now "Secure Hash Algorithm 256 (SHA-256)" on first use in the Solution.
2. Fixed (minor, rubric 4/5): "TLS from the first byte" and "the store is in memory" had no case. Reworded to "speaks TLS" (the trusted-certificate pull proves that) and dropped the in-memory claim, keeping `server.Files` as the test's own hand (the `changed-layer-not-served` case uses it).
3. Fixed (minor, rubric 4/6): the Discussion said an `@sha256:DIGEST` URL is a blob. The `pinned-by-digest` case pulls the manifest that way too. Now says it names content by digest, a blob or the pinned manifest.
4. Not fixed, for the author (rubric 7, minor): the Discussion says `AllowUploads` lets a login push but no case shows the refusal without it, nor a login without upload rights. Add a case or leave the claim as the option's description; it is not a claim about a refusal as written.
5. Fitness (1-3, 8, 10-12): Problem and Solution match; the options used (`SelfSigned`, `Accounts`, `AllowUploads`, `CertificateAuthorityBlob`, `Authentication`) are all explained and needed; the case ids and claims are specific enough to port. Voice is plain. See Also links are pointers only.
No cases were changed or added.
