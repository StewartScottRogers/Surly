<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-watch-a-resource-change-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, recipe.yml, recipe.adoc, observe.cs and verified.yml, with the pins of `.rel/p25` (surl-mcp 0.1.16 from Surl release v0.1.16, curl-mcp from release v0.4.0-preview.10, which reports 0.4.0.0) on windows, 2026-12-05: after the fixes below, `lint.py` of this recipe has 0 findings, `verify.py` passes 5 of 5 cases, and `build.py --only` renders it. No case was changed or added.

## Findings

All fixed by the reviewer.

1. observe.cs did not look at the answer from `put_file`. A failed call would still have printed `put_file done`, the observer would still have been sent nothing, and `put-file-not-at-once` would have passed without the file being replaced. The program now throws if the call answers an error. The expected output is the same.
2. The Discussion said that without `--allow-uploads` "the file is unchanged". No case reads the file afterwards. Removed.
3. "`surl` notifies at once only for a change made over CoAP" claimed more than the two other ways tried (HTTP `PUT` and `put_file`). Narrowed to the ways tried here. "The observer is sent nothing" now reads "nothing new", since it has already been sent the registration's answer. "`put_file` ... answers too" now reads "answers without an error".
4. "An agent's host may run two calls at once", citing the MCP specification, had no case and was not a restatement of one. Replaced with what follows from the program: an agent that waits for each tool call before making the next cannot make the change while the observation runs. The specification stays in See Also.
5. "Both hosts" were never named, so the recipe could not be read alone. The Solution sentence now names `surl-mcp` and `curl-mcp`, says that `surl-mcp` starts the CoAP server, and the Discussion says `start_server` is a `surl-mcp` tool.
6. MCP, URL, HTTP and RFC were not spelled out on first use. Spelled out.
7. The Discussion did not say why writes are refused by default. Added: with the two options, anyone who can reach the port can replace or delete the files (the same reason `coap-watch-a-resource-change` gives).

## Note, not a fault of this recipe

`Book/build/packages.yml` pins `Surly.Curl.Mcp` at 0.4.0-preview.8, which is what mcp.json names, while `.rel/p25` runs curl-mcp from 0.4.0-preview.10. verified.yml records only 0.4.0.0, so it does not show which of the two was run.
