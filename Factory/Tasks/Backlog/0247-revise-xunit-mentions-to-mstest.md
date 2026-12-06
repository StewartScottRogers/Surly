# Turn the remaining xUnit mentions in six recipes into MSTest
key: revise-xunit-mentions-to-mstest
kind: revision
recipe: surl-share-one-server-across-a-test-class
depends: [revise-smtp-assert-mail-in-an-mstest-fixture]
status: ready
## Why
ADR-0019 (the author, 2026-12-06): unit tests in the book are MSTest, never xUnit. After 0246 renames the fixture recipe, these still name xUnit:
- `surl-share-one-server-across-a-test-class` (recipe.adoc): "xUnit makes one per class and disposes it after the last test"
- `surl-stop-servers-cleanly-in-teardown` (recipe.adoc): "xUnit's `DisposeAsync`"
- `surl-send-server-logs-to-test-output` (`log-to-test-output.cs` comments): "as xUnit and NUnit do", "such as xUnit's ..."
- `smtp-collect-mail-as-it-arrives`, `smtp-wait-for-mail-on-a-fake-clock`, `surl-add-an-account-per-test` (See Also): links to the old key, if 0246 did not already change them
## Acceptance
- [ ] Each xUnit name becomes its MSTest equivalent: a class's shared state is `[ClassInitialize]` and `[ClassCleanup]`, teardown is `[TestCleanup]`, test output is `TestContext.WriteLine`; an NUnit comparison may stay
- [ ] No recipe under `Book/parts` contains "xunit" in any case, except `review.md` history
- [ ] Each changed recipe passes `lint.py <key>`, `verify.py <key>` and `build.py --only <key>`
- [ ] A fresh review (the runner's review lane) gives accept for the recipe this task names
## Log
- 2026-12-06 operator: filed from the author's answer to 0243 (ADR-0019).
