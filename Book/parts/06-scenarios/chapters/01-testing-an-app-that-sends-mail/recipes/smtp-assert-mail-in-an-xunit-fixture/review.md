<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-assert-mail-in-an-xunit-fixture
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml` (five cases), `recipe.adoc`, `mail-fixture.cs` and `verified.yml`, with a fresh `lint.py` (0 findings) and `verify.py` run on windows with the `.rel/p26` environment (all five cases pass; the recorded versions are Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.11). I did not see the author's run.

## Findings
1. **Fitness (1 to 3): pass.** The Solution does what the Problem asks: one server for the class, a reset before each test, and an assertion over everything in the store. The catch-all mailbox is needed, not decoration: the `stranger` case shows a stray copy fails the tests, and the Discussion explains why it would otherwise be discarded unseen. Title and first sentence match how a C# tester would search.
2. **Truth (4 to 7): pass, with two claims that have no case.** Every behaviour the Discussion states is a case (`solution`, `sends-twice`, `no-reset`, `stranger`, `wrong-person`), and the Discussion says it does not run xUnit and makes no claim about a refused send or an address outside `example.com`. Two statements are not cases: (a) the paging loop in `AssertMailAsync` (`HasMore`, `afterUid`) is described, but no case holds more than one page, so only its description is claimed, not its behaviour; (b) the path `example.com` being the name `curl` gives in its `EHLO` greeting is cited to nothing here. Neither blocks acceptance; the author may want a many-messages case or to cite the `curl` documentation for (b).
3. **Reader (8 to 10): pass.** The recipe reads alone; the three `<<...>>` links are pointers. No exclamation marks, "simply" or "just". One acronym was unexplained (fixed below).
4. **Machine (11, 12): pass.** Case ids are specific, and every failing case prints the exact message a port must reproduce.
5. **Minor wording, left for the author.** The Solution is two sentences where AI.md asks for one; the `solution` claim says "the whole store" while the fixture reads the `INBOX` of four mailboxes (the Discussion states this correctly).

## Minor fixes made
1. `recipe.adoc`, Discussion: spelled out `EHLO` as Extended HELLO at first use (rubric 9). `lint.py` reports 0 findings after it.

No case was added or changed.
