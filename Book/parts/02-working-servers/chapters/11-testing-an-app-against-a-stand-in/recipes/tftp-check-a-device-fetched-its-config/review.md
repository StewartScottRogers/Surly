<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: tftp-check-a-device-fetched-its-config
Verdict: accept with fixes

Checked against the pinned releases in `.rel/p23` on windows, 2026-12-04: surl 0.1.16 (Surl v0.1.16, commit d865bc0e1) and the Curl port from release v0.4.0-preview.8 (reports 8.22.0, commit e3ec942795). After the fixes, `lint.py` reports 0 findings, `verify.py` passes 10 of 10 cases, and `build.py` builds the page. Also read the `-v` log of two server runs appending to one file. Linux and macOS not run.

## Findings

1. Fixed. `--log-file` appends, and the check reads the whole file, so a read from an earlier run passes the check with no new fetch. Exchange numbers also restart at `#1` in each server run: with two runs in one log, `check.sh` printed a stray second line, `512`, after `agreed: blksize 512`. The Discussion now says to delete `surl.log` before each run of the server, and why.
2. Fixed. The Solution listens on `127.0.0.1`, which a real device cannot reach. The Discussion now says to put an address the device can reach in the listen URL. No case covers a listener off loopback, and I did not run one.
3. Fixed, cases added. Two Discussion claims had no case: the log line's `answered with ERROR 1`, now `missing-logged-with-error-1`; and a read with no acknowledgement line not being counted, now `unfinished-read-not-counted`. The second runs the check on a copy of the log with those lines removed, not on a device that stopped partway.
4. Fixed, case added. `earlier-read-still-counts` shows that a read already in the log satisfies the check again, the behaviour behind finding 1. The mixing of two server runs has no case.
5. Fixed. POSIX and RFC are now spelled out.
6. Fixed. "would fail for no reason" is now "could fail for no reason": no case shows the log arriving late.
7. Fixed. The `curl-readme` citation sat after a sentence about `check.sh`. It moved to the sentence about `curl`'s options, and the sentence about the check now says what it tells apart.
8. Left as is. `check.sh` needs a POSIX shell, which the Solution states.

## Minor fixes made

- `recipe.adoc`: findings 1, 2, 5, 6 and 7.
- `recipe.yml`: three cases added at the end (findings 3 and 4). No existing case, fixture or server command changed.
- `verified.yml` was rewritten by `verify.py`, not by hand.
