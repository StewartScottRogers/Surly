# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Write one Gource custom log of the Surly, Curl and Surl repositories, for the film (build/film.py).

Each line is unix time|author|A/M/D|/<repo>/<path>. Gource's own git reading is not used, so
the three histories can share one tree. Usage:

  python build/gource_log.py all.log [repos-folder]        (repos-folder defaults to the folder this clone is in)
"""
import pathlib
import subprocess
import sys

REPOS = ["Surly", "Curl", "Surl"]
# One person commits under three spellings of the same name; show it once.
NAMES = {"Stewart  Scott Rogers": "Stewart Rogers", "Stewart Scott Rogers": "Stewart Rogers"}


def changes_in(folder, repo):
    """Every file change in one repository, oldest first, with its path under /<repo>/."""
    out = subprocess.run(
        ["git", "-C", f"{folder}/{repo}", "log", "--reverse", "--no-renames", "--name-status",
         "--format=@%at|%an", "HEAD"],
        capture_output=True, text=True, encoding="utf-8", errors="replace", check=True).stdout
    stamp = author = None
    for line in out.splitlines():
        if line.startswith("@"):
            stamp, author = line[1:].split("|", 1)
            author = NAMES.get(author, author)
        elif line and stamp:
            parts = line.split("\t")
            kind = parts[0][0] if parts[0][0] in "AMD" else "M"
            yield int(stamp), author, kind, f"/{repo}/{parts[-1]}"


def write_log(target, folder):
    """Write every change of the three repositories, oldest first, and return how many there were."""
    rows = sorted((row for repo in REPOS for row in changes_in(folder, repo)), key=lambda row: row[0])
    with open(target, "w", encoding="utf-8", newline="\n") as log:
        for stamp, author, kind, path in rows:
            log.write(f"{stamp}|{author}|{kind}|{path}\n")
    return len(rows)


def main():
    folder = sys.argv[2] if len(sys.argv) > 2 else str(pathlib.Path(__file__).resolve().parents[3])
    print(write_log(sys.argv[1], folder), "changes")


if __name__ == "__main__":
    main()
