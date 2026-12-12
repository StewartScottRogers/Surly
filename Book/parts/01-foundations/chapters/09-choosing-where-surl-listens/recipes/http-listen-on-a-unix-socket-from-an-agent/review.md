<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-listen-on-a-unix-socket-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, using recipe.yml, recipe.adoc, on-a-socket.cs and verified.yml (status verified 2026-12-11, windows only: surl-mcp 0.1.18, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0, dotnet 11.0.101; all 6 cases pass). I did not re-run verify.py; the recorded result is current for the pins.

1. Fitness (1 to 3): the Problem and Solution match. The solution case covers start, fetch through the socket, the exchange record and the stop. The `transfer` tool is shown only as the thing that does not work, which is a case, not an extra option. No option exists only to pass the test.
2. Truth (4 to 7): every Discussion claim maps to a case. `log_lines` and `bound_urls` are exercised by `solution`, `exit_code_name` by `solution` and `file-exists`. Both refusals (outside the root; socket not in `CURL_MCP_SOCKETS`) give a reason and name the option that loosens them. One wording is not tested: "`surl` never deletes a file it did not make" is a general claim; the case shows only that this file was left as it was. It is cited to `surl-readme`, so I left it.
3. Fix, item 9: "URL" was used in the Solution before any expansion. Spelled out as Uniform Resource Locator (URL) at its first use.
4. Fix, item 14: three Discussion paragraphs ran 100 to 200 words, several ideas each. Split into nine paragraphs, one idea each, with no change of wording.
5. Fix, item 13: the recipe did not say when not to use it. I added a closing Discussion paragraph pointing a console reader to the two console and C# recipes in See Also, and a reader who needs a port rather than a socket to the TCP recipe. It restates scope and adds no claim, so it needs no case.
6. Reader and machine (8, 10 to 12): the recipe reads alone (cross-references are See Also pointers only), the voice is dry with no exclamation marks, "simply" or "just", and the case claims name the tool, the option, the failure kind and the exit code, so a port could implement from them.
7. Note, not a fix: the macOS and Linux status is "not yet verified" (verified.yml lists windows only). That is for the verifier and CI, not a defect in the prose.

No case was changed or added.
