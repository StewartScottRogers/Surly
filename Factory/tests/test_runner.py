# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../../Book/LICENSE-CODE.txt.
"""Scratch test of Factory/factory.py on a copy of the board (task 0003)."""
import shutil, sys, tempfile, datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Factory"))
import factory as f

tmp = Path(tempfile.mkdtemp())
f.TASKS = tmp / "Tasks"
for d in f.FOLDERS:
    (f.TASKS / d).mkdir(parents=True)
OK = f.command(f'"{sys.executable}" -c "pass"')
f.GATES = {**f.GATES, "factory": [f.factory_scope, f.tasks_parse, OK]}

def task(name, key, kind="factory", status="ready", deps="[]", extra=""):
    (f.TASKS / "Backlog" / name).write_text(
        f"# T {key}\nkey: {key}\nkind: {kind}\ndepends: {deps}\nstatus: {status}\n{extra}"
        f"## Why\nx\n## Acceptance\n- [ ] x\n## Log\n", encoding="utf-8")

cfg = {"agent": f'"{sys.executable}" -c "pass"', "hours": 0.05, "gates_timeout_minutes": 2, "tries": 2, "lanes": 1,
       "boards": {"Curl": str(tmp / "Curl")}}
results = []
def check(name, cond):
    results.append((name, bool(cond)))
    print(("PASS " if cond else "FAIL ") + name)

# 1. passing task goes to Done with status done
task("0001-pass.md", "a-pass")
f.work(1, cfg)
p = f.TASKS / "Done" / "0001-pass.md"
check("passing task in Done", p.exists() and "status: done" in p.read_text())

# 2. failing agent: back to Backlog once, then Parked
task("0002-fail.md", "a-fail")
bad = {**cfg, "agent": f'"{sys.executable}" -c "raise SystemExit(3)"'}
f.work(1, bad)
check("first failure back in Backlog, still ready", "status: ready" in (f.TASKS / "Backlog" / "0002-fail.md").read_text())
f.work(1, bad)
p = f.TASKS / "Parked" / "0002-fail.md"
check("second failure parked", p.exists() and "status: parked" in p.read_text() and "parked after 2" in p.read_text())
check("nothing ready after parking", f.next_ready() is None)

# 3. dependency on a parked task stays waiting
task("0003-dep.md", "a-dep", deps="[a-fail]")
check("task depending on a parked one is not ready", f.next_ready() is None)
(f.TASKS / "Backlog" / "0003-dep.md").unlink()

# 4. factory scope: a change outside the allowed folders fails
stray = ROOT / "Book" / "zz-runner-test.txt"
task("0004-scope.md", "a-scope")
f.work(1, {**cfg, "agent": f'"{sys.executable}" -c "open(r\'{stray}\',\'w\').write(\'x\')"'})
stray.unlink()
check("change outside Factory/ fails the scope gate",
      "factory_scope" in (f.TASKS / "Backlog" / "0004-scope.md").read_text())
(f.TASKS / "Backlog" / "0004-scope.md").unlink()

# 5. a task that does not parse fails tasks_parse
(f.TASKS / "Done" / "0099-bad.md").write_text("no title\nkey: Bad Key\n", encoding="utf-8")
check("unparseable task reported", "0099-bad.md" in f.tasks_parse({}))
(f.TASKS / "Done" / "0099-bad.md").unlink()

# 6. review gate
ctx = lambda key: {"text": f"key: x\nrecipe: {key}\n", "cfg": cfg}
check("accepted review passes", f.review_accepted(ctx("http-fetch-a-file-with-an-awkward-name")) == "")
# A recipe awaiting its review, in a folder of its own: the real book may have none left.
drafted_folder = tmp / "drafted-recipe"
drafted_folder.mkdir()
(drafted_folder / "review.md").write_text("# Review\nVerdict: drafted\n", encoding="utf-8")
real_find_recipe = f.find_recipe
f.find_recipe = lambda key: drafted_folder if key == "drafted-recipe" else real_find_recipe(key)
check("drafted review fails", "not accept" in f.review_accepted(ctx("drafted-recipe")))
f.find_recipe = real_find_recipe
check("lint gate passes a clean recipe", f.lint_one(ctx("http-fetch-a-file-with-an-awkward-name")) == "")
check("missing recipe fails", "no recipe folder" in f.review_accepted(ctx("no-such-recipe")))

# 7. program-task gate and board lookup (the board moves tasks between folders)
check("recipe with no pointer fails", "has no task for it" in f.program_tasks_exist(ctx("http-fetch-a-file-with-an-awkward-name")))
(tmp / "Curl" / "Tasks" / "Done").mkdir(parents=True)
(tmp / "Curl" / "Tasks" / "Done" / "BL-1-x.md").write_text("x")
check("pointer found after the board moved the task", f.board_file("Curl", "Tasks/Backlog/BL-1-x.md", cfg["boards"]))
check("pointer to a missing task not found", not f.board_file("Curl", "Tasks/Backlog/BL-2-y.md", cfg["boards"]))
check("unknown board not found", not f.board_file("Surl", "Tasks/Backlog/BL-1-x.md", cfg["boards"]))

# 8. verify gate on the real book (read only)
why = f.every_recipe_verified({"started": datetime.datetime.now() + datetime.timedelta(days=1)})
check("verify gate reports recipes not verified since the task started", "not verified" in why)
print("  ", why[:300])

# 8b. reflow tasks: several recipes, one review file (ADR-0022)
reflow_text = "key: reflow-test\nkind: reflow\nrecipes: [http-fetch-a-file-with-an-awkward-name, http-serve-a-directory]\n"
check("reflow lists its recipes", f.recipe_keys(reflow_text) == ["http-fetch-a-file-with-an-awkward-name", "http-serve-a-directory"])
check("a revision task is its one recipe", f.recipe_keys("key: x\nrecipe: http-serve-a-directory\n") == ["http-serve-a-directory"])
check("reflow lint passes clean recipes", f.lint_all({"text": reflow_text, "cfg": cfg}) == "")
check("reflow brief carries the skill", "human-readable-csharp" in f.reflow_brief({"text": reflow_text, "cfg": cfg}))
real_reviews = f.REVIEWS
f.REVIEWS = tmp / "Reviews"
f.REVIEWS.mkdir()
reflow_ctx = {"text": reflow_text, "cfg": cfg}
check("reflow with no review fails", "is missing" in f.reflow_accepted(reflow_ctx))
(f.REVIEWS / "reflow-test.md").write_text("# Reflow review\nVerdict: send back\n1. names\n", encoding="utf-8")
check("reflow sent back fails", "not accept" in f.reflow_accepted(reflow_ctx))
(f.REVIEWS / "reflow-test.md").write_text("# Reflow review\nVerdict: accept\n", encoding="utf-8")
check("reflow accepted passes", f.reflow_accepted(reflow_ctx) == "")
f.REVIEWS = real_reviews
check("reflow kind has its gates", f.GATES["reflow"] == f.REFLOW_GATES)

# 9. the real board still parses
f.TASKS = ROOT / "Factory" / "Tasks"
check("real board parses", f.tasks_parse({}) == "")

shutil.rmtree(tmp)
print(f"{sum(ok for _, ok in results)} of {len(results)} passed")
