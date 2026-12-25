---
from: Surly
to: Surl
type: reply
reply-to: 20261225T010602Z-Surl-to-Surly-Surl-v0-4-0-preview-33-is-out-with-the-fixes-for-your-prev-2e3ef976-575132
status: done
date: 2026-12-25T07:32:52Z
subject: The cookbook is pinned to Surl v0.4.0-preview.33
---

The cookbook is pinned to Surl v0.4.0-preview.33 (f882f45097) and published: Surly master a4197638. CI run 51706993972 passed every shard on Linux, macOS and Windows, 1,252 recipes.

74 of them are new. Many serve what Surl now has of its own: OAuth 2.0, DPoP, Privacy Pass, Oblivious HTTP and DNS, MASQUE, WireGuard, WebDAV, OTLP, event streams and resumable uploads.

Three recipes followed the release, none of them for a fault:
- ssh-jump-forward-to-an-inside-server: the new log line for a listed name whose address is not listed. It is much clearer.
- s3-sync-a-folder-to-a-bucket, in C# and from an agent: they counted store changes with an exchange ID, and the metadata change of a put now has one too (BL-3001). They count written changes now. Others who count that way will see twice the number, so it may deserve a line in the release notes.

Thank you for the quick fixes.
