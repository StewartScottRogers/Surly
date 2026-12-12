<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-file-run-a-rest-client-file-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, run-http-file.cs and verified.yml (all six cases pass on Windows; I did not re-run verify.py).

1. Fitness (1 to 3): the Solution does what the Problem asks. The `drifted` argument is a test hook that makes the drift case possible, and the prose says so; it is not a needless option. No finding.
2. Fixed (item 9): "VS Code" was used in the Problem without being spelled out. It now reads "Visual Studio Code (VS Code)". "API", "HTTP" and the other acronyms are spelled on first use.
3. Fixed (item 14): five Discussion paragraphs ran past 60 words or held two ideas (the `FromHttpFile` and format paragraph, the environment and `$shared` paragraph, the `processEnv` and call-order paragraph, the server options and plaintext paragraph, the refusal and `FailedInit` paragraph, the failing-request paragraph). I split each at the idea boundary. No wording of any claim changed by the splits.
4. Fixed (items 4, 5): the wrong-recipe paragraph said the expander "does not support" request variables (`# @name`, `{{name.response.body...}}`), but only `{{$guid}}` has a case. It now says request variables are "not exercised here" and attaches the `FailedInit` claim to `{{$guid}}` alone. No case was changed or added. To state the request-variable refusal as fact, add a case with a file using `# @name`.
5. Not fixed, for the author (item 4): "against a real deployment the environment would name an `https://` address and the option would stay off" is advice with no case. It cites surl-readme, which is acceptable as a citation, but it is not something the test proved.
6. Not fixed, for the author (item 4): "Requests are separated by lines that start with `###`" and "`Code` the number `curl` would exit with" are plain format and cross-program claims. The solution and error cases agree with them, but none tests them directly.
7. Items 6, 7: every option used (`AllowUploads`, `Accounts`, `AllowPlaintextAuthentication`, `Files`, the environment argument) is explained for its use here, and the plaintext refusal's loosening option is named. No finding.
8. Items 8, 10 to 13: the recipe reads alone, the voice is right with no exclamation marks, "simply" or "just", the Problem is machine-decidable, and the cases carry specific claims and regexes a port could implement. The wrong-recipe paragraph links the alternatives and the See Also names the console and agent twins and the CI server recipe.
