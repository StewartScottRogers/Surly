#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Which protocols lack their triplet of recipes (ADR-0023).

  python3 build/coverage.py            the protocols below the minimum; exit 1 if there are any
  python3 build/coverage.py --all      every protocol, covered or not

A protocol is each URL scheme `surl -V` lists, each scheme `curl --version` and `curl --extended-help`
list, and each feature with no scheme that `curl --extended-help` lists. Secure variants count on
their own. A protocol meets the minimum when editorial/plan.yml has a triplet for it: one triplet id
whose console, csharp and mcp rows all name the protocol in `protocols`. Planned rows count, so a
gap is closed as soon as its rows are planned.

The programs are found as verify.py finds them: SURLY_SURL and SURLY_CURL, else surl and curl on PATH
(source .rel/pN/env.sh first, so the pinned builds answer).
"""
import os, re, shutil, subprocess, sys
from collections import defaultdict
from plan import load

SURFACES = ("console", "csharp", "mcp")


def program(variable, name):
    path = os.environ.get(variable) or shutil.which(name)
    if not path:
        sys.exit(f"{name} not found: set {variable} or put {name} on PATH (source .rel/pN/env.sh)")
    return path


def output_of(*command):
    return subprocess.run(command, capture_output=True, encoding="utf-8", errors="replace").stdout


def words_after(label, text):
    match = re.search(rf"^{label}:\s*(.*)$", text, re.M)
    return match.group(1).split() if match else []


def protocols_the_programs_list():
    """Every protocol, mapped to its kind: original, extended or feature."""
    surl_version = output_of(program("SURLY_SURL", "surl"), "-V")
    curl = program("SURLY_CURL", "curl")
    curl_version = output_of(curl, "--version")
    curl_extended = output_of(curl, "--extended-help")

    kinds = {}
    for scheme in words_after("Protocols", surl_version) + words_after("Protocols", curl_version):
        kinds.setdefault(scheme, "original")
    for scheme in words_after("Extended", surl_version):
        kinds.setdefault(scheme, "extended")
    for line in curl_extended.splitlines():
        feature = re.match(r"^([\w+.-]+): ", line)
        schemes = re.findall(r"Schemes: ([^.]*)\.", line)
        if not feature or not schemes:
            continue
        if schemes[-1].strip() == "none":
            kinds.setdefault(feature.group(1), "feature")
        else:
            for scheme in schemes[-1].split(","):
                kinds.setdefault(scheme.strip(), "extended")
    if not kinds:
        sys.exit("the programs listed no protocols: check that SURLY_SURL and SURLY_CURL run")
    return kinds


def coverage_from_the_plan(rows):
    """For each protocol: how many rows each surface has, and whether a whole triplet names it."""
    rows_per_surface = defaultdict(lambda: dict.fromkeys(SURFACES, 0))
    surfaces_per_triplet = defaultdict(lambda: defaultdict(set))
    for row in rows:
        for protocol in row.get("protocols", []):
            rows_per_surface[protocol][row["surface"]] += 1
            if row.get("triplet"):
                surfaces_per_triplet[protocol][row["triplet"]].add(row["surface"])
    has_triplet = {protocol for protocol, triplets in surfaces_per_triplet.items()
                   if any(set(SURFACES) <= surfaces for surfaces in triplets.values())}
    return rows_per_surface, has_triplet


def main():
    show_all = "--all" in sys.argv[1:]
    kinds = protocols_the_programs_list()
    rows_per_surface, has_triplet = coverage_from_the_plan(load())

    below_minimum = [protocol for protocol in kinds if protocol not in has_triplet]
    shown = list(kinds) if show_all else below_minimum
    print(f"{'protocol':<28}{'kind':<10}{'console':>8}{'csharp':>8}{'mcp':>8}  triplet")
    for kind in ("original", "extended", "feature"):
        for protocol in sorted(p for p in shown if kinds[p] == kind):
            counts = rows_per_surface[protocol]
            triplet = "yes" if protocol in has_triplet else "NO"
            print(f"{protocol:<28}{kind:<10}" + "".join(f"{counts[s]:>8}" for s in SURFACES) + f"  {triplet}")
    print(f"\n{len(kinds)} protocols; {len(kinds) - len(below_minimum)} have a triplet; "
          f"{len(below_minimum)} are below the minimum (ADR-0023)")
    sys.exit(1 if below_minimum else 0)


if __name__ == "__main__":
    main()
