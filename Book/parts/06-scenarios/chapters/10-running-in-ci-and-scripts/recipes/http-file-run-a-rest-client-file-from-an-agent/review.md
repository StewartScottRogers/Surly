<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-file-run-a-rest-client-file-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), reading `recipe.yml`, `recipe.adoc`, `verified.yml` (status verified, 2026-12-11, Windows, all eight cases pass) and `run-http-file.cs`. verify.py was not re-run because `verified.yml` is from today and nothing in the specification changed. After the fixes, `lint.py` reports nothing for this recipe.

1. Fitness (1 to 3): the Solution answers the Problem as it is stated. The agent starts the server, writes the environment file, and runs the team's .http file with a named environment. The `solution` case proves this, and `another-environment` proves the environment really chooses the target. `--allow-plaintext-auth` is there only because the test server listens on plain HTTP. The Discussion says so and says the option stays off against an `https://` deployment, so it is not unexplained scaffolding. No change.

2. Truth (4 to 6): every claim in the Discussion maps to a case: file order and read-back, `--http-env` with `$shared`, the two exit-2 stops, `-f` reaching the first request only, `--fail-early`, `PathRefused`, and request variables. The trimmed body (`written by CI` with no newline) is proven by the exact `stdout` of `solution`. The plain-HTTP token refusal has no case but cites `surl-readme`, which item 5 accepts. Every option used is explained in this recipe's own terms. No change.

3. Item 7, the refusal by `curl-mcp`: the Discussion explained `PathRefused` but did not say how to loosen it. Fixed: I added one sentence saying that a file kept elsewhere needs `CURL_MCP_ROOT` to name a folder that holds it. This restates what the root confinement in the first paragraph already says; it makes no new behavioural claim.

4. Item 9, acronyms: the Problem wrote "VS Code" with no expansion. Fixed: it now says "Visual Studio Code". The product name "VS Code REST Client" in the Discussion stays as written, because it is a name and it cites `vscode-restclient`. CI appears only inside code literals (`written by CI`, the `ci` environment), not in prose.

5. Item 14, paragraph length: two paragraphs ran over 60 words: the `--http-file` format paragraph (64 words) and the closing wrong-recipe paragraph (71 words). Fixed: I split each into two at the sentence boundary. No words were changed.

6. Items 8, 10, 11, 12 and 13: the recipe reads on its own, and See Also gives pointers, not prerequisites. The voice is dry, with no exclamation marks, "simply" or "just". The Problem is specific enough to pick from the index: an agent, a .http file and a named environment. The case ids and claims carry the exact stderr texts and exit codes a port would need. The recipe says when not to use it (one request needs another's response) and what to do instead. It links the console twin. No change.

I added no cases and changed none of the existing ones.
