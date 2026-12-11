<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: vm-socket-fetch-between-a-virtual-machine-and-its-host

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, `recipe.yml`, `recipe.adoc`, the fixtures `hv-relay.ps1` and `through-a-vm-socket.sh`, `verified.yml` (verified 2026-12-10 on Windows, surl 0.1.18 and curl 8.23.0, all 8 cases pass), `lint.py` (0 findings before and after the fixes), the bibliography entries, and Curl's ADR-1109 at v0.4.0-preview.17. `verify.py` was not re-run: the record is from today, against the same pins, and the fixes touch prose only.

1. Item 14, fixed. Five Discussion paragraphs ran past 60 words (67, 69, 75, 72 and 61). Each was split at its second idea, with no word changed: the address forms and their well-known names; the loopback VM and the service GUID template; `surl` having no such listener and a real guest needing no relay; vsock failing on Windows and what this recipe does not prove; the wrong-recipe pointers and the note that upstream curl has no `--vm-socket`. The longest paragraph is now 55 words.
2. Item 9, fixed. "vsock" is now spelled out on first use in the Problem, "vsock (virtual socket)", and "POSIX" in the Solution, "Portable Operating System Interface (POSIX) shell".
3. Item 4, fixed. "Upstream curl has no `--vm-socket`" had no case and no citation. ADR-1109 says it ("Upstream curl has no such option"), so the sentence now cites `<<curl-adr-1109>>`.
4. Item 1 and item 5, no change needed. The Problem names vsock and Hyper-V sockets, but every socket case is Hyper-V on Windows. The Discussion says this outright ("This recipe proves nothing about vsock on Linux ... no case here runs inside a virtual machine"), so the gap is stated, not hidden. When the factory gains a Linux guest, a vsock case on `host:<port>` would close it.
5. Item 3, no change needed. The relay and its wrapper script are there because `surl` 0.1.18 has no vsock or Hyper-V listener (cited to `<<surl-readme>>`), not to make a test pass. The Discussion says a real guest's service needs no relay. `-o` and `-w` appear only in the `host-and-port-are-only-names` case, and the Discussion explains them.
6. Items 2, 6 to 8 and 10 to 13 pass. Every option used is explained for this recipe. The refusals (exit 2 for a bad value, the wildcard GUID, and `--unix-socket` given alongside) come with their reasons. Cross-references are pointers. The voice is dry, with no "just", "simply" or exclamation marks. The case ids and claims carry the exact messages and exit codes a port would need. The wrong-recipe paragraph names the network address, `http-listen-on-a-unix-socket` and `npipe-fetch-over-a-named-pipe`.

No case was added and no case was changed.
