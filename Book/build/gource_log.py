# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Write one Gource custom log of the Surly, Curl and Surl repositories, for the README's film.

Each line is unix time|author|A/M/D|/<repo>/<path>. Gource's own git reading is not used, so
the three histories can share one tree. Usage:

  python build/gource_log.py all.log [repos-folder]        (repos-folder defaults to Z:/repos)

Then render and shrink, as the film in images/ was made (Gource 0.53, ffmpeg):

  gource all.log -1280x720 --seconds-per-day 0.5 --auto-skip-seconds 0.2 --max-file-lag 0.05 \\
    --file-idle-time 0 --hide mouse,progress,filenames \\
    --title "Surly  ·  Curl + Surl + the cookbook, built commit by commit" --date-format "%d %B %Y" \\
    --background-colour 1C1A17 --font-colour F3E6D0 --highlight-colour E8752A --dir-colour B8A98F \\
    --bloom-intensity 0.35 --camera-mode overview --dir-name-depth 1 --font-size 18 --user-scale 1.4 \\
    --stop-at-end -r 30 -o - \\
  | ffmpeg -r 30 -f image2pipe -vcodec ppm -i - -vcodec libx264 -preset slow -pix_fmt yuv420p -crf 24 \\
    -movflags +faststart images/surly-history.mp4
  ffmpeg -i images/surly-history.mp4 -vf "setpts=PTS/2.45,fps=15,scale=960:-1" -c:v libwebp \\
    -quality 65 -compression_level 6 -loop 0 -an images/surly-history.webp
"""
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


def main():
    target = sys.argv[1]
    folder = sys.argv[2] if len(sys.argv) > 2 else "Z:/repos"
    rows = sorted((row for repo in REPOS for row in changes_in(folder, repo)), key=lambda row: row[0])
    with open(target, "w", encoding="utf-8", newline="\n") as log:
        for stamp, author, kind, path in rows:
            log.write(f"{stamp}|{author}|{kind}|{path}\n")
    print(len(rows), "changes")


if __name__ == "__main__":
    main()
