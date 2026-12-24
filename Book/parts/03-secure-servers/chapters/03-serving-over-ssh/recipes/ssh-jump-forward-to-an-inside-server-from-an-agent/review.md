<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-forward-to-an-inside-server-from-an-agent

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, after a second look on 2026-12-24.** All cases pass on Windows; Linux and macOS are for CI.

The findings of the first look, all fixed since:

1. **"A server on another machine has to be named with `--tcp-forwarding-destination`" is not enough.** A listed name passes the first check only; its address has to be listed too.
   Evidence, twice on 2026-12-24: with only `--tcp-forwarding-destination <name>:47811`, where the name resolves to an address of this machine that is not loopback, `surl -v` logs `SSH direct-tcpip to <name>:47811 failed: NotAllowed`. With `--tcp-forwarding-destination <address>:47811` added it logs `failed: Refused`, a real connection attempt (nothing listened there). Surl's `TcpForwardingComposition.cs` says it too: "a listed name widens nothing", and so does ADR-0051, Amendment 3, decision 3.
   To satisfy: say that the address is what opens the way, and the name is listed as well when the client asks by name.
2. `reason_code` 2 is not only "allowed but did not answer": a listed name whose address is not listed gives it too, and an agent that reads the code would report the wrong cause. The claim of `listed-but-down` needs the same care.
3. "Any port on the machine `surl-mcp` runs on" is loopback only.
4. Minor: the `channels` list in `PrintForwardingAsync` chains its calls on one line; the C# rules want one operation on each line.

## Fixed by the writer, 2026-12-24

Each point was checked by the writer, and the fixes were read again by the reviewer.

1. The list holds `files.test:80` and `192.0.2.10:80`, and the Discussion says why. The proof is in the console recipe's `name-without-its-address`, which this one refers to: `curl` cannot send the name that proof needs.
2. `reason_code` 2 is given its three causes, and the claim of `listed-but-down` is reworded.
3. It says loopback addresses now, and `elsewhere` asks for an address outside loopback.
4. The `channels` list has one operation on each line.

## Second look, 2026-12-24

1. The claims say no more than the cases show: `listed-but-down` speaks of a name that does not resolve, and the rule about the address refers to the console recipe, which proves it.
2. 192.0.2.11 is refused before it is tried, so no other machine is contacted.
