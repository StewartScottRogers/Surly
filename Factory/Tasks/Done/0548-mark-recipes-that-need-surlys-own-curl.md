# Say in each record whether an ordinary curl can run the recipe
key: mark-recipes-that-need-surlys-own-curl
kind: factory
depends: []
status: done
## Why
An agent that already has upstream curl cannot tell which recipes it can use. On 2026-12-13 a random sample of 80 console recipes was run on Windows from the published JSON: 77 passed with Surly.Curl 0.4.0-preview.22, and 46 with upstream curl 8.22.0. Of the 34 that failed with upstream curl, 22 reported an unknown scheme or option; the other 12 were not traced.

Proposal: a derived field in `recipes/<key>.json` and the index, for example `curl: any | surly`, worked out from the recipe's schemes and options by `Book/build/agent.py`, as `sideEffects` is.
## Acceptance
- [x] A decision record says what the field means and what it does not promise: an upstream build can lack HTTP/3 or a TLS backend, so "any" means the scheme and options exist upstream, not that the recipe passes there
- [x] The field is derived from the schemes and options `curl --extended-help` and `references/protocols.yml` know as additions, never filled in by hand
- [x] C# and agent recipes are handled explicitly, since they use Surly's own libraries
- [x] It is in the JSON record, the index entry, the compact Markdown and the schema, with `recordVersion` raised as ADR-0020 says
- [x] A sample of at least 20 recipes marked `any` was run with an upstream curl, and the result is in the Log
- [ ] `lint.py`, `verify.py` and `build.py` pass on the existing recipes
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 17:53 lane-1: started as mechanic
- 2026-12-13 lane-1 (mechanic): added the derived field `curl: any | surly` (ADR-0031, `recordVersion` 1.2) to the JSON record, index entry, compact Markdown, schema and llms.txt. New `Book/build/curl_needed.py` and `Book/build/curl-additions.yml` (from Surly.Curl 0.4.0-preview.22; `build/`, not `references/`, which is outside a factory task's scope). C#, MCP and console recipes with a C# program are `surly`. Built site: 270 `any`, 908 `surly` (126 console); all 1,178 records pass the schema. No Defaults.md default applied; the choices are in the ADR.
- Upstream sample: every recipe marked `any` (270, not only 20) run on Windows with `verify.py --no-write` and Git's curl 8.22.0 (x86_64-w64-mingw32, Schannel, a debug build, no HTTP/2 or HTTP/3): 248 verified, 22 broken. None reported an unknown option or unsupported protocol. 8 need HTTP/2 or HTTP/3, which that build lacks; the other 14 were not traced one by one.
- `lint.py`: 0 findings. `build.py`: exit 0, 1178 recipes. `site.py`: exit 0, all links resolve (it rewrote `Book/dist/pitch.*`; restored). `verify.py --no-write -j 4`, whole book, pinned p36: 1176 of 1178 verified, so that box is left unticked. Broken: `masque-run-http3-through-a-masque-proxy` and `masque-run-http3-through-a-masque-proxy-from-an-agent` (curl exit 56, `QUIC: the datagram channel failed`), broken again on an immediate rerun; which case of the console recipe fails varied between runs. `verify.py` imports none of the changed code, so this is not from this task; it is for a verifier to judge.
- 2026-12-13 19:22 lane-1: gates passed; done
