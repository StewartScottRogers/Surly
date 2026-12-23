# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Render the Gource film of the Surly, Curl and Surl repositories, and its cover cuts.

The film tracks the source, so the book workflow renders it again on every publish; the copies in
images/ are what a local build uses when Gource is not at hand. Usage:

  python build/film.py [repos-folder] [into-folder]     (defaults: the folder this clone is in, and images/)

Needs Gource (0.51 or later) and ffmpeg on the PATH; on a machine with no display, run it under
xvfb-run. Writes four files into the folder:

  surly-history.mp4         the whole film, 1280x720, for the site and the README's link
  surly-history.webp        a 20-second loop at 960 wide, for the README
  surly-history-cover.mp4   a 20-second silent loop cut to the cover's film panel (1128x504)
  surly-history-cover.jpg   one still of the panel, for the still covers (cover.svg, cover.png, the PDF)
"""
import pathlib
import shutil
import subprocess
import sys
import tempfile

import gource_log

BOOK = pathlib.Path(__file__).resolve().parent.parent

# The cover's film panel, in the cover's own units (images/cover.svg: the panel inside its sand border).
PANEL_WIDTH, PANEL_HEIGHT = 1128, 504
LOOP_SECONDS = 20

GOURCE = ["-1280x720", "--seconds-per-day", "0.5", "--auto-skip-seconds", "0.2", "--max-file-lag", "0.05",
          "--file-idle-time", "0", "--hide", "mouse,progress,filenames",
          "--title", "Surly  ·  Curl + Surl + the cookbook, built commit by commit",
          "--date-format", "%d %B %Y",
          "--background-colour", "1C1A17", "--font-colour", "F3E6D0", "--highlight-colour", "E8752A",
          "--dir-colour", "B8A98F", "--bloom-intensity", "0.35", "--camera-mode", "overview",
          "--dir-name-depth", "1", "--font-size", "18", "--user-scale", "1.4",
          "--stop-at-end", "-r", "30", "-o", "-"]


def ffmpeg(*arguments):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *arguments], check=True)


def seconds_long(video):
    out = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0",
                          str(video)], capture_output=True, text=True, check=True).stdout
    return float(out.strip())


def render_film(log, film):
    """Gource draws frames; ffmpeg turns them into an H.264 film that starts playing before it has all loaded."""
    # shutil.which finds gource.cmd too, the form Gource's Windows installer puts on the PATH.
    program = shutil.which("gource") or "gource"
    gource = subprocess.Popen([program, str(log), *GOURCE], stdout=subprocess.PIPE)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-r", "30", "-f", "image2pipe", "-vcodec", "ppm",
                    "-i", "-", "-vcodec", "libx264", "-preset", "slow", "-pix_fmt", "yuv420p", "-crf", "24",
                    "-movflags", "+faststart", str(film)], stdin=gource.stdout, check=True)
    gource.stdout.close()
    if gource.wait():
        sys.exit("gource failed")


def write_cuts(film, into):
    """The README loop, the cover's panel loop and the cover's still, all taken from the whole film.
    The loops are sped up to last LOOP_SECONDS however long the history grows."""
    speed = max(1.0, seconds_long(film) / LOOP_SECONDS)
    # The film is 16:9; the panel is wider, so the panel cut keeps the middle band, where the tree grows.
    panel = f"scale={PANEL_WIDTH}:-2,crop={PANEL_WIDTH}:{PANEL_HEIGHT}"
    ffmpeg("-i", str(film), "-vf", f"setpts=PTS/{speed:.3f},fps=15,scale=960:-1", "-c:v", "libwebp",
           "-quality", "65", "-compression_level", "6", "-loop", "0", "-an", str(into / "surly-history.webp"))
    ffmpeg("-i", str(film), "-vf", f"setpts=PTS/{speed:.3f},fps=24,{panel}", "-an", "-c:v", "libx264",
           "-preset", "slow", "-crf", "30", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
           str(into / "surly-history-cover.mp4"))
    # The still is taken near the end, when the tree is fullest but the last changes still flash.
    ffmpeg("-sseof", "-3", "-i", str(film), "-vf", panel, "-frames:v", "1", "-q:v", "4",
           str(into / "surly-history-cover.jpg"))


def main():
    repos = sys.argv[1] if len(sys.argv) > 1 else str(BOOK.parent.parent)
    into = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else BOOK / "images"
    into.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        log = pathlib.Path(work) / "all.log"
        print(gource_log.write_log(log, repos), "changes in the log")
        render_film(log, into / "surly-history.mp4")
    write_cuts(into / "surly-history.mp4", into)
    print(f"film: {seconds_long(into / 'surly-history.mp4'):.0f} seconds, and its cuts, in {into}")


if __name__ == "__main__":
    main()
