# Revise mldsa-verify-require-a-post-quantum-certificate-in-csharp: pass on every platform, every run
key: revise-mldsa-verify-require-a-post-quantum-certificate-in-csharp-linux-macos
kind: revision
recipe: mldsa-verify-require-a-post-quantum-certificate-in-csharp
depends: []
status: done
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS, case `forged-signature-refused` gets `the issuer of certificate 0 is not in the server's chain, so its ML-DSA signature cannot be verified`, and on macOS case `solution` is refused with `unable to get local issuer certificate (20)`. The console twin had the same and was revised by task 0532 (which passes now): do what it did. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
- 2026-12-11 21:15 lane-1: started as author
- 2026-12-11 lane (author): did what task 0532 did to the console twin, from the CI log of run 48915186341 (Ubuntu and macOS shard 8). Platform differences, no Curl fault filed:
  - Linux and macOS: forged leaf refused with `the issuer of certificate 0 is not in the server's chain...`; Windows says `the ML-DSA-65 signature of certificate 0 does not verify`. Case split into `forged-signature-refused-on-windows` and `forged-issuer-not-found-on-linux-and-macos`; prose says so.
  - macOS only: `solution` is refused (`PeerFailedVerification`, `unable to get local issuer certificate (20)`). `solution` is now `platforms: [windows, linux]`; new case `solution-refused-on-macos`; prose says so. Cause is an inference, not proven.
  - default taken: platform difference rather than Curl fault (same as 0532); the planner may file it if the author thinks otherwise.
  - Local (Windows, .rel/p34): lint 0 findings; verify `verified`; build --only clean. Linux and macOS claims rest on the CI log text; the next CI run is the proof, so those Acceptance boxes stay unticked. Review lane not run by me.

- 2026-12-11 21:18 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-in-csharp: exit 0: mldsa-verify-require-a-post-quantum-certificate-in-csharp: verified
- 2026-12-11 21:18 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-in-csharp: a separate reviewer run started
- 2026-12-11 21:19 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 21:19 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 21:20 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-in-csharp: exit 0: mldsa-verify-require-a-post-quantum-certificate-in-csharp: verified
- 2026-12-11 21:20 lane-1: gates passed; done
