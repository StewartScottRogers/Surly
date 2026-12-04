<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-share-a-folder-between-mailboxes-in-csharp
Verdict: accept with fixes
Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 on windows with dotnet 11.0.100, 2026-12-03: `verify.py` passes all 5 cases, before and after the fixes below; `lint.py` reports 0 findings. Read against REVIEW.md and the console twin. No case was changed or added.

## Findings
1. Fixed (rubric 1): the test exited `0` whatever the three `LIST`s showed, so a Carol who could see `Shared/team` would not have failed it. `share-folder.cs` now compares each member's list with the expected one and exits `1` on a difference. The output is unchanged.
2. Fixed (rubric 7): the Discussion did not say that refusing a non-member is the default, or how to let Carol in. It now says both, naming the `team` entry in `SharedFolders`.
3. Fixed (rubric 5): "the folder is stored once for its members, not copied" went beyond the cases. It now says both members open the same folder. "To Carol, `Shared/team` does not exist" now says her `LIST` leaves it out; the `NONEXISTENT` answer is proved only in the console twin. "Membership is set when the server starts" now says it comes from the start options.
4. Fixed (rubric 6 and machine reading of exit codes): the Discussion now says what exits `1` and `2` mean here.
5. Fixed (rubric 9): URL and unique identifier (UID) are spelled out on first use.
