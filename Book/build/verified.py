#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
"""List every recipe in the book that is not yet verified, and why (ADR-0028).

A recipe is fully verified when the newest CI verify run made with the current pins (build/pins.yml
and packages.yml) ran it, unchanged since, on Linux, macOS and Windows, and every case passed on each.
build/verify_results.py finds that run and writes generated/verification.json; run it first (the
website's build does). Every other recipe is listed with each reason that applies:

  not-written      planned in editorial/plan.yml; no folder yet
  not-accepted     written, but the author has not accepted it (plan status drafted)
  no-run           no CI verify run was made with the current pins yet
  changed          the recipe changed since that run, so its result no longer counts
  new              the recipe is newer than that run
  broken-<os>      a case failed on that platform
  flaky-<os>       a case failed, then passed on a retry, on that platform
  not-run-<os>     the run has no result for it on that platform (its shard stopped early)
  broken-here      the last verify.py on this machine (its verified.yml) was broken

A recipe whose only reasons are flaky-<os> and not-run-<os> has the status "partial" everywhere
else in the book and the site, so every count of verified recipes agrees (ADR-0030).

Usage:  python3 build/verified.py [filters] [--json] [--count]
  --part N | <part folder>    one part (1 to 6, or 04-advanced)
  --chapter TEXT              chapters whose folder contains TEXT
  --protocol NAME             recipes naming this protocol (http, ftp, ws-repl, ...)
  --surface console|csharp|mcp
  --reason TEXT               rows with a reason starting with TEXT (broken, broken-macos, not-written, ...)
  --key TEXT                  keys containing TEXT
  --all                       list verified recipes too
  --json                      one JSON object per line instead of the table
  --count                     only the totals by reason
Exit:   0 always (a list, not a gate); 2 on a bad argument.
"""
import argparse
import json
import sys
from collections import Counter
from pathlib import Path

import yaml

BOOK = Path(__file__).resolve().parent.parent
PLATFORMS = ("linux", "macos", "windows")


def load_yaml(path):
    return yaml.safe_load(path.read_text(encoding="utf-8")) if path.exists() else None


def recipe_folders():
    return {p.parent.name: p.parent for p in BOOK.glob("parts/*/chapters/*/recipes/*/recipe.yml")}


def rows():
    """Every planned recipe with its verification state and reasons, in plan order."""
    plan = load_yaml(BOOK / "editorial" / "plan.yml")["recipes"]
    summary = BOOK / "generated" / "verification.json"
    record = json.loads(summary.read_text(encoding="utf-8")) if summary.exists() else None
    results = (record or {}).get("recipes") or {}
    folders = recipe_folders()
    out = []
    for r in plan:
        key = r["key"]
        folder = folders.get(key)
        reasons = []
        result = results.get(key, {"state": "new", "platforms": {}})
        platforms = result["platforms"]
        if folder is None:
            reasons.append("not-written")
        else:
            if r["status"] == "drafted":
                reasons.append("not-accepted")
            if not (record or {}).get("run"):
                reasons.append("no-run")
            elif result["state"] != "ran":
                reasons.append(result["state"])
            else:
                for os_name in PLATFORMS:
                    state = platforms.get(os_name)
                    if state is None:
                        reasons.append(f"not-run-{os_name}")
                    elif state != "verified":
                        reasons.append(f"{state}-{os_name}")
            local = load_yaml(folder / "verified.yml")
            if local and local.get("status") == "broken":
                reasons.append("broken-here")
        out.append({"key": key, "title": r["title"], "part": r["part"], "chapter": r["chapter"],
                    "surface": r["surface"], "protocols": r.get("protocols", []), "plan": r["status"],
                    "platforms": platforms, "reasons": reasons})
    return out, record


def part_matches(part, wanted):
    return part == wanted or (wanted.isdigit() and part.startswith(f"{int(wanted):02d}-"))


def main(argv=None):
    ap = argparse.ArgumentParser(add_help=False)
    for name in ("--part", "--chapter", "--protocol", "--surface", "--reason", "--key"):
        ap.add_argument(name)
    for name in ("--all", "--json", "--count", "-h", "--help"):
        ap.add_argument(name, action="store_true")
    try:
        args = ap.parse_args(argv)
    except SystemExit:
        return 2
    if args.h or args.help:
        print(__doc__.strip())
        return 0
    all_rows, record = rows()
    picked = [r for r in all_rows
              if (args.all or r["reasons"])
              and (not args.part or part_matches(r["part"], args.part))
              and (not args.chapter or args.chapter in r["chapter"])
              and (not args.protocol or args.protocol in r["protocols"])
              and (not args.surface or r["surface"] == args.surface)
              and (not args.reason or any(x.startswith(args.reason) for x in r["reasons"]))
              and (not args.key or args.key in r["key"])]
    if args.json:
        for r in picked:
            print(json.dumps(r, ensure_ascii=False))
        return 0
    if record is None:
        print("No generated/verification.json: run python3 build/verify_results.py first (it needs gh)")
    elif not record.get("run"):
        print("No CI verify run was made with the current pins yet (build/verify_results.py found none)")
    else:
        print(f"CI verify run {record['run']} of {record['date']} ({record['url']}), commit {record['commit'][:10]}")
    full = sum(1 for r in all_rows if not r["reasons"])
    print(f"{full} of {len(all_rows)} planned recipes fully verified on all three platforms; {len(picked)} listed")
    counts = Counter(x for r in picked for x in r["reasons"])
    print("By reason: " + (", ".join(f"{k} {n}" for k, n in sorted(counts.items())) or "none"))
    if args.count:
        return 0
    print()
    width = max([len(r["key"]) for r in picked] + [3])
    for r in picked:
        print(f"{r['key']:<{width}}  {r['surface']:<7}  {' '.join(r['reasons']) or 'verified'}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
