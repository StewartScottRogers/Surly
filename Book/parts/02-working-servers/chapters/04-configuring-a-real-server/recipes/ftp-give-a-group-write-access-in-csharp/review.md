<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-give-a-group-write-access-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, with Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, .NET 11.0.100 and the manual of the pinned surl (Surl v0.1.16, d865bc0e1): after the fixes, lint reports 0 findings and 8 of 8 cases pass on windows.

## Findings
All were fixed in this review. The six cases already there are unchanged.

1. Rubric 4: "`AllowUploads` is still needed" had no case. Added a missing case, `no-uploads` (an editor's upload is refused, `UploadFailed` (25), and nothing is written), with a `no-uploads` mode in `share-rights.cs`.
2. Rubric 4: "`AllowAnonymous` accepts every login without checking it" was not proved, since the `anonymous` case logs Ed in with the right password. Added a missing case, `unchecked-login` (a wrong password gets in and finds the share missing, `RemoteAccessDenied` (9)), with an `unchecked` mode. `Send` takes an optional password for it. The sentence now says "every FTP login" and cites `surl-readme`.
3. Rubric 5: no case shows the FTP reply `550` for Rita's upload. Removed the clause "the server having refused it `550`".
4. Rubric 5: the `plaintext` case sends the right password and sees `LoginDenied` (67), which does not show whether the server checked it. Removed the word "unchecked" from that sentence.
5. Rubric 9: URL was not spelled out on first use. Now "Uniform Resource Locator (URL)".

## Notes
- The earlier review recorded that `server.Files` in Surl.Api does not see a share closed by `ShareAccess`, which is why the test checks the folder on disk. This review did not re-test that.
- Verified on windows only.
