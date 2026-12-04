<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-serve-two-mail-domains-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, the `wait_for_event` filter source of Surl v0.1.16, and `verify.py` with the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, dotnet 11.0.100) on windows, 2026-12-03: the 7 original cases passed as written; after the fixes below, lint reports 0 findings and all 10 cases pass.

## Findings
1. Fixed, case added. Both refused-login cases had no control: no case showed that any IMAP login succeeds, so exit 67 did not prove that the password or the name was the cause. Added `right-password` (`ann@one.test` with its own password, exit 0) and said so in the Discussion.
2. Fixed. "A server that took mail for any domain would be an open relay, so the refusal is the default" had no case. The sentence now says what the new cases show: the check comes with `--mail-domain`.
3. Fixed. The loosening option was not named (rubric 7). The Discussion now names `--allow-anonymous` and says it drops the login and the domain check together.
4. Added cases for findings 2 and 3: `no-domain-takes-any` and `anonymous-drops-domains`. No existing case changed. `serve-brands.cs` gains the modes `login`, `no-domain` and `anonymous`, their header comments, and the changed server arguments for the last two. The solution's path and output are the same, but the program the book prints is longer.
5. Fixed. "so a sender cannot use the server to learn which addresses exist" claimed more than the case shows. It now says the reply does not tell the sender that there is no such mailbox.
6. Fixed. `read_message` "setting no flag" had no case; removed.
7. Fixed. Spelled out Model Context Protocol (MCP), Simple Mail Transfer Protocol (SMTP) and JavaScript Object Notation (JSON), moved the Internet Message Access Protocol (IMAP) expansion to its first use, and named the two hosts, which the Solution called only "both hosts".
8. Left. `unknown-in-domain` claims the message is discarded. It shows that nothing is delivered under `cy@two.test` within 2 s (the `name` filter also matches that owner's mailboxes) and that the owner has no mailboxes. It would not notice a copy delivered to another owner. A stricter wait, on any `store_changed` event in the `mail` store, means changing the case, which a reviewer may not do.
9. Left, outside this recipe. The console recipe's review already points to the same "open relay" and "which addresses exist" wording in `smtp-serve-two-mail-domains-in-csharp` and in other mail triplets.
