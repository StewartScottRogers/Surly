<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-serve-websockets-over-http2

Verdict: accept

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. No change. The dropped `|| exit 0` holds: 40 of 40 HTTP/3 fetches by hand exited 0 with the whole message. This supersedes the exit 2 fault noted below.

## Earlier review

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

### Findings

- Fixed: the Discussion now says that curl's exit 2 over HTTP/3 is a fault in curl, and why the claim ends in `|| exit 0`.
- Fixed: `--idle-timeout 1` left a slow runner one second to open the WebSocket and send; it is now 3.

### Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- The case over-http3 still fails if the message does not arrive, since its stdout is compared. In 40 runs by hand curl exited 2 in 38 and 0 in 2, with the whole message in all 40.
- The case h2-off-by-default gave the same error in 25 runs of 25.
- Linux and macOS have not been run.
