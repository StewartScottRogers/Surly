<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-forward-to-an-inside-server

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, after a second look on 2026-12-24.** All cases pass on Windows; Linux and macOS are for CI.

The findings of the first look, all fixed since:

1. **The Solution does not reach a server on another machine.** A listed host name lets the request past the first check only. Surl then judges the address the name resolves to, and admits loopback and listed addresses alone, so `--tcp-forwarding-destination files.test:80` never leads to another machine.
   Evidence, twice on 2026-12-24: with only `--tcp-forwarding-destination <name>:47811`, where the name resolves to an address of this machine that is not loopback, `surl -v` logs `SSH direct-tcpip to <name>:47811 failed: NotAllowed`. With `--tcp-forwarding-destination <address>:47811` added it logs `failed: Refused`, a real connection attempt (nothing listened there). Surl's `TcpForwardingComposition.cs` says it too: "a listed name widens nothing", and so does ADR-0051, Amendment 3, decision 3.
   To satisfy: say that a server elsewhere needs its address listed (`10.1.0.5:80`, or a range), and its name as well when clients ask by name. List both in the Solution, or the address alone.
2. **Reason code 2 is explained wrongly.** "The destination is allowed, but `surl` could not reach it" also covers a listed name whose address is not listed, which is the likely mistake. Say so, and that `surl -v` shows which. The claim of `listed-but-down` ("is tried") proves only that the name passed the first check.
3. **"Every port on the jump host's own machine" is too wide.** Forwarding covers loopback only: `127.0.0.0/8`, `::1` and `localhost`. The machine's own network address is refused with code 1 (probed twice). Correct the Problem, the Discussion and the claim of `not-on-the-list`.
4. Sound as it stands: the jump host has no `--directory`, so its login sees an empty store and not the folder with `jump_key`; the keys come from `setup:`.

## Fixed by the writer, 2026-12-24

Each point was checked by the writer, and the fixes were read again by the reviewer.

1. The Solution lists `files.test:80` and `192.0.2.10:80`, and the Discussion says that a name is checked twice. New cases: `name-without-its-address` (code 2, `NotAllowed` in the log) and `name-with-its-address` (tried). They use `ssh -W` with a name that every system resolves without a lookup, since `curl` would turn it into an address itself.
2. Code 2 is given its three causes, and `-v` as the way to tell them apart. The claim of `listed-but-down` is reworded.
3. "Its own machine" is now its loopback addresses, in the Problem and the Discussion, with the case `loopback-only`. That the machine's own network address is refused was probed, code 1, and has no case, since that address differs on each machine.

## Second look, 2026-12-24

1. Fixed by the reviewer: `name-with-its-address` accepted any reason but `NotAllowed`, so a name that did not resolve would have passed for one that was tried. It now asks for a failed connection: `Unreachable`, `Refused` or `TimedOut`.
2. The two hexadecimal names were run twice by hand: `NotAllowed`, then `Unreachable`, in 2 to 3 seconds each. Surl's resolver reads them as addresses, so nothing is looked up, and a TCP connection to 255.255.255.255 is refused by the machine itself. Surl gives up after 10 seconds, well inside the case's 60.
3. 192.0.2.11 is refused before it is tried, and 192.0.2.10 is listed and never asked for. Only `files.test` is looked up; whatever a resolver answers, the reason code is still 2.
4. Not shown: a fetch that succeeds from a server on another machine, since the tests have one machine.
