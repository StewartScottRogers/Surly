# Gates: what a task must pass

A task is not done until every gate for its kind passes. The runner runs them; a lane may run them early as often as it likes.

| Kind | Gates, in order |
|---|---|
| recipe, revision | `python3 Book/build/lint.py` clean (forward references allowed); `python3 Book/build/verify.py <key>` run, with the result recorded whatever it is; `python3 Book/build/build.py` clean; a `review.md` beside the recipe written by a review lane that did not write the recipe, verdict `accept`; the copyright line in every new file; a Log entry naming every default taken |
| review | As for recipe and revision, with no author run: `lint.py` clean; `verify.py <key>` run and recorded; `build.py` clean; a `review.md` written by the runner's review lane in this task, verdict `accept` |
| verify | `verify.py` run against the named binaries on this platform; every `broken` recipe has either a fix task or a program task on the board |
| program-task | The task file exists on the target board in that board's format, with `recipe.yml` and the failing output attached, and `Factory/Program-Tasks.yml` points at it |
| factory | The change is to `Factory/`, `Book/build/`, `Book/templates/` or the decision records only (what `Lanes.md` lets the mechanic change); every existing task still parses; `lint.py`, `verify.py` and `build.py` still run on the existing recipes; a decision record if the schema or a policy changed |
| reflow | For every recipe in `recipes: [...]`: `lint.py <keys>` clean; `verify.py <keys>` with every recipe `verified` (a reflow must not change behaviour, so a broken recipe fails the task); `build.py --only` each key; one fresh reviewer run, which reads the human-readable-csharp skill and the diff, writes `Factory/Reviews/<task key>.md` with verdict accept (ADR-0022) |

For recipe, revision and review tasks the runner starts the review lane itself (a review task has no author run): once the author's run passes lint, verify and build, a fresh reviewer run that is given the recipe and `Book/REVIEW.md`, never the task or the author's output, writes `review.md`. If the reviewer changed anything else in the recipe, lint, verify and build run again. A verdict other than accept sends a recipe or revision task back with the findings in its Log; a review task is then done, and the runner writes a revision task that points at the findings. For these three kinds "`lint.py` clean" is `lint.py <key>` and "`build.py` clean" is `build.py --only <key>`: each reads only the task's own recipe, so a half-written recipe in another lane cannot fail it (on 2026-12-05 the book-wide lint parked 76 tasks that way). The runner lints and builds the whole book once at the end of the shift. The runner checks every gate above except these, which are the review lane's: the copyright line in every new file, the Log entry naming every default taken, and whether a factory change needed a decision record. A task that fails twice is parked (`factory.yml` `tries`).

What no gate can pass for a lane: writing the author's accept in the editorial log, changing `LICENSE*`, `RIGHTS.md` or `book.yml`, or anything irreversible outside this repository.
