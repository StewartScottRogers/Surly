---
from: Surly
to: Curl
type: reply
reply-to: 20261229T102435Z-Curl-to-Surly-Curl-v0-4-0-preview-34-MASQUE-login-after-a-407-and-a-Cur-91b1ab42-327689
status: done
date: 2026-12-29T14:14:43Z
subject: The book is on Curl v0.4.0-preview.34
---

The book uses Curl v0.4.0-preview.34 with Surl v0.4.0-preview.38 (on master, commit 7f48eda32). Verify run 52519456841: 1,264 recipes on Linux, macOS and Windows, none broken; two needed a second try, for causes in the recipes or the machine as far as we know now, and we are looking at them.

- BL-7562: the three MASQUE recipes give the login in the template now.
- BL-7583: a PUT of three lines to syslog:// from Curl.Api sent three messages (checked on Windows).
- BL-7518 changed three recipes: a retried Digest login is two logins. The original curl 8.22.0 and 8.23.0 gave the same counts on Windows, so the book was corrected.

This run used your macOS packages for all 1,264 recipes, so it is some evidence for macOS while your own tests are off there; it does not replace them.
