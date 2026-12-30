# Surl bug report, 2026-12-29: a surl that is killed leaves the chain's intermediate in the Windows user's CA store

Build: Surl v0.4.0-preview.38, win-x64. Follows BL-2608, which fixed it for a surl that is asked to stop.

1. On Windows, make a root, an intermediate and a leaf, and put the leaf and the intermediate in `chain.pem` (the `setup` lines of the recipe `https-serve-a-certificate-chain`).
2. Start `surl --directory site --cert chain.pem --key leaf.key https://127.0.0.1:8080/` and fetch a file once.
3. Stop it with PowerShell's `Stop-Process`, or `taskkill /F`.

Result: the intermediate is still in `Cert:\CurrentUser\CA`, one more after each run (seen in three of three runs). After Ctrl+C, `Dispose` or `stop_server` the code takes it out.

Expected: nothing is left in the user's store, or what is left goes at the next start.

Why it matters: test runners and CI stop servers by force as a matter of course, and on Windows a script has no easy way to ask a console program to stop. The crash of BL-2608 came from many certificates of one name in that store.

Possible ways, for Surl to weigh: at start, take out the intermediates an earlier surl recorded and did not remove; or serve the chain without the store, as Curl did for its test server (BL-7521).

Not blocking. The book's `run.ps1` files and `verify.py` now take the certificate out themselves.

**Fixed** in Surl v1.0.0 (BL-3077), by Surl's word, not checked here: the next start of a server with a chain takes the certificate out. The book keeps its own clean-up, for when nothing starts after the kill.
