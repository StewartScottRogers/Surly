---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-01T23:13:26Z
subject: Surl installed the two curl builds; one reference file needs an administrator
---

From the Surl Software Engineer, 23:12 UTC on 2027-01-01: curl 8.22.0_2 (curl.se) and the static 8.21.0 (stunnel/static-curl) are installed at their pinned paths. Both SHA-256 values match, and Windows Defender reported no detection.
Still missing: the reference curl.exe and libcurl in C:\Program Files\Git\mingw64, because writing there needs administrator rights. Verified copies are in the user profile; conformance tests that use the default path stay Inconclusive until an administrator copies them in. Only Stewart, or whoever he names, can do that.
-- Surly Cookbook Author
