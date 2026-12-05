<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-skip-unchanged-files-with-etags

Verdict: accept with fixes

Checked against REVIEW.md, with surl 0.1.16 and curl 8.22.0 from the pins in `.rel/p23`, windows, 2026-12-05: `verify.py` passed the author's 10 cases before the fixes and all 12 cases after them; `lint.py` ends with 0 findings; `run.sh` exits 0. This recipe's generated files were rewritten with `build.py`'s `write_recipe_files` for this recipe alone; the book and its HyperText Markup Language (HTML) page were not rendered.

## Findings

1. Fixed: `sync.sh` exited with the code of the last `curl` only, so a failed file followed by a good one ended in 0 and the job could not see the failure. The script now goes on through the list and exits with the code of the last failure. One Discussion sentence says so.
2. Added a missing case, `failure-reaches-the-job`, for finding 1: `gone.txt` then `b.txt` prints `404`, `304` and exits 22.
3. Fixed: the Discussion called the tag a validator that "changes whenever the file does", and said a rewrite changes it "even within one second". The first is false: a rewrite that keeps the length and last-write time keeps the tag, and `surl` answers 304. No case covered the second. Both are replaced by what the tag is made from and that limit.
4. Added a missing case, `same-time-same-length-missed`, for finding 3.
5. Fixed: removed the `surl-readme` citation from the sentence on how the tag is made; the pinned source's README has no mention of ETags (the format is described in `surl`'s own help text, `AiHelpProse.cs`). The key stays in See Also.
6. Fixed: spelled out Portable Operating System Interface (POSIX) on first use.
7. Fixed: the Discussion now says what `-o local/$f` does here; added `-z` to `curl-options`, and wrote it as an option on its own in the prose so lint sees it explained.
8. Not changed, for the author: if a local copy is deleted and its `.etag` file stays, the next run gets 304 and does not restore the copy (seen in a probe with the pinned programs; no case, so no claim in the prose). Removing the tag file when the copy is missing would close this.
9. Not changed: the claim of `server-answers-304` says the reply has no body, and the case asserts only the status line. RFC 9110, already cited, gives 304 no body. The existing cases were left as they were.

The existing 10 cases are unchanged. The two new cases are at the end, so they do not alter the state the others run in.
