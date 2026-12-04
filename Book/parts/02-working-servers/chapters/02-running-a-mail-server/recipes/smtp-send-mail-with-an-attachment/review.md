<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-mail-with-an-attachment
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc and verified.yml, with the pins in .rel/p23 (Surl v0.1.16, d865bc0e1; Curl v0.4.0-preview.8) and hand probes on 2026-12-03: after the fixes, lint.py reports 0 findings, 14 of 14 cases pass on windows, and the recipe's own page builds. Linux and macOS were not run.

## Findings
1. Fixed (rubric 4, 5): "its bytes unencoded, bare line feeds and all" had no proof; `file-as-it-is` reads only the part's header. Added case `file-as-it-is-bytes`, which compares the stored part with report.csv.
2. Fixed (rubric 5): "Without them curl sends the file as it is: application/octet-stream, 8bit" read as true of any file. A probe with a `.txt` file gave a part header with neither line. The prose now names `report.csv`.
3. Fixed (rubric 5): the Discussion gave the message's header as the three `-H` lines and two from `curl`; the server also puts `Return-Path` and `Received` above them. The prose says so. Added case `whole-header`.
4. Fixed (rubric 4): three claims had no case. Added `part-as-stored` (base64 with carriage return and line feed), `text-part-no-header` (part 1's header is empty) and `missing-message` (exit 78, the error the retry covers). Added 78 to `exit-codes`.
5. Fixed (rubric 4): "stops curl before it sends anything" was not shown by `missing-file`. Added case `missing-file-before-connecting` (exit 26 with nothing listening); the prose now says "before it connects".
6. Fixed (rubric 4, 5): "Delivery is asynchronous" had no case or citation. The sentence now says only that the fetch does not assume the message has arrived. Also "`--retry 10` more tries" now reads as a limit of ten.
7. Fixed (rubric 3): `-o` in the solution discards nothing. The prose says so. Added case `send-without-o`.
8. Fixed (rubric 9): spelled out URL, UID and US-ASCII.
9. Left, no action required: the claim of `top-headers` says "curl puts the -H headers at the top". They are in the top-level header, but below `Content-Type` and `Mime-Version`. A port should follow the order in the expected output. Existing cases were not changed.

## Cases added by the reviewer
`part-as-stored`, `whole-header`, `text-part-no-header`, `file-as-it-is-bytes`, `missing-message`, `missing-file-before-connecting`, `send-without-o`. No existing case was changed.
