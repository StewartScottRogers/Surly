#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../Book/LICENSE-CODE.txt.
"""The runner. Deliberately thin: pick the next ready task, hand it to the
configured agent with the policy as its brief, run the gates, move the task.
It never asks a question (ADR-0006).

A task that fails twice (factory.yml `tries`) is parked with the reason in its
Log, and the lane takes the next ready task. The gates are those of
Policy/Gates.md that a script can check; the rest are the review lane's.

Usage: python3 Factory/factory.py [--hours H] [--lanes N] [--once] [--kind KIND ...]
"""
import argparse, datetime, hashlib, re, shutil, subprocess, sys, time
from pathlib import Path
import yaml

ROOT = Path(__file__).resolve().parent.parent
FACTORY = ROOT / "Factory"
TASKS = FACTORY / "Tasks"
FOLDERS = ("Backlog", "Doing", "Done", "Parked")
KINDS = ("recipe", "revision", "review", "verify", "program-task", "factory", "reflow")
STATUSES = ("ready", "done", "parked")
ROLE = {"recipe": "author", "revision": "author", "reflow": "author", "review": "reviewer", "verify": "verifier", "program-task": "verifier", "factory": "mechanic"}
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


def next_ready(kinds=None):
    """The first ready task in Backlog whose dependencies are done; only of these kinds, if given."""
    finished = done_keys()
    for p in sorted((TASKS / "Backlog").glob("*.md")):
        t = p.read_text(encoding="utf-8")
        if kinds and field(t, "kind") not in kinds:
            continue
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
        return f"{cmd} exited {r.returncode}\n{(r.stdout + r.stderr)[-2000:]}" if r.returncode else ""
    gate.__name__ = cmd
    return gate


def shown(path):
    """A path as the Log shows it: relative to the repository when it is inside it."""
    return path.relative_to(ROOT).as_posix() if path.is_relative_to(ROOT) else str(path)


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
        return f"{shown(review)} is missing: a review lane must write it"
    text = review.read_text(encoding="utf-8")
    verdict = field(text, "Verdict")
    if not re.match(r"accept\b", verdict, re.I):
        # The findings go in the task's Log, so the next author run sees what would satisfy them.
        findings = text.split(verdict, 1)[-1].strip() if verdict else text.strip()
        if verdict:
            ctx["sent_back"] = {"key": key, "verdict": verdict, "review": shown(review)}
        return (f"{shown(review)}: verdict is '{verdict or 'missing'}', not accept. "
                f"Findings: {findings[:1200]}")
    if re.search(r"self-review|self-checked", verdict, re.I):
        return f"{shown(review)}: verdict '{verdict}' is a self-review; a separate review lane must write it"
    return ""


def folder_hashes(folder):
    return {p.relative_to(folder).as_posix(): hashlib.sha1(p.read_bytes()).hexdigest()
            for p in folder.rglob("*") if p.is_file() and p.name != "verified.yml"}


def review_brief(recipe):
    """The reviewer's brief: the recipe, the rubric and its limits; never the task or the author's run."""
    rubric = (ROOT / "Book" / "REVIEW.md").read_text(encoding="utf-8")
    lanes = (FACTORY / "Policy" / "Lanes.md").read_text(encoding="utf-8")
    rel = recipe.relative_to(ROOT).as_posix()
    return (f"You are a reviewer lane of the Surly book factory, a fresh run that has not seen the author's. "
            f"Read Book/AI.md, then review the recipe in {rel} against the rubric below: read recipe.yml, "
            f"recipe.adoc and verified.yml, and run `python3 Book/build/verify.py {recipe.name}` if you need to "
            f"(in Bash, after `source` of the newest `.rel/p*/env.sh`, which puts the pinned programs on the path). "
            f"Write {rel}/review.md, replacing any earlier one: the line "
            f"`<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->`, `# Review: {recipe.name}`, "
            f"a line `Verdict: accept`, `Verdict: accept with fixes` or `Verdict: send back`, a line saying what "
            f"you checked it against, then numbered findings. You may make minor fixes and must list each; you may "
            f"add a missing case and must say so; you must not change the cases that are there. Never ask a "
            f"question. Exit 0 when review.md is written.\n\nRUBRIC (Book/REVIEW.md):\n\n{rubric}\n\n"
            f"LANES (Factory/Policy/Lanes.md; you are the reviewer):\n\n{lanes}\n")


def review_lane(ctx):
    """A fresh reviewer run, which has not seen the author's run, writes review.md (Lanes.md)."""
    key = recipe_key(ctx["text"])
    recipe = find_recipe(key)
    if not recipe:
        return f"no recipe folder named {key}"
    before, start = folder_hashes(recipe), datetime.datetime.now()
    log(ctx["task"], ctx["lane"], f"review of {key}: a separate reviewer run started")
    try:
        r = subprocess.run(ctx["cfg"].get("reviewer") or ctx["cfg"]["agent"], shell=True, cwd=ROOT,
                           input=review_brief(recipe), **TEXT, timeout=ctx["cfg"]["hours"] * 3600)
    except subprocess.TimeoutExpired:
        return f"the reviewer ran past {ctx['cfg']['hours']} hours"
    minutes = (datetime.datetime.now() - start).total_seconds() / 60
    log(ctx["task"], ctx["lane"], f"review of {key}: the reviewer run ended after {minutes:.0f} min, exit {r.returncode}")
    if r.returncode:
        return f"the reviewer exited {r.returncode}: {(r.stdout + r.stderr)[-1500:]}"
    after = folder_hashes(recipe)
    if "review.md" not in after or before.get("review.md") == after["review.md"]:
        return f"the reviewer did not write {shown(recipe / 'review.md')}"
    ctx["reviewer_changed"] = sorted(p for p in set(before) | set(after)
                                     if p != "review.md" and before.get(p) != after.get(p))
    return ""


def after_review(ctx):
    """If the reviewer changed the recipe, it passes lint, verify and build again."""
    changed = ctx.get("reviewer_changed")
    if not changed:
        return ""
    log(ctx["task"], ctx["lane"], f"the reviewer changed {', '.join(changed)}; lint, verify and build again")
    for gate in (lint_one, verify_recorded, build_one):
        why = gate(ctx)
        if why:
            return f"after the review, {gate.__name__}: {why}"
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


def lint_one(ctx):
    """The recipe's own lint (lint.py <key>): a half-written recipe in another lane cannot fail this task."""
    return command(f"python3 Book/build/lint.py {recipe_key(ctx['text'])}")(ctx)


def build_one(ctx):
    """The recipe's own page builds (build.py --only); the whole book builds once, at the end of the shift."""
    return command(f"python3 Book/build/build.py --only {recipe_key(ctx['text'])}")(ctx)


# ---- reflow: rewrite several recipes' C# programs for readability, behaviour unchanged (ADR-0022) ----

SKILL = Path.home() / ".claude" / "skills" / "human-readable-csharp" / "SKILL.md"
REVIEWS = FACTORY / "Reviews"


def recipe_keys(text):
    """A reflow task's recipes: its `recipes: [a, b, ...]` line, else the one recipe_key."""
    listed = [k.strip() for k in field(text, "recipes").strip("[]").split(",") if k.strip()]
    return listed or [recipe_key(text)]


def lint_all(ctx):
    return command("python3 Book/build/lint.py " + " ".join(recipe_keys(ctx["text"])))(ctx)


def build_all(ctx):
    return command("python3 Book/build/build.py " + " ".join(f"--only {k}" for k in recipe_keys(ctx["text"])))(ctx)


def verify_passes_all(ctx):
    """Every listed recipe verifies: a reflow must not change what any program does or prints."""
    keys = recipe_keys(ctx["text"])
    r = subprocess.run([sys.executable, "Book/build/verify.py", "-j", "2", *keys], cwd=ROOT, **TEXT,
                       timeout=ctx["cfg"]["gates_timeout_minutes"] * 60)
    out = r.stdout + r.stderr
    passed = [k for k in keys if re.search(rf"^{re.escape(k)}: verified$", out, re.M)]
    log(ctx["task"], ctx["lane"], f"verify {len(keys)} recipes: {len(passed)} verified")
    failed = [k for k in keys if k not in passed]
    if not failed:
        return ""
    detail = [line for line in out.splitlines() if any(line.startswith(k) or line.startswith("  case") for k in failed)]
    return f"not verified: {', '.join(failed)}. " + " | ".join(detail)[:1500]


def reflow_review_file(ctx):
    return REVIEWS / f"{field(ctx['text'], 'key')}.md"


def reflow_brief(ctx):
    keys = recipe_keys(ctx["text"])
    folders = [find_recipe(k) for k in keys]
    listing = "\n".join(f"- {f.relative_to(ROOT).as_posix()}" for f in folders if f)
    review = reflow_review_file(ctx).relative_to(ROOT).as_posix()
    skill = SKILL.read_text(encoding="utf-8") if SKILL.exists() else "(the skill file is missing)"
    return (f"You are a reviewer lane of the Surly book factory, a fresh run that has not seen the author's. "
            f"An author has rewritten the C# programs (*.cs) of these recipes for readability, under the "
            f"human-readable-csharp skill below, and the rule that behaviour and output must not change:\n\n{listing}\n\n"
            f"See the changes with `git diff -- <folder>`. Check every changed program against the skill, check that "
            f"nothing a program does or prints changed (the recipes already verify; read recipe.yml's expectations), "
            f"that recipe.adoc still names what the program now calls things, and that Surl and Curl API names, "
            f"#:package lines and MSTest are untouched. You may make small fixes and must list each. Never ask a "
            f"question. Write {review}: the line `<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->`, "
            f"`# Reflow review: {field(ctx['text'], 'key')}`, a line `Verdict: accept`, `Verdict: accept with fixes` "
            f"or `Verdict: send back`, then numbered findings naming the recipe and file. Exit 0 when it is written."
            f"\n\nTHE SKILL ({SKILL}):\n\n{skill}\n")


def reflow_review_lane(ctx):
    """A fresh reviewer run reviews every listed recipe's programs and writes one review file."""
    REVIEWS.mkdir(exist_ok=True)
    path = reflow_review_file(ctx)
    keys = recipe_keys(ctx["text"])
    before = {k: folder_hashes(find_recipe(k)) for k in keys}
    old = path.read_bytes() if path.exists() else None
    log(ctx["task"], ctx["lane"], f"reflow review of {len(keys)} recipes: a separate reviewer run started")
    try:
        r = subprocess.run(ctx["cfg"].get("reviewer") or ctx["cfg"]["agent"], shell=True, cwd=ROOT,
                           input=reflow_brief(ctx), **TEXT, timeout=ctx["cfg"]["hours"] * 3600)
    except subprocess.TimeoutExpired:
        return f"the reviewer ran past {ctx['cfg']['hours']} hours"
    if r.returncode:
        return f"the reviewer exited {r.returncode}: {(r.stdout + r.stderr)[-1500:]}"
    if not path.exists() or path.read_bytes() == old:
        return f"the reviewer did not write {shown(path)}"
    ctx["reviewer_changed"] = [k for k in keys if folder_hashes(find_recipe(k)) != before[k]]
    log(ctx["task"], ctx["lane"], f"reflow review written; the reviewer changed {len(ctx['reviewer_changed'])} recipe(s)")
    return ""


def after_reflow_review(ctx):
    if not ctx.get("reviewer_changed"):
        return ""
    for gate in (lint_all, verify_passes_all, build_all):
        why = gate(ctx)
        if why:
            return f"after the review, {gate.__name__}: {why}"
    return ""


def reflow_accepted(ctx):
    path = reflow_review_file(ctx)
    if not path.exists():
        return f"{shown(path)} is missing"
    text = path.read_text(encoding="utf-8")
    verdict = field(text, "Verdict")
    if re.match(r"accept\b", verdict, re.I):
        return ""
    return f"{shown(path)}: verdict is '{verdict or 'missing'}', not accept. Findings: {text.split(verdict, 1)[-1].strip()[:1200]}"


REFLOW_GATES = [lint_all, verify_passes_all, build_all, reflow_review_lane, after_reflow_review, reflow_accepted]


# The review lane is a gate: a fresh run after the author's passes lint, verify and build. A
# reviewer's fixes are checked (after_review) before its verdict is read.
RECIPE_GATES = [lint_one, verify_recorded, build_one, review_lane, after_review, review_accepted]
GATES = {
    "recipe": RECIPE_GATES,
    "revision": RECIPE_GATES,
    "review": RECIPE_GATES,
    "verify": [every_recipe_verified, BUILD],
    "program-task": [program_tasks_exist],
    "factory": [factory_scope, tasks_parse, LINT, BUILD],
    "reflow": REFLOW_GATES,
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


def next_number():
    numbers = [int(m.group(1)) for folder in FOLDERS for p in (TASKS / folder).glob("*.md")
               if (m := re.match(r"(\d+)-", p.name))]
    return max(numbers, default=0) + 1


def send_back(sent, review_task):
    """A revision task for a recipe a review task sent back; returns its path."""
    key, today = sent["key"], datetime.date.today().isoformat()
    path = TASKS / "Backlog" / f"{next_number():04d}-revise-{key}.md"
    path.write_text(
        f"# Revise {key} as its review asks\nkey: revise-{key}-{today}\nkind: revision\nrecipe: {key}\n"
        f"depends: []\nstatus: ready\n## Why\nThe review in {review_task.name} gave `Verdict: {sent['verdict']}`. "
        f"Its numbered findings, and what would satisfy each, are in `{sent['review']}`.\n"
        f"## Acceptance\n- [ ] Every finding in review.md marked for the author is satisfied, or the Log says why not\n"
        f"- [ ] A fresh review (the runner's review lane) gives accept\n"
        f"## Log\n- {today} runner: written from {review_task.name}'s send-back.\n", encoding="utf-8")
    return path


def author_run(task, role, cfg):
    """The lane's agent run on the task; returns "" or why it failed."""
    try:
        r = subprocess.run(cfg["agent"], shell=True, cwd=ROOT, input=brief(task, role), **TEXT,
                           timeout=cfg["hours"] * 3600)
    except subprocess.TimeoutExpired:
        return f"agent ran past {cfg['hours']} hours"
    return "" if r.returncode == 0 else f"agent exited {r.returncode}: {(r.stdout + r.stderr)[-2000:]}"


def set_status(path, status):
    text = path.read_text(encoding="utf-8")
    path.write_text(re.sub(r"^status:\s*\S+", f"status: {status}", text, count=1, flags=re.M), encoding="utf-8")


def work(lane, cfg):
    # Several runners may share one board: if another runner moved the task to Doing first,
    # take the next ready one instead.
    while True:
        task = next_ready(cfg.get("kinds"))
        if not task:
            return False
        doing = TASKS / "Doing" / task.name
        try:
            shutil.move(task, doing)
            break
        except FileNotFoundError:
            continue
    text = doing.read_text(encoding="utf-8")
    kind = field(text, "kind") or "recipe"
    role = ROLE.get(kind, "author")
    ctx = {"cfg": cfg, "lane": lane, "task": doing, "kind": kind, "text": text,
           "started": datetime.datetime.now(), "before": changed_files() if kind == "factory" else {}}
    log(doing, lane, f"started as {role}")
    # A review task has no author run: the review lane in its gates is the work.
    failure = "" if kind == "review" else author_run(doing, role, cfg)
    ctx["text"] = doing.read_text(encoding="utf-8")
    failure = failure or run_gates(ctx)
    if failure and kind == "review" and failure.startswith("gate review_accepted") and ctx.get("sent_back"):
        # The review is done; what it asks for is an author's work, so it becomes a revision task.
        revision = send_back(ctx["sent_back"], doing)
        log(doing, lane, f"reviewed: {ctx['sent_back']['verdict']}; the findings are revision task {revision.name}")
        set_status(doing, "done")
        shutil.move(doing, TASKS / "Done" / task.name)
    elif failure:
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
    return kind


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--hours", type=float)
    ap.add_argument("--lanes", type=int)
    ap.add_argument("--once", action="store_true")
    ap.add_argument("--kind", action="append", choices=KINDS,
                    help="take only tasks of this kind (repeat for several); default every kind")
    a = ap.parse_args()
    cfg = yaml.safe_load((FACTORY / "factory.yml").read_text(encoding="utf-8"))
    if a.hours: cfg["hours"] = a.hours
    if a.lanes: cfg["lanes"] = a.lanes
    if a.kind: cfg["kinds"] = a.kind
    for folder in FOLDERS:
        (TASKS / folder).mkdir(parents=True, exist_ok=True)
    end = time.time() + cfg["hours"] * 3600
    lane = 1
    worked = []
    while time.time() < end:
        kind = work(lane, cfg)
        if not kind:
            print("nothing ready")
            break
        worked.append(kind)
        if a.once:
            break
        lane = lane % cfg["lanes"] + 1
    if set(worked) & {"recipe", "revision", "review"}:
        # Each task linted and built only its own recipe; the whole book is linted and built once, here.
        for name, gate in (("linted", LINT), ("built", BUILD)):
            why = gate({"cfg": cfg})
            print("whole book: " + (name if not why else "FAILED: " + why), flush=True)
    print("shift over")


if __name__ == "__main__":
    main()
