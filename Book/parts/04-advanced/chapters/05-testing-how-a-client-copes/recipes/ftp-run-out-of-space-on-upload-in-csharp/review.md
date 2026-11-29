<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-run-out-of-space-on-upload-in-csharp
Verdict: accept
Checked against local builds on 2026-11-20 (not releases): surl 1.0.0 (Surl commit 9ad60d80c), Curl port 8.22.0 (Curl commit 7d167fa10a), dotnet 11.0.100, Surl.Api 1.0.0, Curl.Api 0.2.0: 9 of 9 cases pass on windows.
## Findings
1. server.Faults.Add returns the id string; used to fill and free /staging while serving.
Re-pinned to Surl v0.1.15 / Curl v0.4.0-preview.8: a full disk now throws RemoteDiskFull (Exceeded storage allocation), not UploadFailed 552; uploads off stays UploadFailed (550), so the Code tells them apart. Case reply-is-552 became code-is-disk-full.
