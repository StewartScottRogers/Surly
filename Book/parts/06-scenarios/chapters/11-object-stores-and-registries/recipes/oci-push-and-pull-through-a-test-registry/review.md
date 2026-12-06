<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-push-and-pull-through-a-test-registry
Verdict: accept with fixes
Checked against Book/REVIEW.md and Book/AI.md, with `verify.py` re-run on the pinned .rel/p26 programs (surl 0.1.16, curl 8.23.0): 7 of 7 cases pass on windows. Reviewer is a fresh run; the cases were not changed or added.
## Findings
1. Fitness (1-3): the Problem is the reader's, one sentence, and the Solution answers it with one push `curl` and the deploy script. Options used are all needed; nothing is there only to pass the test. No change.
2. Fixed (rubric 9): "POSIX" and "SHA-256" were not spelled out on first use; now Portable Operating System Interface (POSIX) and Secure Hash Algorithm 256-bit (SHA-256).
3. Fixed (rubric 4, 5, 7): three Discussion claims had no case in this recipe: that without `--allow-uploads` the token grants pulls only, that the listener is TLS "from the first byte", and that "the order matters" because the registry refuses a manifest naming a missing blob. I reworded each to say only what this recipe shows, and pointed to `oci-push-and-pull-an-image`, whose cases `uploads-off`, `needs-a-certificate` and `manifest-needs-its-blobs` hold them. Cross-references are pointers; the recipe still reads alone.
4. Not changed, for the author: the refusal for a missing `--allow-uploads` is not a case here. Adding a second `surl` without the option and a case that expects the 403 would let this recipe carry rubric item 7 itself; I judged that beyond a minor fix.
5. Machine (11, 12): case ids and claims are specific, with digests and byte sizes; a port could implement from them. `verified.yml` lists windows only; Linux and macOS are pending, not a recipe fault.
6. Voice (10): no exclamation marks, "simply" or "just"; dry and plain.
