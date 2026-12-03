# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../../Book/LICENSE-CODE.txt.
"""Scratch test of 0006: program-task pointers in a committed file, on copies of both boards."""
import shutil, sys, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Book" / "build"))
sys.path.insert(0, str(ROOT / "Factory"))
import program_tasks as pt
from recipes import recipes

tmp = Path(tempfile.mkdtemp(prefix="pt0006-"))
repos = {}
for name in ("Curl", "Surl"):
    src, dst = ROOT.parent / name, tmp / name  # the Curl and Surl repositories beside this one
    shutil.copytree(src / "Tasks", dst / "Tasks")
    shutil.copytree(src / ".claude" / "skills" / "task-board", dst / ".claude" / "skills" / "task-board")
    repos[name.lower()] = str(dst)
pointers = tmp / "Program-Tasks.yml"

results = []
def check(name, cond):
    results.append(bool(cond)); print(("PASS " if cond else "FAIL ") + name)

# A real recipe, read only, with a broken record held in memory: no file in the book changes.
key = "http-fetch-a-file-with-an-awkward-name"
recipe, spec = next((r, s) for _, _, r, s in recipes({key}))
broken = dict(spec, verified={"status": "broken", "date": "2026-12-02", "platforms": ["windows"],
                              "versions": {"surl": "0.1.15"}, "cases": {"solution": "fail"},
                              "failures": ["solution: expected exit 0, got 7"]})
faults = {key: {"program": "both", "reason": "Test only: scratch boards for task 0006."}}

lines = pt.file_tasks([(recipe, broken)], repos, "2026-12-02", faults, pointers)
print("  " + "\n  ".join(lines))
saved = pt.load_pointers(pointers)
check("one task filed on each board", len(lines) == 2 and all("filed" in l for l in lines))
check("both pointers in the committed file", [p["board"] for p in saved.get(key, [])] == ["Curl", "Surl"])
check("task files exist", all((Path(repos[p["board"].lower()]) / p["file"]).exists() for p in saved[key]))

# A clean checkout: verified.yml has no pointer (it never had one in git); the file does.
again = pt.file_tasks([(recipe, broken)], repos, "2026-12-02", faults, pointers)
check("second run on a clean checkout files nothing", all("already on" in l for l in again) and len(again) == 2)

# The runner's gate reads the file.
import factory as f
f.load_pointers = lambda: pt.load_pointers(pointers)
cfg = {"boards": {"Curl": repos["curl"], "Surl": repos["surl"]}}
ctx = {"text": f"key: x\nrecipe: {key}\n", "cfg": cfg}
check("program-task gate passes", f.program_tasks_exist(ctx) == "")
moved = Path(repos["curl"]) / saved[key][0]["file"]
(moved.parent.parent / "Done").mkdir(exist_ok=True)
shutil.move(moved, moved.parent.parent / "Done" / moved.name)
check("gate still passes after the board moves its task", f.program_tasks_exist(ctx) == "")
(moved.parent.parent / "Done" / moved.name).unlink()
check("gate fails when a task is gone", "no such task" in f.program_tasks_exist(ctx))

# Passing again closes the loop.
closed = pt.drop_closed([key, "some-other-recipe"], pointers)
print("  " + "\n  ".join(closed))
check("verified recipe's pointers removed", pt.load_pointers(pointers) == {} and len(closed) == 1)
check("nothing to drop is a no-op", pt.drop_closed([key], pointers) == [])
check("file keeps its header", pointers.read_text(encoding="utf-8").startswith("# Copyright"))
check("no verified.yml written by filing", "program_tasks" not in (recipe / "verified.yml").read_text(encoding="utf-8"))

shutil.rmtree(tmp, ignore_errors=True)
print(f"{sum(results)} of {len(results)} passed")
