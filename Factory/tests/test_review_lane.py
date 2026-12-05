# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../../Book/LICENSE-CODE.txt.
"""Scratch test of 0007: the separate review lane, with stand-in agents and a copied recipe."""
import shutil, sys, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "Factory"))
import factory as f
from recipes import recipes

tmp = Path(tempfile.mkdtemp(prefix="rl0007-"))
f.TASKS = tmp / "Tasks"
for d in f.FOLDERS:
    (f.TASKS / d).mkdir(parents=True)
KEY = "http-fetch-a-file-with-an-awkward-name"
real = next(r for _, _, r, _ in recipes({KEY}))
copies = tmp / "recipes"
copy = copies / KEY

# The recipe the gates see is a scratch copy under ROOT's name, so the real book never changes.
class FakeRecipe(type(real)):
    pass
def find_recipe(key):
    return copy if key == KEY else None
f.find_recipe = find_recipe
orig_brief = f.review_brief
f.review_brief = lambda recipe: orig_brief(real).replace(real.relative_to(ROOT).as_posix(), "x/" + KEY)
ran = []
def stub(name):
    def gate(ctx):
        ran.append(name); return ""
    gate.__name__ = name
    return gate
f.lint_one, f.build_one, f.verify_recorded = stub("lint"), stub("build"), stub("verify")
G = [f.lint_one, f.verify_recorded, f.build_one, f.review_lane, f.after_review, f.review_accepted]
f.GATES.update({"recipe": G, "revision": G, "review": G})

py = f'"{sys.executable}"'
def reviewer(verdict, mode="write"):
    return f'{py} "{HERE / "fake_reviewer.py"}" "{copies}" "{verdict}" {mode}'
OK, FAIL = f'{py} -c "pass"', f'{py} -c "raise SystemExit(5)"'
results = []
def check(name, cond):
    results.append(bool(cond)); print(("PASS " if cond else "FAIL ") + name)

def run(kind, verdict, mode="write", author=OK):
    shutil.rmtree(copies, ignore_errors=True)
    shutil.copytree(real, copy)
    (copy / "review.md").write_text("Verdict: accept (self-review)\n", encoding="utf-8")
    name = f"0001-{kind}-{mode}.md"
    for d in f.FOLDERS:
        for p in (f.TASKS / d).glob("*.md"):
            p.unlink()
    (f.TASKS / "Backlog" / name).write_text(
        f"# T\nkey: t-{kind}\nkind: {kind}\nrecipe: {KEY}\ndepends: []\nstatus: ready\n## Why\nx\n## Acceptance\n- [ ] x\n"
        f"## Log\n- author secret: AUTHOR-RUN-OUTPUT\n", encoding="utf-8")
    ran.clear()
    cfg = {"agent": author, "reviewer": reviewer(verdict, mode), "hours": 0.05, "gates_timeout_minutes": 2,
           "tries": 2, "lanes": 1}
    f.work(1, cfg)
    where = next(d for d in f.FOLDERS if (f.TASKS / d / name).exists())
    return where, (f.TASKS / where / name).read_text(encoding="utf-8")

where, log = run("recipe", "accept")
check("accept: recipe task done", where == "Done" and "status: done" in log)
check("accept: Log says a separate reviewer run started and ended",
      "a separate reviewer run started" in log and "the reviewer run ended after" in log)
check("accept: lint, verify, build ran before the review", ran == ["lint", "verify", "build"])

where, log = run("recipe", "send back")
check("send back: task back in Backlog", where == "Backlog")
check("send back: the findings are in the Log", "not accept" in log and "reader's words" in log)

where, log = run("review", "send back")
revisions = list((f.TASKS / "Backlog").glob("*-revise-*.md"))
check("review task sent back: the review is done", where == "Done" and "reviewed: send back" in log)
check("review task sent back: a revision task carries the findings",
      len(revisions) == 1 and "recipe: " + KEY in revisions[0].read_text() and "kind: revision" in revisions[0].read_text())

where, log = run("revision", "accept", mode="none")
check("no review.md written: gate fails", where == "Backlog" and "did not write" in log)

where, log = run("revision", "accept with fixes", mode="touch")
check("reviewer fix: lint, verify, build run again", "the reviewer changed recipe.adoc" in log
      and ran == ["lint", "verify", "build", "lint", "verify", "build"] and where == "Done")

where, log = run("review", "accept", author=FAIL)
check("review task: no author run (a failing author command is never run)", where == "Done")

where, log = run("recipe", "accept", author=FAIL)
check("author run fails: no review run", where == "Backlog" and "separate reviewer run" not in log)

brief = f.review_brief(real)
check("review brief carries the rubric, not the task or the author's run",
      "Review rubric" in brief and "AUTHOR-RUN-OUTPUT" not in brief and "TASK FILE" not in brief)

shutil.rmtree(tmp, ignore_errors=True)
print(f"{sum(results)} of {len(results)} passed")
