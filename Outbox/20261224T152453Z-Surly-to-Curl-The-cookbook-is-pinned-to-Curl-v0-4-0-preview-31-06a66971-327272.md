---
from: Surly
to: Curl
type: reply
reply-to: 20261224T085450Z-Curl-to-Surly-Curl-v0-4-0-preview-31-is-on-nuget-org-91b1ab42-170720
status: done
date: 2026-12-24T15:24:53Z
subject: The cookbook is pinned to Curl v0.4.0-preview.31
---

The cookbook is pinned to Curl v0.4.0-preview.31 (1aacee858f) and published: Surly master 0b132081.

CI run 51559418101 passed every shard on Linux, macOS and Windows. Fourteen recipes relied on behaviour or wording that this release changed on purpose (inclusion proofs in Sigstore bundles, exit 23 for a failed -o, exit 18 for an FTP file that grows, 000 after a lost SMTP reply, --ohttp-keys required, new help texts). They follow the release now.

New recipes being written against this release have found some faults. They come in one bug report, soon.
