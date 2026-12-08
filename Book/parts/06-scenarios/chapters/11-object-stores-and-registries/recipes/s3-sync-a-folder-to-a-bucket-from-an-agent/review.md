<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-sync-a-folder-to-a-bucket-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, with recipe.yml, recipe.adoc, program.cs, mcp.json and verified.yml (verified on windows, 2026-12-07, surl-mcp 0.1.18, curl-mcp 0.4.0.0 from pins .rel/p31: 12 of 12 cases pass); after the fixes, `lint.py` reports 0 findings and `build.py --only` renders the recipe. verify.py was not re-run, because only prose changed.

## Findings

1. Revision 0307 is done as asked. The `events-debug` branch is gone from `program.cs`. `StoreChangedEventsAsync` stays because `CountStoredPutsAsync` uses it. Every branch left in the program is run by a case. mcp.json differs only in line endings. No fix needed.
2. Truth (4, 5), fixed. "SigV4 ... is refused over HTTP/2 by `surl` for now" and "`s3://` itself is always HTTP/1.1" had no case here or in the SigV4 recipes. I replaced them with what the cases show: `--aws-sigv4` signs with AWS Signature Version 4 and `--http1.1` keeps the signed request on HTTP/1.1. "Only a listing in XML carries it" is now "the `s3://` listing gives names only", which the solution case shows. To restore the HTTP/2 reason, add a case where a SigV4 listing without `--http1.1` is refused.
3. Reader (9), fixed. These acronyms are now spelled out on first use: AWS (Problem), ETag (Solution), URL, XML and HTTPS (Discussion).
4. Truth (6), fixed. `-sS`, which every curl call passes, was not in the Discussion. One clause now says what it does here.
5. Truth (7), fixed. The refusals gave the loosening options but not why refusing is the default. One sentence now says why: a server started to be read cannot be filled or explored by accident, and `--allow-uploads` and `--list-directories` are the options that loosen it.

Cases: none added, none changed.
