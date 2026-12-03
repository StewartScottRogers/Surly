#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../Book/LICENSE-CODE.txt.
"""The runner. Deliberately thin: pick the next ready task, hand it to the
configured agent with the policy as its brief, run the gates, move the task.
It never asks a question (ADR-0006).

A task that fails twice (factory.yml `tries`) is parked with the reason in its
Log, and the lane takes the next ready task. The gates are those of
Policy/Gates.md that a script can check; the rest are the review lane's.

Usage: python3 Factory/factory.py [--hours H] [--lanes N] [--once]
"""
import argparse, datetime, hashlib, re, shutil, subprocess, sys, time
from pathlib import Path
import yaml

ROOT = Path(__file__).resolve().parent.parent
FACTORY = ROOT / "Factory"
TASKS = FACTORY / "Tasks"
FOLDERS = ("Backlog", "Doing", "Done", "Parked")
KINDS = ("recipe", "revision", "verify", "program-task", "factory")
STATUSES = ("ready", "done", "parked")
ROLE = {"recipe": "author", "revision": "author", "verify": "verifier", "program-task": "verifier", "factory": "mechanic"}
# What a factory task may change (Policy/Gates.md, Policy/Lanes.md: the mechanic).
FACTORY_PATHS = ("Factory/", "Book/build/", "Book/templates/", "Documentation/Planning/Decisions/")
FAILED = re.compile(r"^- .* lane-\d+: failed: ", re.M)
sys.path.insert(0, str(ROOT / "Book" / "build"))
# Briefs, output and Policy text are UTF-8 (Defaults.md has arrows); never the console code page.
TEXT = {"capture_output": True, "text": True, "encoding": "utf-8", "errors": "replace"}


def field(text, name):
    m = re.search(rf"^{name}:\s*(.+)$", text, re.M)
    return m.group(1).strip() if m else ""


def depends(text):
    return [d.strip() for d in field(text, "depends").strip("[]").split(",") if d.strip()]


def recipe_key(text):
    """The recipe a recipe, revision or program-task task is about: its `recipe:` line, else its key."""
    return field(text, "recipe") or field(text, "key")


def done_keys():
    return {field(p.read_text(encoding="utf-8"), "key") for p in (TASKS / "Done").glob("*.md")}


def next_ready():
    finished = done_keys()
    for p in sorted((TASKS / "Backlog").glob("*.md")):
        t = p.read_text(encoding="utf-8")
        if field(t, "status") == "ready" and all(d in finished for d in depends(t)):
            return p
    return None


def log(path, lane, message):
    with path.open("a", encoding="utf-8") as f:
        f.write(f"- {datetime.datetime.now():%Y-%m-%d %H:%M} lane-{lane}: {message}\n")


def brief(task_path, role):
    policy = "\n\n".join((FACTORY / "Policy" / n).read_text(encoding="utf-8")
                         for n in ("Defaults.md", "Gates.md", "Lanes.md", "Done.md"))
    return (f"You are a {role} lane of the Surly book factory. Read Book/AI.md, then the policy below, "
            f"then the task. Do the task. Never ask a question: take the written default, record it in the "
            f"task's Log, and if it is a question for the author append it to Factory/Decisions-Inbox.md. "
            f"Give a long command (a whole-book verify takes about an hour) a time limit that fits it. "
            f"When done, tick each Acceptance box you met, append your Log entry to the task file and exit 0.\n\n"
            f"TASK FILE: {task_path.relative_to(ROOT) if task_path.is_relative_to(ROOT) else task_path}\n\n{task_path.read_text(encoding='utf-8')}\n\n"
            f"POLICY:\n\n{policy}\n")


# ---- gates: each takes the run's context and returns "" or why it failed ----

def command(cmd):
    def gate(ctx):
        r = subprocess.run(cmd, shell=True, cwd=ROOT, **TEXT,
                           timeout=ctx["cfg"]["gates_timeout_minutes"] * 60)
        return f"{cmd}\n{(r.stdout + r.stderr)[-2000:]}" if r.returncode else ""
    gate.__name__ = cmd
    return gate


def find_recipe(key):
    """The recipe's folder, or None. A recipe.yml that does not load is a failure, not a crash."""
    from recipes import recipes
    try:
        return next((recipe for _, _, recipe, _ in recipes({key})), None)
    except SystemExit as e:
        raise GateFailure(f"recipe {key} does not load: {e}")


class GateFailure(Exception):
    pass


def verify_recorded(ctx):
    """verify.py <key> is run and its result recorded, whatever it is (binaries may be absent)."""
    key = recipe_key(ctx["text"])
    r = subprocess.run([sys.executable, "Book/build/verify.py", key], cwd=ROOT, **TEXT,
                       timeout=ctx["cfg"]["gates_timeout_minutes"] * 60)
    last = ((r.stdout + r.stderr).strip().splitlines() or ["(no output)"])[-1][:300]
    log(ctx["task"], ctx["lane"], f"verify {key}: exit {r.returncode}: {last}")
    return ""


def review_accepted(ctx):
    """A review.md beside the recipe, by a lane that did not write it, with verdict accept."""
    key = recipe_key(ctx["text"])
    recipe = find_recipe(key)
    if not recipe:
        return f"no recipe folder named {key}"
    review = recipe / "review.md"
    if not review.exists():
        return f"{review.relative_to(ROOT)} is missing: a review lane must write it"
    verdict = field(review.read_text(encoding="utf-8"), "Verdict")
    if not re.match(r"accept\b", verdict, re.I):
        return f"{review.relative_to(ROOT)}: verdict is '{verdict or 'missing'}', not accept"
    if re.search(r"self-review|self-checked", verdict, re.I):
        return f"{review.relative_to(ROOT)}: verdict '{verdict}' is a self-review; a separate review lane must write it"
    return ""


def verified(recipe):
    path = recipe / "verified.yml"
    return (yaml.safe_load(path.read_text(encoding="utf-8")) or {}) if path.exists() else {}


def load_pointers():
    from program_tasks import load_pointers
    return load_pointers()


def board_file(board, rel, boards):
    """A board moves its tasks between folders, so a pointer's file is found by name in any of them."""
    repo = boards.get(board)
    if not repo:
        return None
    repo = (ROOT / repo).resolve()
    if (repo / rel).exists():
        return repo / rel
    return next((p for p in (repo / "Tasks").glob(f"*/{Path(rel).name}")), None)


def program_tasks_exist(ctx):
    """Factory/Program-Tasks.yml points at a task for the recipe, and each task file exists on its board
    (ADR-0011, ADR-0012)."""
    key = recipe_key(ctx["text"])
    recipe = find_recipe(key)
    if not recipe:
        return f"no recipe folder named {key}"
    pointers = load_pointers().get(key) or []
    if not pointers:
        return f"{key}: Factory/Program-Tasks.yml has no task for it"
    missing = [f"{p.get('board')} {p.get('id')} ({p.get('file')})" for p in pointers
               if not board_file(p.get("board"), p.get("file") or "", ctx["cfg"].get("boards") or {})]
    return f"{key}: no such task on the board: {', '.join(missing)}" if missing else ""


def open_task_recipes():
    """Recipe keys named by a task on this board that is not done."""
    return {recipe_key(p.read_text(encoding="utf-8")) for folder in ("Backlog", "Doing", "Parked")
            for p in (TASKS / folder).glob("*.md")}


def every_recipe_verified(ctx):
    """Every recipe has a verified.yml from this run on this platform; every broken one has a task."""
    from recipes import recipes
    from verify import PLATFORM
    since = ctx["started"].date().isoformat()
    stale, untasked, open_, filed = [], [], open_task_recipes(), load_pointers()
    try:
        for _, _, recipe, spec in recipes():
            record = verified(recipe)
            if str(record.get("date", "")) < since or PLATFORM not in (record.get("platforms") or []):
                stale.append(spec["key"])
            elif record.get("status") == "broken" and spec["key"] not in filed and spec["key"] not in open_:
                untasked.append(spec["key"])
    except SystemExit as e:
        return f"a recipe does not load: {e}"
    problems = []
    if stale:
        problems.append(f"{len(stale)} recipes not verified on {PLATFORM} since {since}: {', '.join(stale[:10])}")
    if untasked:
        problems.append(f"{len(untasked)} broken recipes with no fix task or program task: {', '.join(untasked[:10])}")
    return "; ".join(problems)


def changed_files():
    """{path: content hash} of every file git reports as changed or untracked."""
    r = subprocess.run(["git", "status", "--porcelain", "-uall", "-z"], cwd=ROOT, **TEXT)
    paths, entries = {}, r.stdout.split("\0")
    i = 0
    while i < len(entries):
        entry = entries[i]
        i += 1
        if len(entry) < 4:
            continue
        if entry[0] in "RC":  # a rename's source follows it
            i += 1
        path = entry[3:]
        file = ROOT / path
        paths[path] = hashlib.sha1(file.read_bytes()).hexdigest() if file.is_file() else "deleted"
    return paths


def factory_scope(ctx):
    """A factory task changes only Factory/, Book/build/, the templates and the decision records."""
    after = changed_files()
    outside = sorted(p for p, h in after.items() if ctx["before"].get(p) != h and not p.startswith(FACTORY_PATHS))
    return f"changed outside {', '.join(FACTORY_PATHS)}: {', '.join(outside[:10])}" if outside else ""


def task_problems(path):
    text = path.read_text(encoding="utf-8")
    problems = []
    if not text.startswith("# "):
        problems.append("no '# title' first line")
    if not re.fullmatch(r"[a-z0-9]+(-[a-z0-9]+)*", field(text, "key")):
        problems.append("key is not kebab-case")
    if field(text, "kind") not in KINDS:
        problems.append(f"kind is not one of {', '.join(KINDS)}")
    if field(text, "status") not in STATUSES:
        problems.append(f"status is not one of {', '.join(STATUSES)}")
    if not re.fullmatch(r"\[[^\]]*\]", field(text, "depends")):
        problems.append("depends is not a [list]")
    for section in ("## Why", "## Acceptance", "## Log"):
        if not re.search(rf"^{section}\s*$", text, re.M):
            problems.append(f"no {section}")
    return problems


def tasks_parse(ctx):
    """Every task file on the board still parses."""
    bad = [f"{p.relative_to(TASKS)}: {'; '.join(pr)}" for folder in FOLDERS
           for p in sorted((TASKS / folder).glob("*.md")) if (pr := task_problems(p))]
    return "; ".join(bad)


LINT, BUILD = command("python3 Book/build/lint.py"), command("python3 Book/build/build.py")
GATES = {
    "recipe": [LINT, verify_recorded, BUILD, review_accepted],
    "revision": [LINT, verify_recorded, BUILD, review_accepted],
    "verify": [every_recipe_verified, BUILD],
    "program-task": [program_tasks_exist],
    "factory": [factory_scope, tasks_parse, LINT, BUILD],
}


def run_gates(ctx):
    for gate in GATES.get(ctx["kind"], []):
        try:
            why = gate(ctx)
        except GateFailure as e:
            why = str(e)
        except subprocess.TimeoutExpired:
            why = f"timed out after {ctx['cfg']['gates_timeout_minutes']} minutes"
        if why:
            return f"gate {gate.__name__}: {why}"
    return ""


def set_status(path, status):
    text = path.read_text(encoding="utf-8")
    path.write_text(re.sub(r"^status:\s*\S+", f"status: {status}", text, count=1, flags=re.M), encoding="utf-8")


def work(lane, cfg):
    task = next_ready()
    if not task:
        return False
    doing = TASKS / "Doing" / task.name
    shutil.move(task, doing)
    text = doing.read_text(encoding="utf-8")
    kind = field(text, "kind") or "recipe"
    role = ROLE.get(kind, "author")
    ctx = {"cfg": cfg, "lane": lane, "task": doing, "kind": kind, "text": text,
           "started": datetime.datetime.now(), "before": changed_files() if kind == "factory" else {}}
    log(doing, lane, f"started as {role}")
    try:
        r = subprocess.run(cfg["agent"], shell=True, cwd=ROOT, input=brief(doing, role), **TEXT,
                           timeout=cfg["hours"] * 3600)
        failure = "" if r.returncode == 0 else f"agent exited {r.returncode}: {(r.stdout + r.stderr)[-2000:]}"
    except subprocess.TimeoutExpired:
        failure = f"agent ran past {cfg['hours']} hours"
    ctx["text"] = doing.read_text(encoding="utf-8")
    failure = failure or run_gates(ctx)
    if failure:
        log(doing, lane, "failed: " + failure.replace("\n", " ")[:1500])
        tries = len(FAILED.findall(doing.read_text(encoding="utf-8")))
        if tries >= cfg.get("tries", 2):
            log(doing, lane, f"parked after {tries} failed tries; the next lane takes the next ready task")
            set_status(doing, "parked")
            shutil.move(doing, TASKS / "Parked" / task.name)
        else:
            shutil.move(doing, TASKS / "Backlog" / task.name)
    else:
        log(doing, lane, "gates passed; done")
        set_status(doing, "done")
        shutil.move(doing, TASKS / "Done" / task.name)
    return True


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--hours", type=float)
    ap.add_argument("--lanes", type=int)
    ap.add_argument("--once", action="store_true")
    a = ap.parse_args()
    cfg = yaml.safe_load((FACTORY / "factory.yml").read_text(encoding="utf-8"))
    if a.hours: cfg["hours"] = a.hours
    if a.lanes: cfg["lanes"] = a.lanes
    for folder in FOLDERS:
        (TASKS / folder).mkdir(parents=True, exist_ok=True)
    end = time.time() + cfg["hours"] * 3600
    lane = 1
    while time.time() < end:
        if not work(lane, cfg):
            print("nothing ready")
            break
        if a.once:
            break
        lane = lane % cfg["lanes"] + 1
    print("shift over")


if __name__ == "__main__":
    main()
