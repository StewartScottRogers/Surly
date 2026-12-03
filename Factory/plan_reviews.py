#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../Book/LICENSE-CODE.txt.
"""The planner's review queue: one `review` task in Factory/Tasks/Backlog for each recipe
whose review.md has not had an independent review (verdict draft, drafted or a
self-review), in book order. Run it again at any time: a recipe that already has a
review task in any folder of the board gets no second one.

Usage: python3 Factory/plan_reviews.py [--dry-run] [--limit N]
"""
import argparse, datetime, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TASKS = ROOT / "Factory" / "Tasks"
sys.path.insert(0, str(ROOT / "Book" / "build"))
sys.path.insert(0, str(ROOT / "Factory"))
from recipes import recipes
from factory import FOLDERS, field, recipe_key

UNREVIEWED = re.compile(r"^(draft|drafted)\b|self-review|self-checked", re.I)


def verdict(recipe):
    review = recipe / "review.md"
    return field(review.read_text(encoding="utf-8"), "Verdict") if review.exists() else ""


def needs_review(v):
    """No review.md, or a verdict no independent reviewer gave."""
    return not v or bool(UNREVIEWED.search(v))


def queued():
    """Recipe keys that already have a review task anywhere on the board."""
    keys = set()
    for folder in FOLDERS:
        for p in (TASKS / folder).glob("*.md"):
            t = p.read_text(encoding="utf-8")
            if field(t, "kind") == "review":
                keys.add(recipe_key(t))
    return keys


def next_number():
    numbers = [int(m.group(1)) for folder in FOLDERS for p in (TASKS / folder).glob("*.md")
               if (m := re.match(r"(\d+)-", p.name))]
    return max(numbers, default=0) + 1


def task_text(key, v, today):
    return (f"# Review {key}\nkey: review-{key}\nkind: review\nrecipe: {key}\ndepends: []\nstatus: ready\n"
            f"## Why\nADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md "
            f"says `Verdict: {v or '(none)'}`, which no separate review lane gave.\n"
            f"## Acceptance\n- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict "
            f"accept, accept with fixes, or send back with numbered findings\n"
            f"- [ ] Any fix the reviewer makes passes lint, verify and build again\n"
            f"## Log\n- {today} planner (`Factory/plan_reviews.py`): queued; verdict was `{v or '(none)'}`.\n")


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--dry-run", action="store_true", help="print what would be queued, write nothing")
    ap.add_argument("--limit", type=int, help="queue at most N tasks")
    a = ap.parse_args()
    have, n, today = queued(), next_number(), datetime.date.today().isoformat()
    todo = [(r.name, v) for _, _, r, _ in recipes() if needs_review(v := verdict(r)) and r.name not in have]
    if a.limit is not None:
        todo = todo[:a.limit]
    for key, v in todo:
        path = TASKS / "Backlog" / f"{n:04d}-review-{key}.md"
        if not a.dry_run:
            path.write_text(task_text(key, v, today), encoding="utf-8")
        n += 1
    print(f"{'would queue' if a.dry_run else 'queued'} {len(todo)} review tasks; "
          f"{len(have)} recipes already had one")


if __name__ == "__main__":
    main()
