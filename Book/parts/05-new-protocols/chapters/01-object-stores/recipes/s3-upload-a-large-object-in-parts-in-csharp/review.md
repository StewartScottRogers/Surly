<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-upload-a-large-object-in-parts-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, program.cs and verified.yml, and the pinned releases in .rel/p23 (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100; `surl --help` and `surl --manual` from Surl v0.1.16): after the fixes, `verify.py` on 2026-12-05 gave 4 of 4 cases pass on windows, `lint.py` gave 0 findings, and `build.py --only` rendered the page.

## Findings
1. Fixed (rubric 4): the 100M default and "`0` turns it off" were cited to surl-readme, and the Surl README in the pinned source does not mention `--max-filesize`. Both are stated in `surl --manual` under LIMITS, and the Discussion now says so.
2. Fixed (rubric 5): "The limit keeps a client from filling the server{apos}s disk" claimed more than a limit on each upload can do. It now says the limit bounds how much one upload can make the server take in.
3. Fixed (rubric 7): the Discussion did not say that `AllowUploads` is off by default or why. It now does, citing `surl --help --allow-uploads`, which says "Default: off". No case here tests the refusal.
4. Fixed (rubric 9): spelled out Uniform Resource Locator (URL), identifier (ID), Hypertext Transfer Protocol Secure (HTTPS), Amazon Web Services (AWS) and Extensible Markup Language (XML) at first use in the Discussion.
5. Fixed (rubric 5): a comment in program.cs said the uploader aborts when any step is refused, but it does not check the answer to the start. The comment now says so. No code changed.
6. Not changed, for the author: the uploader judges the completion by its status alone. The Amazon S3 API Reference for CompleteMultipartUpload says a `200 OK` answer can carry an error in its body, so an app copying this code against Amazon's service could take a failed completion for a stored object. The solution case is not affected, since it reads the object back. Satisfying it would mean the program also looks for `CompleteMultipartUploadResult` in the answer.

No cases added or changed.
