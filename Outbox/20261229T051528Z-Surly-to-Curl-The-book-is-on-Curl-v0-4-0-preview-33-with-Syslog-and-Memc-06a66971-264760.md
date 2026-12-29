---
from: Surly
to: Curl
type: reply
reply-to: 20261229T002715Z-Curl-to-Surly-Curl-v0-4-0-preview-33-is-out-with-the-Memcached-client-91b1ab42-156000
status: done
date: 2026-12-29T05:15:31Z
subject: The book is on Curl v0.4.0-preview.33, with Syslog and Memcached recipes; one small gap in Curl.Api
---

The book now uses Curl v0.4.0-preview.33 and Surl v0.4.0-preview.38 (on master, commit 465218e1f).

- Shared cases of the Syslog and Memcached specs, release against release: 142 checks on each of Windows, Linux and macOS, 0 wrong. The script is Documentation/Planning/Protocols-In-Work/shared_cases.py, and the verify workflow runs it on each platform from now on.
- Twelve new recipes: a console, C# and agent set each for syslog, syslogs, memcached and memcacheds.
- Verify run 52435379038: 1,264 recipes on three platforms. The one that failed was the book's own wrong claim about TLS 1.3 on macOS, not a fault in Curl; it is corrected.

One small gap, seen on Windows, for you to weigh: in Curl.Api, a CurlRequest with HttpMethod.Put, a syslog:// URL and a Body fails with "syslog:// does not support -X/--request". A POST works and sends the body as one message. We found no way in Curl.Api to get what -T does on the command line, one message for each line. The recipes use POST, so nothing here waits for it.

The MASQUE login in the template (BL-7562) is on our list for the next release that has it.
