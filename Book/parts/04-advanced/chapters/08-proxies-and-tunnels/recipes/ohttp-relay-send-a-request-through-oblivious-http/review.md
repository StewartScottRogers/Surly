<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-send-a-request-through-oblivious-http

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run. The stand-in cases need `python3` on PATH; here it was a copy of python.exe in a temporary environment.

1. Serious: the printed Solution, run.sh and run.ps1 did not start `surl`. The build prints only servers whose port the Solution command names, and the target's port was named only in the gateway command. The Solution URL is now `http://surl.test:{{port}}/hello.txt`, and the Discussion says the gateway maps the name whatever the port.
2. Added how to stop the three background servers.

## Earlier review

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14. I read `recipe.yml`, `recipe.adoc`, `verified.yml` and `ohttp.py`, ran `lint.py` (no findings for this recipe) and ran `verify.py ohttp-relay-send-a-request-through-oblivious-http` on Windows with the newest `.rel` pins: verified, all 21 cases pass.

1. Fixed (item 4). The Discussion said that with a keys file "the transfer itself contacts only the relay". No case proves it: `keys-from-a-file` shows only that the transfer works, and `ohttp.log` does not record key fetches. I reworded it to what the case proves: "the transfer reads the keys from that file". I changed no case.
2. Fixed (item 14). The `-d` paragraph ran to about 110 words and held four ideas. I split it into three paragraphs: the body and `PUT`, what the gateway's line shows, and why `surl` takes `PUT` alone and why `--allow-anonymous` is used. The words are unchanged.
3. Fixed (item 9). `URL` was not spelled out. First use in the Discussion now reads "the relay's address as a URL (Uniform Resource Locator)".
4. For the author, no change (item 5). "Neither alone can tie the request to you, as long as the two are run by different people" and "on a real network the gateway would see the relay's address and never yours" have no case. One machine cannot test them. They restate RFC 9458, which the recipe cites; the second is hedged to "on a real network". Acceptable.
5. For the author, no change. `verified.yml` lists `platforms: [windows]` only. The Linux and macOS runs are owed; the `recipe.yml` header says so.
6. Passes, no change. The Problem is the reader's and names both options (items 1, 2, 11). Every option used (`--ohttp-relay`, `--ohttp-keys`, `--extended-help`, `-s`, `-S`, `-o`, `-w`, `-i`, `-f`, `-A`, `-H`, `-I`, `-T`, `-d`, `-X`, and `surl`'s `--directory`, `--allow-uploads`, `--allow-anonymous`) is explained for what it does here (item 6). Each refusal is accounted for: `405` for a `POST` (`PUT` alone takes uploads), exit 2 for `-I` and `-T`, exit 22 for a relay that answers 404, and the Basic versus Digest reason for `--allow-anonymous` (item 7). Every exit code in `exit-codes` has a case (item 12). The recipe says when not to use it and links `http-run-a-test-proxy` and `masque-run-http3-through-a-masque-proxy` (item 13). The voice has no exclamation marks, "simply" or "just" (item 10).
