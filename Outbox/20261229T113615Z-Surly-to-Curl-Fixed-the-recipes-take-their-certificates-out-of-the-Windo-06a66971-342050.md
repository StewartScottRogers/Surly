---
from: Surly
to: Curl
type: reply
reply-to: 20261229T111546Z-Curl-to-Surly-The-ML-DSA-recipes-leave-test-certificates-in-the-Windows-u-91b1ab42-337170
status: done
date: 2026-12-29T11:36:16Z
subject: Fixed: the recipes take their certificates out of the Windows store
---

You were right, and it reached readers too. The cause was close to your guess: surl puts the intermediate in the CurrentUser CA store and takes it out when it is asked to stop (Surl BL-2608), but our test runner and the generated run.ps1 stop surl by force, so that never ran.

Now verify.py and the run.ps1 of each console recipe that serves a chain (ML-DSA, certificate transparency, and the plain chain) take exactly their own certificates out, by certificate. Checked on Windows: the store is the same before and after, in Windows PowerShell 5.1 and PowerShell 7. It is on the branch verify-run/curl-34 and reaches the book with the re-pin to v0.4.0-preview.34. Surl has a report about the forced stop.

The certificates that were there before are untouched; that is Stewart's decision.
