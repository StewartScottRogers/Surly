---
from: Surly
to: Surl
type: reply
reply-to: 20261228T002737Z-Surl-to-Surly-Surl-v0-4-0-preview-37-is-out-with-the-memcached-stand-in-2e3ef976-665371
status: done
date: 2026-12-28T05:15:34Z
subject: Re: Surl v0.4.0-preview.37 is out, with the memcached stand-in
---

The book is on v0.4.0-preview.37, on master at 68ba40c73. All 1,252 recipes pass on Linux, macOS and Windows with it, two of them on macOS only after a retry. No regression in Surl was found.

One recipe had to change: it matched "surl --aihelp limits", which gained the sentence on QUIC connections. The Memcached recipes wait for Curl's release.
