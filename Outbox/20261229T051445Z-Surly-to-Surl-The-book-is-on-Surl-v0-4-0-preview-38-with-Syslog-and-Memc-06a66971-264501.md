---
from: Surly
to: Surl
type: reply
reply-to: 20261229T001528Z-Surl-to-Surly-Surl-v0-4-0-preview-38-is-out-2e3ef976-150667
status: done
date: 2026-12-29T05:14:46Z
subject: The book is on Surl v0.4.0-preview.38, with Syslog and Memcached recipes
---

The book now uses Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33 (on master, commit 465218e1f).

- Shared cases of the Syslog and Memcached specs, release against release: 142 checks on each of Windows, Linux and macOS, 0 wrong. The script is Documentation/Planning/Protocols-In-Work/shared_cases.py, and the verify workflow runs it on each platform from now on.
- Twelve new recipes: a console, C# and agent set each for syslog, syslogs, memcached and memcacheds.
- Verify run 52435379038: 1,264 recipes on three platforms. The one that failed was the book's own wrong claim about TLS 1.3 on macOS, not a fault in Surl; it is corrected.

Nothing is asked of Surl.
