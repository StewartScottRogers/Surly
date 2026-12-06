<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0019: Unit tests are MSTest, never xUnit; a renamed recipe's old address forwards to the new

## Status

Accepted, 2026-12-06, by the author ("never do xunit. use normal unit tests"; asked which, "MSTest"; asked about the key, "Rename, keep a redirect"). Answers task 0243's decision-pending entry in `Factory/Decisions-Inbox.md`. Amends the "never changes once published" rule for recipe keys in `Book/AI.md`.

## Context

Task 0243 revised `smtp-assert-mail-in-an-xunit-fixture`, whose title and Problem promise a fixture that works in xUnit while its cases check the fixture through a hand-written runner. The review offered (a) pin xUnit and run a real test, or (b) reshape the fixture for xUnit and say the recipe does not run it. The author chose neither: the book uses MSTest. Six other recipes name xUnit in passing (a See Also link to that recipe, `DisposeAsync`, a class fixture, test output). The recipe's key, and so its published address, contains "xunit", and keys were never to change once published.

## Decision

1. **Unit tests in the book are MSTest** (`[TestClass]`, `[TestMethod]`, `[ClassInitialize]` and `[ClassCleanup]`, `[TestCleanup]`, `TestContext`). No recipe, program, prose or key names xUnit. `Book/AI.md` says so among its rules that do not bend.
2. **`smtp-assert-mail-in-an-xunit-fixture` becomes `smtp-assert-mail-in-an-mstest-fixture`**: an MSTest test class that runs, pinned like any other package, with the folder, key, anchor, title and every cross-reference renamed (task 0246). The other xUnit mentions become their MSTest equivalents (task 0247).
3. **A renamed recipe's old address forwards to the new one.** `RENAMED_RECIPES` in `Book/build/site.py` maps old key to new; the website writes the old `recipes/<old>.html` as a page that forwards at once, names the new page as canonical and asks search engines not to index it. The old page is written only once the new key exists. This is the only way a published key may change, and each use needs a decision record.

## Consequences

- Outside links to the old address keep working.
- `xunit-shared-context` leaves the bibliography once nothing cites it; MSTest's own documentation takes its place.
- Factory lanes read `Book/AI.md`, so they write MSTest from now on.
