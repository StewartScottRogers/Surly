#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Get the pinned Surl and Curl (build/pins.yml) ready for verify, on this machine or in CI.

For each program: when one of its GitHub releases is tagged at the pinned commit, download that
release's binaries for this platform (checked against its SHA256SUMS); otherwise build them from
source as CI always did. A library (Surl.Api, Curl.Api, Libcurl) comes from the release when it carries
one at a stable version (Surl's do from v0.1.10); otherwise it is packed from source. Writes <out>/env.sh for a shell, and with
--github-env exports the same values to a GitHub Actions job.

Usage:  python3 build/fetch_pins.py --out DIR --surl-src PATH --curl-src PATH [--github-env] [--source-only]
                [--surl-commit SHA] [--curl-commit SHA]   (override pins.yml, as CI's surl_ref/curl_ref do)
        A source PATH is a checkout at the pinned commit (CI) or any clone that has it (git archive is used).
Then:   source DIR/env.sh && python3 build/verify.py ...
"""
import argparse, hashlib, json, os, platform, re, shutil, subprocess, sys, tarfile, zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPOS = {"surl": "StewartScottRogers/Surl", "curl": "StewartScottRogers/Curl"}
WINDOWS = os.name == "nt"
EXE = ".exe" if WINDOWS else ""


def rid():
    machine = platform.machine().lower()
    arch = "arm64" if machine in ("arm64", "aarch64") else "x64"
    osname = {"Windows": "win", "Linux": "linux", "Darwin": "osx"}[platform.system()]
    return f"{osname}-{arch}"


def pins():
    text = (HERE / "pins.yml").read_text(encoding="utf-8")
    found = dict(re.findall(r"^(surl|curl):\s*([0-9a-f]{40})", text, re.M))
    if set(found) != {"surl", "curl"}:
        sys.exit("pins.yml must name a 40-character surl and curl commit")
    return found


def nuget_pins():
    """{package: version} for every package build/packages.yml pins at a version, not "*" or null."""
    import yaml
    pins = yaml.safe_load((HERE / "packages.yml").read_text(encoding="utf-8")) or {}
    return {k: str(v) for k, v in pins.items() if v not in (None, "*")}


def run(cmd, **kw):
    print("+", " ".join(str(c) for c in cmd), flush=True)
    return subprocess.run(cmd, check=True, **kw)


def gh_json(args):
    r = subprocess.run(["gh", *args], capture_output=True, text=True)
    return json.loads(r.stdout) if r.returncode == 0 and r.stdout.strip() else None


def release_at(repo, commit):
    """The tag of a release of repo whose tag points at commit, or None."""
    releases = gh_json(["release", "list", "-R", repo, "--limit", "20", "--json", "tagName"]) or []
    for rel in releases:
        tag = rel["tagName"]
        sha = gh_json(["api", f"repos/{repo}/commits/{tag}", "--jq", "{sha: .sha}"])
        if sha and sha.get("sha") == commit:
            return tag
    return None


def assets(repo, tag):
    """The names of a release's assets."""
    found = gh_json(["release", "view", tag, "-R", repo, "--json", "assets"]) or {"assets": []}
    return [x["name"] for x in found["assets"]]


def download(repo, tag, patterns, into):
    into.mkdir(parents=True, exist_ok=True)
    args = ["gh", "release", "download", tag, "-R", repo, "-D", str(into), "--clobber", "-p", "SHA256SUMS"]
    for p in patterns:
        args += ["-p", p]
    run(args)
    sums = dict(reversed(line.split()) for line in (into / "SHA256SUMS").read_text().splitlines() if line.strip())
    got = [f for f in into.iterdir() if f.name != "SHA256SUMS"]
    for f in got:
        want = sums.get(f.name)
        if want and hashlib.sha256(f.read_bytes()).hexdigest() != want:
            sys.exit(f"{f.name}: SHA-256 does not match the release's SHA256SUMS")
    return got


def unpack(archive, dest, inner_prefix=""):
    """Extract archive into dest, keeping only entries under inner_prefix (with it stripped)."""
    dest.mkdir(parents=True, exist_ok=True)
    if archive.name.endswith((".zip", ".nupkg")):
        with zipfile.ZipFile(archive) as z:
            for info in z.infolist():
                name = info.filename
                if info.is_dir() or not name.startswith(inner_prefix):
                    continue
                target = dest / name[len(inner_prefix):]
                target.parent.mkdir(parents=True, exist_ok=True)
                with z.open(info) as src, open(target, "wb") as out:
                    shutil.copyfileobj(src, out)
        # A zip (and so a .nupkg) keeps no Unix permissions; Curl.Mcp has a dot in its name, so no
        # test on the extension will do: mark every extracted file executable.
        if not WINDOWS:
            for f in dest.rglob("*"):
                if f.is_file():
                    f.chmod(0o755)
    else:
        with tarfile.open(archive) as t:
            t.extractall(dest, filter="data")   # a tar keeps the release's own permissions


def source(name, src, commit, out):
    """A directory holding the program's source at commit."""
    src = Path(src)
    head = subprocess.run(["git", "-C", str(src), "rev-parse", "HEAD"], capture_output=True, text=True).stdout.strip()
    status = subprocess.run(["git", "-C", str(src), "status", "--porcelain"], capture_output=True, text=True).stdout.strip()
    if head == commit and not status:
        return src
    dest = out / "src" / name
    if dest.exists():
        shutil.rmtree(dest)
    dest.mkdir(parents=True)
    archive = subprocess.run(["git", "-C", str(src), "archive", commit], capture_output=True, check=True).stdout
    subprocess.run(["tar", "-x", "-C", str(dest)], input=archive, check=True)
    return dest


def build(project, into):
    run(["dotnet", "build", str(project), "-c", "Release", "-m:1", "-o", str(into), "-v", "q", "--nologo"])


def pack(project, feed):
    run(["dotnet", "pack", str(project), "-c", "Release", "-m:1",
         "-p:BundledProjectReferencesPrivateAssets=all", "-o", str(feed), "-v", "q", "--nologo"])


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--out", required=True)
    ap.add_argument("--surl-src", required=True)
    ap.add_argument("--curl-src", required=True)
    ap.add_argument("--github-env", action="store_true")
    ap.add_argument("--source-only", action="store_true", help="build every binary from source, ignoring releases")
    ap.add_argument("--surl-commit", help="the Surl commit to use instead of pins.yml's (CI's surl_ref input)")
    ap.add_argument("--curl-commit", help="the Curl commit to use instead of pins.yml's (CI's curl_ref input)")
    a = ap.parse_args()

    out = Path(a.out).resolve()
    bin_, feed = out / "bin", out / "feed"
    for d in (bin_, feed):
        if d.exists():
            shutil.rmtree(d)
        d.mkdir(parents=True)
    pin, r = pins(), rid()
    pin = {"surl": a.surl_commit or pin["surl"], "curl": a.curl_commit or pin["curl"]}
    src = {"surl": source("Surl", a.surl_src, pin["surl"], out), "curl": source("Curl", a.curl_src, pin["curl"], out)}
    how, packed = {}, set()
    # A program whose command and MCP host both come from nuget.org (below) needs neither its release's
    # binaries nor a build. Surl v0.4.0-preview.29 has no macOS binaries, but its tool packages run there.
    published = nuget_pins()
    from_nuget = {"surl": all(published.get(p) for p in ("Surly.Surl.Console", "Surly.Surl.Mcp")),
                  "curl": all(published.get(p) for p in ("Surly.Curl", "Surly.Curl.Mcp"))}

    # Surl: surl and surl-mcp, and Surl.Api when the release carries it (from v0.1.10, BL-1789)
    tag = None if a.source_only else release_at(REPOS["surl"], pin["surl"])
    if from_nuget["surl"] and published.get("Surly.Surl.Api"):
        how["surl"] = "tagged " + tag if tag else "no release"
    elif tag:
        ext = "zip" if r.startswith("win") else "tar.gz"
        dl = out / "download" / "surl"
        # Surl.Api from the release only while nuget.org does not carry it (ADR-0010).
        api = [] if nuget_pins().get("Surly.Surl.Api") else [
            n for n in assets(REPOS["surl"], tag) if re.fullmatch(r"Surly\.Surl\.Api\.\d+\.\d+\.\d+\.nupkg", n)]
        download(REPOS["surl"], tag, [f"surl-{r}.{ext}", f"surl-mcp-{r}.{ext}"] + api, dl)
        unpack(dl / f"surl-{r}.{ext}", bin_ / "surl")
        unpack(dl / f"surl-mcp-{r}.{ext}", bin_ / "surl-mcp")
        for name in api:
            shutil.copy2(dl / name, feed / name)
            packed.add("Surl.Api")
        how["surl"] = f"release {tag}" + (" with Surl.Api" if api else "")
    else:
        build(src["surl"] / "Application/Surl.Console", bin_ / "surl")
        build(src["surl"] / "Application/Surl.Mcp", bin_ / "surl-mcp")
        how["surl"] = "source"

    # Curl: curl, and curl-mcp from its tool package
    tag = None if a.source_only else release_at(REPOS["curl"], pin["curl"])
    if from_nuget["curl"]:
        how["curl"] = "tagged " + tag if tag else "no release"
    elif tag:
        ext = "zip" if r.startswith("win") else "tar.gz"
        dl = out / "download" / "curl"
        got = download(REPOS["curl"], tag, [f"curl-{r}.{ext}", f"Surly.Curl.Mcp.{r}.*.nupkg"], dl)
        unpack(dl / f"curl-{r}.{ext}", bin_ / "curl")
        mcp = next(f for f in got if f.name.startswith(f"Surly.Curl.Mcp.{r}."))
        unpack(mcp, bin_ / "curl-mcp", f"tools/any/{r}/")
        how["curl"] = f"release {tag}"
    else:
        build(src["curl"] / "Curl.Console", bin_ / "curl")
        build(src["curl"] / "Curl.Mcp", bin_ / "curl-mcp")
        how["curl"] = "source"

    # The book follows the nuget.org packages (ADR-0010): a package build/packages.yml pins at a
    # version is restored from nuget.org, as a reader's is, and never packed here. A host package
    # pinned there is installed from nuget.org as the .NET tool a reader runs with dnx.
    for package, folder, program in (("Surly.Surl.Mcp", "surl-mcp", "surl"), ("Surly.Curl.Mcp", "curl-mcp", "curl"),
                                     ("Surly.Curl", "curl", "curl"), ("Surly.Surl.Console", "surl", "surl")):
        if published.get(package):
            shutil.rmtree(bin_ / folder, ignore_errors=True)
            run(["dotnet", "tool", "install", package, "--version", published[package],
                 "--tool-path", str(bin_ / folder), "--add-source", "https://api.nuget.org/v3/index.json"])
            how[program] += f", {folder} from nuget.org {published[package]}"

    # A library nuget.org does not carry yet comes from the program's release (Surl.Api from v0.1.10),
    # else is packed from source.
    for project, package in ((src["surl"] / "Application/Surl.Api", "Surly.Surl.Api"),
                             (src["curl"] / "Curl.Api", "Surly.Curl.Api"), (src["curl"] / "Libcurl", "Surly.Libcurl")):
        if project.name not in packed and not published.get(package):
            pack(project, feed)

    # Each host binary: at the top of its folder when unpacked, built or installed with an apphost,
    # or, for a tool installed per platform from nuget.org, inside its .store (the launcher at the
    # top is then a .cmd on Windows).
    def host_binary(folder, names):
        top = next((bin_ / folder / n for n in names if (bin_ / folder / n).is_file()), None)
        return top or next((p for p in sorted((bin_ / folder).rglob("*"))
                            if p.is_file() and p.name in names and f"/{r}/" in p.as_posix()), None)
    surl_mcp = host_binary("surl-mcp", (f"surl-mcp{EXE}", f"Surl.Mcp{EXE}"))
    curl_mcp = host_binary("curl-mcp", (f"Curl.Mcp{EXE}", f"curl-mcp{EXE}"))
    curl_bin = host_binary("curl", (f"curl{EXE}",))
    surl_bin = host_binary("surl", (f"surl{EXE}",))
    if not surl_mcp or not curl_mcp or not curl_bin or not surl_bin:
        sys.exit(f"no binary: surl {surl_bin}, surl-mcp {surl_mcp}, curl {curl_bin}, curl-mcp {curl_mcp}")
    values = {
        "SURLY_SURL": surl_bin,
        "SURLY_CURL": curl_bin,
        "SURLY_SURL_MCP": surl_mcp,
        "SURLY_CURL_MCP": curl_mcp,
        "SURLY_NUGET_SOURCE": feed,
        "NUGET_PACKAGES": out / "nuget",   # fresh: Surly.* package versions repeat across pins
    }
    for k, v in values.items():
        if k.startswith("SURLY_") and k != "SURLY_NUGET_SOURCE" and not Path(v).exists():
            sys.exit(f"{k}: {v} is missing")
    posix = lambda p: Path(p).as_posix()
    # PATH entries are colon-separated, so on Windows a drive letter is written Git Bash's way: Z:/x is /z/x.
    shell = lambda p: re.sub(r"^([A-Za-z]):", lambda m: "/" + m.group(1).lower(), posix(p))
    lines = [f"export {k}={posix(v)!r}" for k, v in values.items()]
    lines.append(f"export PATH={shell(bin_ / 'surl')!r}:{shell(bin_ / 'curl')!r}:\"$PATH\"")
    (out / "env.sh").write_text(
        f"# Written by build/fetch_pins.py: Surl {pin['surl'][:9]} ({how['surl']}), Curl {pin['curl'][:10]} ({how['curl']}), {r}.\n"
        + "\n".join(lines) + "\n", encoding="utf-8")
    if a.github_env:
        with open(os.environ["GITHUB_ENV"], "a", encoding="utf-8") as env:
            for k, v in values.items():
                env.write(f"{k}={v}\n")
        with open(os.environ["GITHUB_PATH"], "a", encoding="utf-8") as path:
            path.write(f"{bin_ / 'surl'}\n{bin_ / 'curl'}\n")
    print(f"Surl {pin['surl'][:9]}: {how['surl']}; Curl {pin['curl'][:10]}: {how['curl']}; {r}; env in {out / 'env.sh'}")


if __name__ == "__main__":
    main()
