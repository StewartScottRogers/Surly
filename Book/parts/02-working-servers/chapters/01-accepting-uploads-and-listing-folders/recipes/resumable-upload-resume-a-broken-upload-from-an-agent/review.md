<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-resume-a-broken-upload-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `resume.cs`, `mcp.json` and `verified.yml` (status `verified`, all nine cases pass on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18). `verify.py` was not re-run: no case or program changed. `lint.py` passes for this recipe, with one warning (finding 4).

1. **Fixed (item 14).** The last Discussion paragraph was 66 words and held three ideas: the program's exit code as verdict, when to use this recipe and what to use instead, and where the options come from. Split into three paragraphs; no words changed. Every other paragraph is 59 words or fewer.

2. **Minor, not fixed (item 3).** The fixture `store/earlier.txt` ("an upload surl already holds") is written by `run.sh` and `run.ps1` but `resume.cs` never reads it, no case depends on it, and the prose does not mention it. `surl-mcp` is started with an in-memory store, and `read_file` looks only at `/report.txt`. Remove the fixture, or add a case that shows `surl` serving it beside the empty `report.txt`. Left to the author because removing it changes the generated scripts and needs a re-verify.

3. **Minor, not fixed (item 4).** Three statements in the Discussion have no case of their own:
   - "the answer's `Location` names `/uploads/second.txt`". The `tus-requests` trace filter drops the `Location` line. The `PATCH /uploads/second.txt` that follows shows the result, but not the field.
   - "every file `curl` reads must lie inside `CURL_MCP_ROOT`", and "confine both to the folder".
   - "whose `Tus-Extension` names `creation`". The trace keeps `Tus-Version` only; this rests on the citation of `curl-adr-1103`.

   None of them is wrong, and the last one is cited. To close the first and third, add `< Location:` and `< Tus-Extension:` to `UploadTraceLines` and to the expected `tus-requests` output. That change edits an existing case, so the author or a revision task must make it, not the reviewer.

4. **Note (item 8).** See Also links to `resumable-upload-resume-a-broken-upload-in-csharp`, which has not been written yet; lint warns, and the site shows it as to come. This is acceptable as a pointer. Check it when that recipe lands.

5. **Passes.** Items 1, 2 and 11: the Problem is the reader's, and the title and first sentence name the task. The solution case is the Problem solved and checked byte for byte. Items 5 and 6: every option is explained as it is used here, and "at most three times" is cited and shown by `gives-up-with-56`. Item 7: the refusal (`surl` answers `OPTIONS` with 405 and makes no upload resource) is explained by `surl` having no resumable upload server, so there is no loosening option to name. Items 9 and 10: acronyms (AI, MCP, SDK, HTTP, IETF, URL) are spelled out on first use, and the voice is dry with no banned words. Item 12: case ids and claims are specific enough to port. Item 13: when to use it, and the plain-upload recipe for the other case, are named.

No cases were changed or added.
