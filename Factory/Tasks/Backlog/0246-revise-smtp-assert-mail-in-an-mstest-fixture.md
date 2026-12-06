# Make smtp-assert-mail-in-an-xunit-fixture an MSTest recipe, renamed smtp-assert-mail-in-an-mstest-fixture
key: revise-smtp-assert-mail-in-an-mstest-fixture
kind: revision
recipe: smtp-assert-mail-in-an-xunit-fixture
depends: []
status: ready
## Why
ADR-0019 (the author, 2026-12-06): unit tests in the book are MSTest, never xUnit. This recipe's title and Problem promise a fixture that works in xUnit, its cases check it through a hand-written runner, and its key carries "xunit". The author chose to rename the key, with the old address forwarding to the new (`RENAMED_RECIPES` in `Book/build/site.py` already maps it).
## Acceptance
- [ ] This task's `recipe:` line says `smtp-assert-mail-in-an-mstest-fixture` once the folder has moved, so the runner's gates check the renamed recipe (the runner reads the task file again after the author's run)
- [ ] The folder, `key`, anchor `[[...]]` and title become `smtp-assert-mail-in-an-mstest-fixture` ("Asserting Mail in an MSTest Fixture" or a title of that shape), moved with `git mv`; every `<<smtp-assert-mail-in-an-xunit-fixture>>` in other recipes points at the new key
- [ ] The solution is an MSTest test class that runs: the class's surl server is started in `[ClassInitialize]` and stopped in `[ClassCleanup]`, the store is reset in `[TestInitialize]` or `[TestCleanup]`, and the cases check real test results. Pin MSTest like any other package (`packages.yml`, `#:package` or `#:sdk MSTest.Sdk@<version>`), at an exact version from nuget.org
- [ ] No xUnit names remain in the recipe (IClassFixture, IAsyncLifetime, [Fact], ITestOutputHelper); `xunit-shared-context` is replaced by MSTest's own documentation in the bibliography, and removed there if nothing else cites it
- [ ] `lint.py <new key>`, `verify.py <new key>` and `build.py --only <new key>` pass; the Log names every default taken
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-06 operator: filed from the author's answer to 0243 (ADR-0019).
