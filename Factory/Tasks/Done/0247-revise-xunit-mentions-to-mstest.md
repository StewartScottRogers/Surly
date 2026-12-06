# Turn the remaining xUnit mentions in six recipes into MSTest
key: revise-xunit-mentions-to-mstest
kind: revision
recipe: surl-share-one-server-across-a-test-class
depends: [revise-smtp-assert-mail-in-an-mstest-fixture]
status: done
## Why
ADR-0019 (the author, 2026-12-06): unit tests in the book are MSTest, never xUnit. After 0246 renames the fixture recipe, these still name xUnit:
- `surl-share-one-server-across-a-test-class` (recipe.adoc): "xUnit makes one per class and disposes it after the last test"
- `surl-stop-servers-cleanly-in-teardown` (recipe.adoc): "xUnit's `DisposeAsync`"
- `surl-send-server-logs-to-test-output` (`log-to-test-output.cs` comments): "as xUnit and NUnit do", "such as xUnit's ..."
- `smtp-collect-mail-as-it-arrives`, `smtp-wait-for-mail-on-a-fake-clock`, `surl-add-an-account-per-test` (See Also): links to the old key, if 0246 did not already change them
## Acceptance
- [x] Each xUnit name becomes its MSTest equivalent: a class's shared state is `[ClassInitialize]` and `[ClassCleanup]`, teardown is `[TestCleanup]`, test output is `TestContext.WriteLine`; an NUnit comparison may stay
- [x] No recipe under `Book/parts` contains "xunit" in any case, except `review.md` history
- [x] Each changed recipe passes `lint.py <key>`, `verify.py <key>` and `build.py --only <key>`
- [ ] A fresh review (the runner's review lane) gives accept for the recipe this task names
## Log
- 2026-12-06 operator: filed from the author's answer to 0243 (ADR-0019).
- 2026-12-06 09:08 lane-2: started as author
- 2026-12-06 lane author: replaced xUnit with MSTest in surl-share-one-server-across-a-test-class (recipe.adoc, class-fixture.cs: [ClassInitialize]/[ClassCleanup]), surl-stop-servers-cleanly-in-teardown ([TestCleanup]; NUnit [TearDown] kept), surl-send-server-logs-to-test-output (TestContext.WriteLine; comments). The three See Also pages already had no xUnit link after 0246. lint.py, verify.py (verified) and build.py --only passed for the three keys; grep for "xunit" under Book/parts finds only review.md history. Fresh review is the runner's lane. No defaults taken.
- 2026-12-06 09:10 lane-2: verify surl-share-one-server-across-a-test-class: exit 0: surl-share-one-server-across-a-test-class: verified
- 2026-12-06 09:10 lane-2: review of surl-share-one-server-across-a-test-class: a separate reviewer run started
- 2026-12-06 09:11 lane-2: review of surl-share-one-server-across-a-test-class: the reviewer run ended after 1 min, exit 0
- 2026-12-06 09:11 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 09:11 lane-2: verify surl-share-one-server-across-a-test-class: exit 0: surl-share-one-server-across-a-test-class: verified
- 2026-12-06 09:11 lane-2: gates passed; done
