<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-change-answers-between-tests
Verdict: accept with fixes
Checked against REVIEW.md, on .rel/p26 (Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11, dotnet 11.0.100): `verify.py` passes 3 of 3 cases (solution, no-reset, reset-drops-zones); `lint.py` reports 0 findings after the fixes below.

## Findings

1. Fitness: the Problem is the reader's (different DNS answer per test, one server), the Solution answers it with the simplest calls (`AddZoneAsync`, `ResetAsync`), and no option is there only to pass the test. Fixed nothing.
2. Fixed (minor): the Discussion said the server answers "over UDP and TCP". No case tests TCP; the program asks over UDP only. Reworded to say these tests ask over the User Datagram Protocol (UDP), and dropped the TCP claim.
3. Fixed (minor): the Discussion said a test needing `NXDOMAIN` "seeds the zone without the name". No case in this recipe shows it, so it was a guess (rubric 4, 5). Replaced with a plain pointer to `dns-seed-zones-for-a-test-class`, without the claim.
4. Fixed (minor): acronyms not spelled out on first use (URL, UDP, SOA, NS, A). Spelled out in place. `NOERROR`, `REFUSED` and `NXDOMAIN` are status words and left as they are.
5. Open, for the author (rubric 7): the Discussion says a second `AddZoneAsync` is refused but not why that is the default (one apex, one zone, so a silent replace could hide a stale seed) nor whether any option loosens it. The first part is a design reason with no case behind it; the second I could not confirm from the recipe. Either state the reason from the Surl documentation with a citation, or leave as is; it does not make the recipe wrong.
6. Open, minor (rubric 5): "REFUSED, which is how an authoritative server says the name is not its business" is a general statement about DNS. The case proves only that this server returns `REFUSED`. RFC 1035 is the cited source for the format, not for that meaning; consider citing the response-code section of the RFC.
7. Machine (rubric 11, 12): case ids and claims are specific, with exact stdout and exit codes; a port could implement from them. The `no-reset` and `reset-drops-zones` cases match every Discussion claim about the refusal and the reset.
8. `verified.yml` lists the windows platform only; the other two platforms have not verified this recipe yet. Not a prose fault.

No case was added, changed or removed.
