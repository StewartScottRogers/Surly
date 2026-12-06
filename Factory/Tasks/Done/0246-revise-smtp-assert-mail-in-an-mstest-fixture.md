# Make smtp-assert-mail-in-an-xunit-fixture an MSTest recipe, renamed smtp-assert-mail-in-an-mstest-fixture
key: revise-smtp-assert-mail-in-an-mstest-fixture
kind: revision
recipe: smtp-assert-mail-in-an-mstest-fixture
depends: []
status: done
## Why
ADR-0019 (the author, 2026-12-06): unit tests in the book are MSTest, never xUnit. This recipe's title and Problem promise a fixture that works in xUnit, its cases check it through a hand-written runner, and its key carries "xunit". The author chose to rename the key, with the old address forwarding to the new (`RENAMED_RECIPES` in `Book/build/site.py` already maps it).
## Acceptance
- [x] This task's `recipe:` line says `smtp-assert-mail-in-an-mstest-fixture` once the folder has moved, so the runner's gates check the renamed recipe (the runner reads the task file again after the author's run)
- [x] The folder, `key`, anchor `[[...]]` and title become `smtp-assert-mail-in-an-mstest-fixture` ("Asserting Mail in an MSTest Fixture" or a title of that shape), moved with `git mv`; every `<<smtp-assert-mail-in-an-xunit-fixture>>` in other recipes points at the new key
- [x] The solution is an MSTest test class that runs: the class's surl server is started in `[ClassInitialize]` and stopped in `[ClassCleanup]`, the store is reset in `[TestInitialize]` or `[TestCleanup]`, and the cases check real test results. Pin MSTest like any other package (`packages.yml`, `#:package` or `#:sdk MSTest.Sdk@<version>`), at an exact version from nuget.org
- [x] No xUnit names remain in the recipe (IClassFixture, IAsyncLifetime, [Fact], ITestOutputHelper); `xunit-shared-context` is replaced by MSTest's own documentation in the bibliography, and removed there if nothing else cites it
- [x] `lint.py <new key>`, `verify.py <new key>` and `build.py --only <new key>` pass; the Log names every default taken
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-06 operator: filed from the author's answer to 0243 (ADR-0019).
- 2026-12-06 08:52 lane-1: started as author
- 2026-12-06 author lane: done. `git mv` to `smtp-assert-mail-in-an-mstest-fixture`; key, anchor, title ("Asserting Mail in an MSTest Fixture"), `plan.yml`, `facts/mail.md` and the four cross-references (`smtp-collect-mail-as-it-arrives`, `smtp-wait-for-mail-on-a-fake-clock`, `surl-add-an-account-per-test`, `surl-share-one-server-across-a-test-class`) renamed. `mail-fixture.cs` is a real MSTest class on `#:sdk MSTest.Sdk@4.5.3`: server in `[ClassInitialize]`, stopped in `[ClassCleanup]`, store reset in `[TestInitialize]`; `dotnet run` is the test host. `MSTest.Sdk: "4.5.3"` added to `packages.yml` (latest stable on nuget.org). Bibliography: `xunit-shared-context` replaced by `mstest-documentation` (nothing else cited it). `lint.py <key>` 0 findings; `verify.py <key>` verified, 5 of 5 cases pass (windows, .rel/p26); `build.py --only <key>` rendered. Not run: review lane (the runner's); the old `review.md` is kept and is stale (it names xUnit), the reviewer's replaces it.
  Defaults taken: (1) MSTest.Sdk at 4.5.3, the newest stable release; (2) the bug each case picks goes in through `--test-parameter mode=<name>` and `TestContext.Properties`, since the test host takes no other arguments; (3) cases use `stdout-matches`, because the host prints durations and a temp path, and exit `2` for a failed run (the host's code, so `exit-codes: [0, 2]`); (4) the `no-reset` case relies on MSTest's default in-order execution, and the Discussion says so; (5) the "reuse in a project" paragraph shrank to what a case proves. No question for the author. Left to 0247: xUnit names in the other three recipes, which are outside this task.
- 2026-12-06 09:07 lane-1: verify smtp-assert-mail-in-an-mstest-fixture: exit 0: smtp-assert-mail-in-an-mstest-fixture: verified
- 2026-12-06 09:07 lane-1: review of smtp-assert-mail-in-an-mstest-fixture: a separate reviewer run started
- 2026-12-06 09:08 lane-1: review of smtp-assert-mail-in-an-mstest-fixture: the reviewer run ended after 1 min, exit 0
- 2026-12-06 09:08 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-06 09:08 lane-1: verify smtp-assert-mail-in-an-mstest-fixture: exit 0: smtp-assert-mail-in-an-mstest-fixture: verified
- 2026-12-06 09:08 lane-1: gates passed; done
