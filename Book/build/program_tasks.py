#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Program tasks (ADR-0006 item 3, ADR-0011): a broken recipe judged the program's
fault becomes a task on the Curl or Surl board, in that board's own format, with the
recipe's recipe.yml and the failing output attached; Factory/Program-Tasks.yml then
points at the task (ADR-0012: committed, unlike verified.yml).

The judgment is a verifier lane's, not this script's: the lane writes it in
Factory/Faults.yml (one entry per recipe key, program surl, curl, both or book, and
its reasoning), following the defaults in Factory/Policy/Defaults.md. This script
only carries it out. Each task is created by the board's own
.claude/skills/task-board/task-board.ps1 `new`, so the ID is the board's next free
one, then its body is filled in.

Used by verify.py --program-tasks <path-to-Curl> <path-to-Surl>, which runs no cases.
"""
import os, re, shutil, subprocess
from pathlib import Path
import yaml

ROOT = Path(__file__).resolve().parents[2]
FAULTS = ROOT / "Factory" / "Faults.yml"
# The pointers to filed tasks: committed, unlike verified.yml, so every checkout knows them.
POINTERS = ROOT / "Factory" / "Program-Tasks.yml"
BOARDS = ("curl", "surl")
NAMES = {"curl": "Curl", "surl": "Surl"}
JUDGMENTS = {"curl": ["curl"], "surl": ["surl"], "both": ["curl", "surl"], "book": []}
POINTERS_HEADER = """# Copyright (c) 2026 Stewart Rogers.
# Program tasks filed for broken recipes (ADR-0011, ADR-0012). Written by build/verify.py:
# --program-tasks adds a pointer as soon as it files the task; a verify run that finds the
# recipe verified again removes it, because the program's release has closed the loop.
# Do not edit by hand.
"""


def load_faults(path=FAULTS):
    """Factory/Faults.yml as {key: {program, reason, ...}}; checked, so a bad entry stops the run."""
    if not path.exists():
        return {}
    faults = yaml.safe_load(path.read_text(encoding="utf-8")) or {}
    if not isinstance(faults, dict):
        raise SystemExit(f"{path}: expected a mapping of recipe key to judgment")
    for key, j in faults.items():
        if not isinstance(j, dict) or j.get("program") not in JUDGMENTS:
            raise SystemExit(f"{path}: {key}: program must be one of {', '.join(JUDGMENTS)}")
        if not str(j.get("reason") or "").strip():
            raise SystemExit(f"{path}: {key}: give the reasoning under reason:")
    return faults


def powershell():
    found = shutil.which("pwsh") or shutil.which("powershell")
    if not found:
        raise SystemExit("--program-tasks needs PowerShell (pwsh) to run the board's task-board.ps1")
    return found


def board_script(repo):
    script = Path(repo) / ".claude" / "skills" / "task-board" / "task-board.ps1"
    if not script.exists() or not (Path(repo) / "Tasks" / "Backlog").is_dir():
        raise SystemExit(f"{repo}: not a task board (no Tasks/Backlog or .claude/skills/task-board/task-board.ps1)")
    return script


def new_task(repo, title, touches):
    """Create a task with the board's own script; returns (id, path relative to the repository)."""
    cmd = [powershell(), "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(board_script(repo)),
           "new", "-Title", title, "-Pipeline", "feature"]
    if touches:
        cmd += ["-Touches", ",".join(touches)]
    # The script finds its board through CLAUDE_PROJECT_DIR when that is set, so set it to
    # the target repository: inherited from a session in Surly it would name Surly.
    env = dict(os.environ, CLAUDE_PROJECT_DIR=str(Path(repo).resolve()))
    r = subprocess.run(cmd, cwd=repo, env=env, capture_output=True, text=True, encoding="utf-8")
    m = re.search(r"^(BL-\d+)\s+(Tasks[\\/]Backlog[\\/]\S+\.md)\s*$", r.stdout, re.M)
    if r.returncode or not m:
        raise SystemExit(f"{repo}: task-board.ps1 new failed ({r.returncode}): {(r.stderr or r.stdout).strip()}")
    return m.group(1), m.group(2).replace("\\", "/")


def fence(text, lang=""):
    """A Markdown code fence longer than any run of backticks in the text."""
    longest = max((len(m) for m in re.findall(r"`+", text)), default=0)
    ticks = "`" * max(3, longest + 1)
    return f"{ticks}{lang}\n{text.rstrip()}\n{ticks}"


def versions_line(record):
    return ", ".join(f"{k} {v}" for k, v in (record.get("versions") or {}).items()) or "unrecorded versions"


def body(key, board, judgment, record, recipe_yml):
    """The Goal, Context, Acceptance criteria and Notes sections, in the board's TASK-TEMPLATE order."""
    other = {"curl": "Surl", "surl": "Curl"}[board]
    failing = [c for c, r in (record.get("cases") or {}).items() if r == "fail"]
    shared = (f"\nThe fault was judged to lie in both programs, so {other}'s board has a task for this recipe too.\n"
              if judgment["program"] == "both" else "")
    return f"""## Goal

The *Surly* cookbook recipe `{key}` passes against {NAMES[board]} again: every case below gives the result its expectation names.

## Context

Filed by the *Surly* book factory (ADR-0006 item 3 in the Surly repository). The book's verify run marked the recipe `broken` on {record.get('date')} on {', '.join(record.get('platforms') or [])}, against {versions_line(record)}, and a verifier lane judged the fault to be {NAMES[board]}'s:

> {str(judgment['reason']).strip()}
{shared}
The recipe is the reproduction: `recipe.yml` in Notes is the whole specification. `fixtures:` are the files to create first, `setup:` and `seed:` run before the cases, `servers:` are started and waited for, and each case's `run:` is a command whose `expect:` is the claim. `{{{{port}}}}` and the other placeholders are free ports and paths chosen at run time.

## Acceptance criteria

- [ ] Each failing case ({', '.join(f'`{c}`' for c in failing) or 'see the failures in Notes'}), run against this repository's build as `recipe.yml` describes, gives the exit code, output and files its `expect:` names
- [ ] A test in this repository covers the behaviour, so it cannot regress unseen

## Notes

The failing output, from `verified.yml`:

{fence(chr(10).join(record.get('failures') or ['(none recorded)']))}

`recipe.yml`:

{fence(recipe_yml, 'yaml')}
"""


def fill(repo, rel, text_sections, line):
    """Put the sections in place of the template's, and append a Log line after the script's."""
    path = Path(repo) / rel
    text = path.read_text(encoding="utf-8")
    newline = "\r\n" if "\r\n" in text else "\n"
    head, sep, log = text.partition("## Log")
    if not sep:
        raise SystemExit(f"{path}: the board's template has no ## Log section")
    head = head[:head.index("## Goal")] if "## Goal" in head else head
    log = log.rstrip() + "\n" + line + "\n"
    out = head + text_sections + "\n" + sep + log
    path.write_text(out.replace("\r\n", "\n").replace("\n", newline), encoding="utf-8", newline="")


def load_pointers(path=POINTERS):
    """{recipe key: [{board, id, file, filed}, ...]} from Factory/Program-Tasks.yml."""
    if not path.exists():
        return {}
    pointers = yaml.safe_load(path.read_text(encoding="utf-8")) or {}
    if not isinstance(pointers, dict):
        raise SystemExit(f"{path}: expected a mapping of recipe key to a list of tasks")
    return pointers


def save_pointers(pointers, path=POINTERS):
    text = yaml.safe_dump(dict(sorted(pointers.items())), sort_keys=False) if pointers else "{}\n"
    path.write_text(POINTERS_HEADER + text, encoding="utf-8")


def drop_closed(verified_keys, path=POINTERS):
    """Remove the pointers of recipes that now pass; returns the lines to print."""
    pointers = load_pointers(path)
    closed = sorted(k for k in pointers if k in set(verified_keys))
    if not closed:
        return []
    lines = []
    for k in closed:
        tasks = ", ".join(f"{p.get('board')} {p.get('id')}" for p in pointers[k])
        lines.append(f"{k}: verified again; closes {tasks}")
    save_pointers({k: v for k, v in pointers.items() if k not in closed}, path)
    return lines


def file_tasks(selected, repos, today, faults=None, pointers_path=POINTERS):
    """For each selected broken recipe with a judgment naming a program and no task yet for
    that program, write the task and record the pointer. Returns the lines to print."""
    faults = load_faults() if faults is None else faults
    filed = load_pointers(pointers_path)
    lines = []
    for recipe, spec in selected:
        key, record = spec["key"], dict(spec["verified"])
        judgment = faults.get(key)
        if record.get("status") != "broken" or not judgment:
            continue
        pointers = list(filed.get(key) or [])
        for board in JUDGMENTS[judgment["program"]]:
            if any(p.get("board") == NAMES[board] for p in pointers):
                lines.append(f"{key}: already on the {NAMES[board]} board as {next(p['id'] for p in pointers if p.get('board') == NAMES[board])}")
                continue
            title = judgment.get(f"title_{board}") or judgment.get("title") or f"Make the Surly recipe {key} pass again"
            touches = judgment.get(f"touches_{board}") or []
            task_id, rel = new_task(repos[board], title, touches)
            recipe_yml = (recipe / "recipe.yml").read_text(encoding="utf-8")
            fill(repos[board], rel, body(key, board, judgment, record, recipe_yml),
                 f"- {today}: Filed by the Surly book factory for the broken recipe `{key}` (verify.py --program-tasks).")
            pointers.append({"board": NAMES[board], "id": task_id, "file": rel, "filed": today})
            # Record each pointer as soon as its task exists, in the committed file, so a failure on the other
            # board never leaves a filed task unrecorded (and filed twice on the next run).
            filed[key] = list(pointers)
            save_pointers(filed, pointers_path)
            lines.append(f"{key}: filed {NAMES[board]} {task_id}  {rel}")
    return lines
