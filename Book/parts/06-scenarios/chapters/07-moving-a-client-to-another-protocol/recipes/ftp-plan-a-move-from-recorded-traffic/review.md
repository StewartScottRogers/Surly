<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-plan-a-move-from-recorded-traffic

Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, plan-move.cs and verified.yml, with `python3 Book/build/verify.py ftp-plan-a-move-from-recorded-traffic` on the .rel/p23 pins (Surl v0.1.16, surl-mcp 0.1.16, Curl v0.4.0-preview.8, curl-mcp 0.4.0-preview.8, ModelContextProtocol.Core 2.4.0), windows, 2026-12-05: 3 of 3 cases passed as received, 4 of 4 after the fixes.

## Findings

1. Added a missing case, `effects`. The Discussion said `-T --append` appends over SFTP, but the trial only checked exit `0`, and nothing showed what the refused rename left behind. The case reads `in/log.txt` (old line, then the appended one) and `in/upload.csv` (unchanged) after the SFTP trials. It needed an `effects` mode and its header comment line in plan-move.cs. The three existing cases are unchanged.
2. Fixed: "`-k` in place of `--ssl-reqd`" was wrong. SFTP is encrypted from the start, so `--ssl-reqd` and `--cacert` drop out; `-k` skips the host key check.
3. Fixed: `reset_server` runs once, before the trials, which then build on each other. "Each SFTP trial meets the files the job met" now says the trials start from those files.
4. Fixed: the rename refusal had no reason. The Discussion now cites the SFTP draft (`sftp-draft`), which makes an existing new name an error. No `surl` option that changes this was tried, and the recipe claims none.
5. Fixed: the workaround now says that, unlike one `RNTO`, `rm` then `rename` leaves a moment with no `in/upload.csv`.
6. Fixed: "each file's size and date" went past the case, which lists one file; now "the report's". Added that the listing date (month, day, time or year) is coarser than the seconds `MDTM` answers.
7. Fixed: `SIZE` and `MDTM` are defined in RFC 3659, not RFC 959; added `rfc3659` to the references, the citation and See Also.
8. Fixed: spelled out Uniform Resource Locator (URL) and JavaScript Object Notation (JSON); `--cert` and `--key` now read as a certificate and its private key.
