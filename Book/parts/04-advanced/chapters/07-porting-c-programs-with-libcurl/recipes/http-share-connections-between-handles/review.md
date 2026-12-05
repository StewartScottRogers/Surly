<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-share-connections-between-handles
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, and re-verified on 2026-12-05 with surl 0.1.16, dotnet 11.0.100 and Surly.Libcurl 0.4.0-preview.8 on windows: the 7 original cases passed before the fixes, all 8 cases pass after them; `lint.py` reports 0 findings and `build.py` builds the page. The C listing was read against the port, not compiled.

## Findings

1. Fixed: the Discussion said the port prints a failure by the name of its code, and no case showed a failure. Added a missing case, `failed-transfer` (nothing listening on either URL: `CouldntConnect` for both handles, 0 new connections, exit 1), and added 1 to `exit-codes`. The seven earlier cases are unchanged.
2. Fixed: the listed differences from the C left out the exit status. The port exits 1 when a transfer failed; the C returns the count of failures. The Discussion now says so.
3. Fixed: the Problem asks for the server's log as proof, but the Solution's commands stop at the program, and the command that reads the log appeared only in the table of checked claims. Added that `grep` command to the Discussion.
4. Fixed: `Domain=127.0.0.1` and `Path=/` in the cookie line were not explained. Added what they name here.
5. Fixed: "Each kind of data is shared on its own" was wider than the cases, which do not share cookies alone. It now says each kind is asked for by its own call.
6. Fixed: URL was not spelled out on first use.
7. Left as is: the Solution block also creates the `apart` and `conn` folders, which only the later claims use. This follows the rule that every fixture is made in front of the reader.
8. Left as is: the sentence on `CURLSHOPT_LOCKFUNC` and `CURLSHOPT_UNLOCKFUNC` for several threads has no case. It rests on the `libcurl-api` citation and claims nothing about the port.
