# Write the recipe compression-dictionary-receive-a-dictionary-compressed-response
key: write-compression-dictionary-receive-a-dictionary-compressed-response
kind: recipe
recipe: compression-dictionary-receive-a-dictionary-compressed-response
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `compression-dictionary` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `compression-dictionary-receive-a-dictionary-compressed-response`). The surface is the console (surl and curl).

Title: Receiving Responses Compressed with a Shared Dictionary
Place: `Book/parts/04-advanced/chapters/01-newer-http/recipes/compression-dictionary-receive-a-dictionary-compressed-response/`
Task, from the reader's side: Your site serves dictionary-compressed responses (dcb, dcz), and you want curl to store the dictionary a server offers and use it on the next request with --compression-dictionary.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold compression-dictionary-receive-a-dictionary-compressed-response` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `compression-dictionary` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py compression-dictionary-receive-a-dictionary-compressed-response` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py compression-dictionary-receive-a-dictionary-compressed-response` and `build.py --only compression-dictionary-receive-a-dictionary-compressed-response` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 22:17 lane-1: started as author
- 2026-12-10 lane-1 (author): written. Recipe `compression-dictionary-receive-a-dictionary-compressed-response` in `Book/parts/04-advanced/chapters/01-newer-http/recipes/`, scaffolded with `plan.py scaffold`. Found: surl 0.1.18 has no server for this (`surl --help all` lists no response header, Use-As-Dictionary, dcb or dcz option), so the site is a fixture, `dict-server.py` (Python standard library only), as for masque (0387) and ohttp (0388); surl serves the same file in one case, as a server that offers no dictionary. The standard library has no Brotli, and no Zstandard before 3.14 (CI runs 3.12), so the fixture cannot compress: it sends two streams made once here (`brotli -q 11 -D app.v1.js -c app.v2.js`, Brotli 1.2.0; `compression.zstd.compress(..., zstd_dict=ZstdDict(v1, is_raw=True))`, Python 3.14) and its comment says so; curl decoding them back to app.v2.js is the proof the stored dictionary was used. The recipe says all this. 11 cases: solution (store, then 55 bytes of dcb for 252, decoded), the store folder (`<sha256 hex>.dictionary` and `.metadata`), the headers sent (Available-Dictionary, Dictionary-ID, `Accept-Encoding: dcb, dcz`; none before the dictionary is held; offered again on refetching app.v1.js, which `/app.*.js` covers), dcz (63 bytes), no option (252 bytes, nothing sent), a URL outside the match (nothing sent), `-H Accept-Encoding` (nothing advertised), `--compressed` (`deflate, gzip, br, zstd, dcb, dcz`, still decoded), wrong dictionary hash (exit 61, `Failed to decode the dcb body: the stream header is WrongDictionary`), surl offers none (252 bytes), the `--extended-help` line. One expectation was the book's fault and was corrected: I first expected the refetch of app.v1.js to send no Available-Dictionary; curl sends it, as RFC 9842 and Curl ADR-1154 match by pattern, and the dictionary's own URL matches. Not claimed (no case): the body held until the transfer ends when a dictionary is advertised (ADR-1171), dictionary expiry (not implemented, ADR-1154), `CURL_EXTENSIONS=0` refusal. Defaults taken: tier advanced, chapter 01-newer-http, title kept (as planned); `protocols: [compression-dictionary]`; schema 1; fixture server with precomputed streams; only Windows run. Added bibliography keys `curl-adr-1154`, `rfc7932`, `rfc8878`. Gates: `lint.py <key>` clean but for the two forward references to the planned C# and agent twins (allowed); `verify.py <key>` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 11 of 11; `build.py --only <key>` clean; plan row `drafted` (`plan.py check` agrees). Inbox line written, with the question whether Surl should get a dictionary-compression server; default meanwhile: the fixture stays. Review lane still to run.
- 2026-12-10 22:24 lane-1: verify compression-dictionary-receive-a-dictionary-compressed-response: exit 0: compression-dictionary-receive-a-dictionary-compressed-response: verified
- 2026-12-10 22:24 lane-1: review of compression-dictionary-receive-a-dictionary-compressed-response: a separate reviewer run started
- 2026-12-10 22:26 lane-1: review of compression-dictionary-receive-a-dictionary-compressed-response: the reviewer run ended after 3 min, exit 0
- 2026-12-10 22:26 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-10 22:27 lane-1: verify compression-dictionary-receive-a-dictionary-compressed-response: exit 0: compression-dictionary-receive-a-dictionary-compressed-response: verified
- 2026-12-10 22:27 lane-1: gates passed; done
