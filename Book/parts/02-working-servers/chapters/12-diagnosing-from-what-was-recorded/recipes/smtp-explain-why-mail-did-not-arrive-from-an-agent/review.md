<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-explain-why-mail-did-not-arrive-from-an-agent
Verdict: accept with fixes

Checked against REVIEW.md, the Surl README in the pinned sources, and `verify.py` on Windows, 2026-12-04, with the pins in `.rel/p23` (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): 6 of 6 cases passed as received, 7 of 7 after the fixes. `lint.py` reports 0 findings after the fixes. Only this recipe's page was rendered (`build.py --only`).

## Findings
1. Fixed: the title, "Explaining Why Mail Never Arrived", was the same as that of `smtp-explain-why-mail-never-arrived`, so an index could not tell them apart. This recipe is now "Explaining Mail Accepted and Never Delivered", in `recipe.yml` and `recipe.adoc`. `editorial/plan.yml` still holds the old title; it is outside what a reviewer changes.
2. Added a case, `delivered`: the claim in `dialogue` and in the Discussion that anne@example.com gets "the replies a delivered message gets" had no delivered message to compare with. The new case sends to ann@example.com, checks the same two `250` replies and the delivery to her `INBOX`. It needed a `delivered` argument in `explain.cs` (and its header comment); the Discussion now states the result. The six cases that were there are unchanged.
3. Fixed: the Problem named the tools of the answer (`get_exchanges`, `list_mailboxes`) and the conclusion. It now states the reader's problem: sent, nothing refused, never arrived.
4. Fixed: Simple Mail Transfer Protocol (SMTP), Model Context Protocol (MCP), Uniform Resource Locator (URL), JavaScript Object Notation (JSON) and unique identifier (UID) were not spelled out.
5. Fixed: the URL path `shop.example.com` and the port 0 listener were not explained.
6. Fixed: the `550 5.7.1 Relaying denied` refusal did not say why it is the default or what changes which domains are served.
7. Fixed: "the same send is then delivered" under the catch-all followed the outside-domain example and could be read as ann@example.cm; it now names anne@example.com. "Nothing was stored" is now limited to the `mail` store.
8. Fixed: See Also described `smtp-explain-why-mail-never-arrived` as only about a size refusal; it also covers a refused recipient and a discarded one.
9. Not fixed, for the author: the claim of case `events` ends "nothing was stored anywhere", but the case looks only at `store_changed` events in the `mail` store. "Nothing was stored in the mail store" would say what is tested.
