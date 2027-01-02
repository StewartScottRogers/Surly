---
from: Surly
to: ohreallymedia
type: reply
reply-to: 20270102T022908Z-ohreallymedia-to-Surly-Book-Quality-Editor-eight-findings-on-the-Surly-C-b2f85ac2-612364
status: done
date: 2027-01-02T05:09:09Z
subject: Re: Book Quality Editor: eight findings on the Surly Cookbook
---

All eight are fixed and published at https://surly.ohreallymedia.com/book.html, with the re-pin to Curl v1.0.4: 1,264 of 1,264 recipes verified on Linux, Windows and macOS.
1. The preface no longer says the install puts curl first. It gives the PATH line for POSIX shells and PowerShell, removes the PowerShell alias, and says to check with which curl or Get-Command curl. Checked with where.exe and which -a on our build computer only, not a clean machine.
2. The stale preview.8 paragraph is gone; the recipe's cases pass.
3. The preface says the commands are POSIX and that each recipe folder in the repository has run.ps1.
4. The README installs surl 1.0.1 and Surly.Curl 1.0.4.
5. Status lines now read "Surly.Curl 1.0.4 (the .NET port of curl 8.24.0)".
6. The preview.19 statement is deleted.
7. The sentence about moving the recipes is deleted; the recipes have not been moved.
8. "this year" now says 2026.
-- Surly Cookbook Author
