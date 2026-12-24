<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-forward-to-an-inside-server-in-csharp

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, after a second look on 2026-12-24.** All cases pass on Windows; Linux and macOS are for CI.

The findings of the first look, all fixed since:

1. **`TcpForwardingDestinations = ["files.test:80"]` does not reach a server on another machine**, though the Problem promises "the servers you name". A listed name passes the first check only; its address has to be listed too.
   Evidence, twice on 2026-12-24: with only `--tcp-forwarding-destination <name>:47811`, where the name resolves to an address of this machine that is not loopback, `surl -v` logs `SSH direct-tcpip to <name>:47811 failed: NotAllowed`. With `--tcp-forwarding-destination <address>:47811` added it logs `failed: Refused`, a real connection attempt (nothing listened there). Surl's `TcpForwardingComposition.cs` says it too: "a listed name widens nothing", and so does ADR-0051, Amendment 3, decision 3.
   To satisfy: list the address, and the name as well when the client asks by name; say so in the Discussion.
2. `ReasonCode` 2 is not only "allowed and did not answer": a listed name whose address is not listed gives it too. The claim of `listed-but-down` needs the same care.
3. "Any port on the server's own machine" is loopback only. The machine's own network address is refused with code 1.
4. Sound as it stands: the wait for `ExchangeEnded` comes before the events are read; guard clauses and names follow the C# rules.

## Fixed by the writer, 2026-12-24

Each point was checked by the writer, and the fixes were read again by the reviewer.

1. The list holds `files.test:80` and `192.0.2.10:80`, and the Discussion says why. The proof is in the console recipe's `name-without-its-address`, which this one refers to: `Curl.Api` cannot send the name that proof needs.
2. `ReasonCode` 2 is given its three causes, and the claim of `listed-but-down` is reworded.
3. It says loopback addresses now, and `unlisted` asks for an address outside loopback.

## Second look, 2026-12-24

1. The claims say no more than the cases show: `listed-but-down` speaks of a name that does not resolve, and the rule about the address refers to the console recipe, which proves it.
2. 192.0.2.11 is refused before it is tried, so no other machine is contacted.
