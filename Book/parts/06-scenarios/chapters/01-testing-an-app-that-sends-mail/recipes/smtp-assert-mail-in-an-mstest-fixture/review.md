<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-assert-mail-in-an-mstest-fixture

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and the MSTest rule in Book/AI.md. Read recipe.yml, recipe.adoc, mail-fixture.cs and verified.yml (status verified, all five cases pass on windows, Surl.Api 0.1.16, Curl.Api 0.4.0-preview.11). I did not re-run verify.py.

1. Fixed (item 4): the Discussion said the server discards mail for an unknown address in `example.com`. No case here shows it. The `stranger` case shows only that the catch-all collects such mail. I reworded the sentence to attribute the claim to `<<smtp-serve-a-mail-domain>>` and to say this recipe has no case for it. Left for the author: add a case, or accept the attribution.
2. Note (item 4): "the cost of a start is paid once" is a restatement of the class-scoped `[ClassInitialize]`, not a measurement. It is harmless; no change made.
3. Note (item 4): the `no-reset` case depends on MSTest running tests in written order, and the Discussion says so. The case passes, so the dependence is proven for this host, not for every MSTest setting.
4. Note (item 7): the relay refusal for addresses outside `example.com` is stated and deliberately left unclaimed here, with a pointer. That fits item 8, since the recipe reads alone.
5. Checked and fine: Problem and Solution match (items 1, 2); every option used (`MailDomains`, `Mailboxes`, `MailCatchAlls`, port 0, `afterUid`, `--test-parameter`) is explained for this recipe (6); acronyms are spelled out (9); no exclamation marks, "simply" or "just" (10); no xUnit names anywhere; the case ids and claims are specific enough to port from (12).
