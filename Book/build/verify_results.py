#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Bring the verify results from CI into a build of the book (ADR-0016).

verified.yml is never committed (ADR-0012): the verify workflow keeps it as an artifact
of each run, one per platform and shard. This finds the latest verify run made from the
same pins as this checkout (Book/build/pins.yml and packages.yml identical at the run's
commit), downloads its artifacts, and merges the three platforms into one verified.yml
per recipe, but only for a recipe whose inputs are unchanged since that run. A recipe
edited, added or given a new program since then has no result, and the book shows it as
a draft until the next verify run.

    python3 build/verify_results.py                # report what would be merged; write nothing
    python3 build/verify_results.py --into-tree    # write verified.yml into each recipe (CI)
    python3 build/verify_results.py --run 123456   # use this run, if its pins match

Either way it writes generated/verification.json (ADR-0028): the run, and for every recipe what
each platform gave (verified, flaky or broken, from each shard's verify.log) and whether the
recipe changed since. build/verified.py and the website's Verification page list from it.

Needs git with the run's commit reachable (it is fetched if missing) and the gh CLI with a
token that can read Actions. With no matching run it writes nothing and exits 0: the book
then shows every recipe as a draft, which is true of that build."""
import argparse, json, subprocess, sys, tempfile
from pathlib import Path
import yaml

BOOK = Path(__file__).resolve().parent.parent
ROOT = BOOK.parent
PIN_FILES = ["Book/build/pins.yml", "Book/build/packages.yml"]
# Files in a recipe folder that verify does not read: prose and what the build generates.
NOT_INPUTS = {"recipe.adoc", "review.md", "run.sh", "run.ps1", "mcp.json", "verified.yml"}
PLATFORMS = ["windows", "linux", "macos"]
SUMMARY = BOOK / "generated" / "verification.json"
ARTIFACT_OS = {"ubuntu": "linux", "macos": "macos", "windows": "windows"}


def run(*args, check=True):
    return subprocess.run(args, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", check=check).stdout


def inputs_by_key(commit):
    """{key: {(relative file, blob id)}} for every recipe at commit: what verify ran."""
    found = {}
    for line in run("git", "ls-tree", "-r", commit, "--", "Book/parts").splitlines():
        meta, path = line.split("\t", 1)
        parts = path.split("/")
        if "recipes" not in parts[:-2]:
            continue
        i = parts.index("recipes")
        if len(parts) < i + 3:
            continue
        key, rel = parts[i + 1], "/".join(parts[i + 2:])
        if rel.split("/")[0] in NOT_INPUTS or rel.startswith(".generated/"):
            continue
        found.setdefault(key, set()).add((rel, meta.split()[2]))
    return found


def same_pins(commit):
    for f in PIN_FILES:
        theirs = run("git", "show", f"{commit}:{f}", check=False)
        if theirs.replace("\r\n", "\n") != (ROOT / f).read_text(encoding="utf-8").replace("\r\n", "\n"):
            return False
    return True


def have(commit):
    if subprocess.run(["git", "cat-file", "-e", f"{commit}^{{commit}}"], cwd=ROOT, capture_output=True).returncode:
        subprocess.run(["git", "fetch", "-q", "--depth=1", "origin", commit], cwd=ROOT, capture_output=True)
    return not subprocess.run(["git", "cat-file", "-e", f"{commit}^{{commit}}"], cwd=ROOT, capture_output=True).returncode


def find_run(wanted=None):
    """The newest completed verify run, pushed from a verify-run/ branch (so it used pins.yml,
    not an override typed into the Actions tab), whose pins match this checkout and whose
    artifacts are still kept."""
    runs = json.loads(run("gh", "run", "list", "--workflow", "verify.yml", "--limit", "50", "--json",
                          "databaseId,headSha,event,status,conclusion,createdAt,url"))
    for r in runs:
        if wanted and r["databaseId"] != wanted:
            continue
        if r["status"] != "completed" or (r["event"] != "push" and not wanted):
            continue
        if not have(r["headSha"]) or not same_pins(r["headSha"]):
            if wanted:
                sys.exit(f"run {wanted}: its pins differ from this checkout's, or its commit cannot be fetched")
            continue
        arts = json.loads(run("gh", "api", f"repos/{{owner}}/{{repo}}/actions/runs/{r['databaseId']}/artifacts"))
        if not [a for a in arts["artifacts"] if not a["expired"] and a["name"].startswith("verified-")]:
            continue
        return r
    return None


def platform_results(tmp):
    """{key: {platform: verified | flaky | broken}} from each shard's verify.log. verify.py prints
    "<key>: flaky: ..." and then "<key>: verified" for a recipe that passed only on a retry: keep flaky."""
    out = {}
    for log in tmp.glob("verified-*/verify.log"):
        platform = ARTIFACT_OS.get(log.parent.name.split("-")[1], log.parent.name)
        for line in log.read_text(encoding="utf-8", errors="replace").splitlines():
            key, _, rest = line.partition(": ")
            state = rest.split(":")[0].strip()
            if state in ("verified", "flaky", "broken") and key and " " not in key:
                cell = out.setdefault(key, {})
                if cell.get(platform) != "flaky":
                    cell[platform] = state
    return out


def partial_reasons(platforms):
    """Why a recipe with no failure is still not verified (ADR-0030), from {platform: state}."""
    flaky = [f"passed only on a retry on {p}" for p in PLATFORMS if platforms.get(p) == "flaky"]
    return flaky + [f"not run on {p}" for p in PLATFORMS if p not in platforms]


def merge(records, platforms):
    """One record per platform -> one record for the recipe. platforms: what verify.log says each gave."""
    by_platform = {}
    for rec in records:
        for p in rec.get("platforms", []):
            by_platform.setdefault(p, rec)
    broken = sorted(p for p, rec in by_platform.items() if rec.get("status") == "broken")
    passed = sorted(p for p, rec in by_platform.items() if rec.get("status") == "verified")
    order = lambda ps: [p for p in PLATFORMS if p in ps] + sorted(set(ps) - set(PLATFORMS))
    cases = {}
    for rec in by_platform.values():
        for cid, result in (rec.get("cases") or {}).items():
            cases.setdefault(cid, []).append(result)
    merged_cases = {cid: "fail" if "fail" in rs else "pass" if "pass" in rs else rs[0] for cid, rs in cases.items()}
    first = by_platform[(order(broken) or order(passed))[0]]
    partial = [] if broken else partial_reasons(platforms)
    out = {"status": "broken" if broken else "partial" if partial else "verified", "versions": first.get("versions", {}),
           "date": max(rec.get("date", "") for rec in by_platform.values()),
           "platforms": order(broken or passed), "cases": merged_cases}
    if partial:
        out["partial"] = partial
    # What each pattern case printed, from one platform: Linux first, as the book's commands are POSIX.
    observed = {}
    for p in ("linux", "macos", "windows"):
        for cid, text in (by_platform.get(p, {}).get("observed") or {}).items():
            observed.setdefault(cid, text)
    if observed:
        out["observed"] = observed
    if broken:
        out["failures"] = [f"{p}: {f}" for p in order(broken) for f in by_platform[p].get("failures", [])]
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--into-tree", action="store_true", help="write verified.yml into each recipe folder")
    ap.add_argument("--run", type=int, help="use this verify run (its pins must still match)")
    args = ap.parse_args()

    r = find_run(args.run)
    if not r:
        print("verify_results: no completed verify run matches these pins; every recipe stays a draft")
        SUMMARY.parent.mkdir(exist_ok=True)
        SUMMARY.write_text(json.dumps({"run": None, "recipes": {}}), encoding="utf-8")
        return
    print(f"verify_results: run {r['databaseId']} ({r['createdAt'][:10]}, {r['conclusion']}) at {r['headSha'][:8]}: {r['url']}")

    then, now = inputs_by_key(r["headSha"]), inputs_by_key("HEAD")
    folders = {}
    for p in BOOK.glob("parts/*/chapters/*/recipes/*/recipe.yml"):
        folders[p.parent.name] = p.parent

    with tempfile.TemporaryDirectory() as tmp:
        run("gh", "run", "download", str(r["databaseId"]), "--pattern", "verified-*", "-D", tmp)
        records = {}
        for f in Path(tmp).glob("verified-*/**/verified.yml"):
            records.setdefault(f.parent.name, []).append(yaml.safe_load(f.read_text(encoding="utf-8")))
        per_platform = platform_results(Path(tmp))

    counts = {"verified": 0, "partial": 0, "broken": 0, "changed": 0, "new": 0}
    summary = {"run": r["databaseId"], "url": r["url"], "date": r["createdAt"][:10], "commit": r["headSha"],
               "recipes": {}}
    for key, folder in sorted(folders.items()):
        state = "new" if key not in then or key not in records else "changed" if then[key] != now.get(key) else "ran"
        summary["recipes"][key] = {"state": state, "platforms": per_platform.get(key, {})}
        if state == "new":
            counts["new"] += 1
            continue
        if state == "changed":
            counts["changed"] += 1
            continue
        rec = merge(records[key], per_platform.get(key, {}))
        rec["evidence"] = r["url"]
        counts[rec["status"]] += 1
        if args.into_tree:
            (folder / "verified.yml").write_text(
                f"# Merged by build/verify_results.py from verify run {r['databaseId']} of commit {r['headSha'][:12]}.\n"
                "# Not committed (ADR-0012, ADR-0016).\n" + yaml.safe_dump(rec, sort_keys=False), encoding="utf-8")
    SUMMARY.parent.mkdir(exist_ok=True)
    SUMMARY.write_text(json.dumps(summary, indent=1, sort_keys=True), encoding="utf-8")
    print(f"verify_results: {counts['verified']} verified, {counts['partial']} partial, {counts['broken']} broken, "
          f"{counts['changed']} changed since that run, {counts['new']} new or not run"
          + ("" if args.into_tree else " (nothing written; --into-tree writes them)"))


if __name__ == "__main__":
    main()
