<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-upload-a-large-object-in-parts
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml, and the pinned releases in .rel/p23 (surl 0.1.16, Surl d865bc0e1; curl 8.22.0, Curl v0.4.0-preview.8): `verify.py` on 2026-12-05 gave 7 of 7 cases pass on windows, and `lint.py` gave 0 findings after the fixes.

## Findings
1. Fixed (rubric 9): spelled out Portable Operating System Interface (POSIX), Uniform Resource Locator (URL), identifier (ID), Hypertext Transfer Protocol Secure (HTTPS) and Amazon Web Services (AWS) at first use in the Discussion or Solution.
2. Fixed (rubric 4): "since without it every write is refused" has no case in this recipe. It now says `--allow-uploads` is off by default and cites surl-readme; `surl --help --allow-uploads` in 0.1.16 says "Default: off".
3. Fixed (rubric 5): "The limit is on the object, however it arrives" claimed more than the two ways tested. It now says the limit does not apply to parts alone, followed by the single-put case.
4. Not changed: the Git Bash path-rewriting remark about `</ETag>` has no case, since it is about the shell and not either program. Checked by hand on this machine: Git Bash passed `</ETag>` to a native Windows program as `<C:/Program Files/Git/ETag>`. The remark is correct.
5. Not changed, for the author: the uploader judges the completion by its status alone. The Amazon S3 API Reference for CompleteMultipartUpload says a `200 OK` answer can carry an error in its body, so against Amazon's service the script could report a failed upload as complete. The recipe's claims about `surl` are unaffected. Satisfying it would mean the script also looks for `CompleteMultipartUploadResult` in the answer, which changes a fixture.
6. Not changed, minor: the uploader deletes and remakes a folder named FILE.parts and leaves it behind afterward. Neither the script's comment nor the Discussion says so.

No cases added or changed. The earlier self-review noted that a single part over the limit leaves the upload open (abort 204), unlike an over-limit total (abort 404). The recipe does not claim it, and this review did not retest it.
