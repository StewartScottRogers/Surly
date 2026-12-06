<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks5-reach-test-services-through-socks

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc and verified.yml; verified.yml shows all 7 cases passing (surl 0.1.16, curl 8.23.0, Windows only). I did not re-run verify.py.

1. Fitness: the Problem (HTTP and FTP through a SOCKS5 proxy, with the proxy's record) is solved by one `-x socks5h://` option and the `Connected to` log lines. No option is there only to make the test pass. No change.
2. Minor fix made: SOCKS was never spelled out. The Problem now reads "Socket Secure version 5 (SOCKS5)". HTTP, FTP and TCP were already spelled out.
3. Minor fix made: the claim that plain `socks5://` resolves the name first has no case. It now cites the curl manual and says the recipe did not test it. No case was added, because testing it needs a name the client cannot resolve.
4. Minor fix made (item 7): the Discussion said the second FTP service refuses anonymous login but not why that is the default or which option loosens it. It now says an open login is something to ask for, and names `--allow-anonymous` as the option that would change it.
5. Not a finding, noted: "the proxy itself asks for no login" is a restatement of the solution case, which passes without credentials. "Curl asks for passive mode" is shown by the `229` reply in record-ftp-data.
6. Cases are specific enough for a port to implement: the regexes pin the log line format, the connection order and the `229` port back-reference.
7. Voice: no exclamation marks, no "simply" or "just". See Also is complete as a set of pointers; the Discussion reads without them.
