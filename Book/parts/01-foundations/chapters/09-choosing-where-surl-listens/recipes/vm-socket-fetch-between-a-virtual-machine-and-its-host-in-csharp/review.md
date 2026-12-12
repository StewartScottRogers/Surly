<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, recipe.yml (7 cases), recipe.adoc, through-a-vm-socket.cs and verified.yml (status verified 2026-12-11, all seven cases pass, Windows only for four). I did not re-run verify.py.

1. Fitness (items 1 to 3): the Solution does what the Problem asks. The relay is needed because Surl.Api has no vsock listener, and the recipe says so. No option exists only to pass the test. Fine.
2. Truth (items 4 to 7): every Discussion claim traces to a case or a cited source. One sentence claimed that a real guest service "needs no relay: the request ... is the whole recipe", which no case proved. Fixed: it now says only the socket address would change and that no case ran against a real guest. The Linux vsock limit is already stated plainly.
3. Reader (items 8 to 10): readable alone; VM, TCP, CID, GUID are spelled out on first use; no exclamation marks, "simply" or "just". One awkward phrase, "such as `host:` and a port, is a vsock", was reworded.
4. Length (item 14): four Discussion paragraphs ran well over 60 words (the `CurlNetworkOptions` one, the "value says which kind of socket" one at about 130 words, and the `SurlServerOptions` one). I split them into one idea each. No wording was otherwise changed.
5. When not to use (item 13): present (guest with a network; Unix socket recipe linked). Fine.
6. Machine (items 11, 12): the Problem names the socket kinds and the library, so an index search can decide. Case ids and claims are specific, with the exact error text in the patterns. One nit left alone, since I may not change cases: the nothing-listening claim says "VM ID" without spelling out ID; it is in a claim table, not prose.
7. Coverage: Linux vsock and a real guest are untested, honestly stated in the Discussion. No case added.

Minor fixes made, all in recipe.adoc: the paragraph splits (finding 4), the softened relay sentence (finding 2), the reworded vsock sentence (finding 3). No case was changed or added.
