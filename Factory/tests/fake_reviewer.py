# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../../Book/LICENSE-CODE.txt.
"""Stand-in reviewer: reads the brief, writes review.md with the verdict given (or nothing)."""
import re, sys
from pathlib import Path
brief = sys.stdin.read()
rel = re.search(r"Write (\S+)/review\.md", brief).group(1)
folder = Path(sys.argv[1]) if len(sys.argv) > 3 else None
verdict, mode = sys.argv[-2], sys.argv[-1]
root = Path(sys.argv[1])
target = root / Path(rel).name
if mode == "none":
    sys.exit(0)
if mode == "touch":
    (target / "recipe.adoc").write_text((target / "recipe.adoc").read_text(encoding="utf-8") + "\n// fixed\n", encoding="utf-8")
(target / "review.md").write_text(f"<!-- c -->\n# Review\nVerdict: {verdict}\nChecked.\n## Findings\n1. The Problem needs the reader's words.\n", encoding="utf-8")
