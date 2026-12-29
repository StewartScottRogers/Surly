#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Build the book from every recipe's recipe.yml and recipe.adoc.

For each recipe it writes, into the recipe's .generated/ folder: attributes.adoc
(metadata and verification status as AsciiDoc attributes), solution.adoc (the
solution commands and their expected output, as the book shows them),
claims.adoc (every other case as a checked claim), and beside the recipe run.sh
and run.ps1 (the solution, runnable by a reader on either platform). A recipe
whose solution is a C# program (schema 2, ADR-0008) shows the program's source
before the commands, and its run scripts call `dotnet run`. A recipe whose
solution is MCP calls shows each call, what it saves and what it must answer,
and gets mcp.json (a client configuration for both hosts) in place of the run
scripts. Then it
writes generated/ at the book root (identity, spine, index.json, by-protocol)
and renders out/surly.html and out/recipes/<key>.html with Asciidoctor.

Usage:  python3 build/build.py [--only KEY ...]
        --only renders just those recipes' pages and not the whole book (the factory's per-task
        check, which a full build at the end of the shift completes); every generated file is
        still written.
Needs:  python3 with PyYAML; asciidoctor on PATH (npm install -g asciidoctor)
"""
import json, re, shlex, shutil, subprocess, sys
from pathlib import Path
import yaml
from recipes import (BOOK, served_chain, without_asciidoc_marks, PS_DIR, recipes, book_values, server_commands, solution_servers, setup_commands, seed_commands, solution_case, case_command,
                     programs, versions_text, mcp_hosts, protocols_and_features)

GEN, OUT = BOOK / "generated", BOOK / "out"


# On Windows a served chain's intermediates stay in the user's CA store when surl is stopped by force (served_chain).
PS_REMOVE_INTERMEDIATES = [
    "# Stopping surl by force leaves the chain's intermediate in your CA certificate store: take exactly that one out.",
    "function Remove-Intermediates($chainFile) {",
    "  $store = New-Object Security.Cryptography.X509Certificates.X509Store 'CA', 'CurrentUser'",
    "  $store.Open('ReadWrite')",
    "  [regex]::Matches([IO.File]::ReadAllText((Join-Path $PWD $chainFile)), '(?s)-----BEGIN CERTIFICATE-----(.+?)-----END') | ForEach-Object {",
    "    $store.Remove((New-Object Security.Cryptography.X509Certificates.X509Certificate2 (, [Convert]::FromBase64String($_.Groups[1].Value))))",
    "  }",
    "  $store.Close()",
    "}",
]


def shell_block(lines, lang="shell"):
    return f"[source,{lang}]\n----\n" + "\n".join(lines) + "\n----\n"


def mcp_config(spec):
    """mcp.json: both hosts as an MCP client starts them, each confined by an environment
    variable (never a path argument, which cmd.exe breaks on a space). Each must be an absolute folder."""
    # A host build/packages.yml pins at a version is started from nuget.org, as a reader would
    # (ADR-0010): dnx <package>@<version> --yes. One not published there yet is a command on PATH.
    pins = yaml.safe_load((Path(__file__).resolve().parent / "packages.yml").read_text(encoding="utf-8")) or {}

    def host(command, package, root_var):
        version = pins.get(package)
        start = ({"command": "dnx", "args": [f"{package}@{version}", "--yes"]} if version not in (None, "*")
                 else {"command": command})
        return {**start, "env": {root_var: "/absolute/path/to/this/folder"}}

    servers = {}
    if "surl-mcp" in mcp_hosts(spec):
        servers["surl"] = host("surl-mcp", "Surly.Surl.Mcp", "SURL_MCP_ROOT")
    if "curl-mcp" in mcp_hosts(spec):
        servers["curl"] = host("curl-mcp", "Surly.Curl.Mcp", "CURL_MCP_ROOT")
    return json.dumps({"mcpServers": servers}, indent=2) + "\n"


def expected_lines(case, observed=None):
    """What a case prints: its exact output, or for a pattern what the last verify run saw (observed,
    from verified.yml, ADR-0030), or the pattern itself when no run has been recorded."""
    exp = case["expect"]
    if "stdout-matches" in exp and observed is not None:
        return printable(observed).rstrip("\n").split("\n")
    out = []
    if "stdout" in exp:
        out += exp["stdout"].rstrip("\n").split("\n")
    elif "stdout-matches" in exp:
        out.append(f"(output matching /{exp['stdout-matches']}/)")
    return out


def printable(text):
    """Output fit for a page: a tab as it is, any other control character as its \\x code."""
    return "".join(ch if ch in "\n\t" or ord(ch) >= 32 and ord(ch) != 127 else f"\\x{ord(ch):02x}"
                   for ch in text.replace("\r\n", "\n"))


URL = re.compile(r"[a-z][a-z0-9+.-]*://\S+")


def listen_lines(args):
    """What one surl command line prints as it starts, as measured on Surl v0.1.10: a Listening
    line per listen URL in order, then one per --proxy URL, then "Control endpoint listening on"
    for --control (its URL with a trailing slash). --user-ldap's URL is a directory surl queries,
    not one it listens on."""
    listen, proxy, control = [], [], []
    skip = False
    for i, arg in enumerate(args):
        if skip:
            skip = False
            continue
        name, eq, value = arg.partition("=")
        if name in ("--control", "--proxy", "--user-ldap"):
            if not eq:
                value = args[i + 1] if i + 1 < len(args) else ""
                skip = True
            if name == "--control" and URL.fullmatch(value):
                control.append(value if re.search(r"://[^/]+/", value) else value + "/")
            elif name == "--proxy" and URL.fullmatch(value):
                proxy.append(value)
            continue
        if URL.fullmatch(arg):
            listen.append(arg)
    return ([f"Listening on {u}" for u in listen + proxy]
            + [f"Control endpoint listening on {u}" for u in control])


def source_block(recipe, program):
    """A C# program's source, as the book shows it."""
    return (f".{program}\n[source,csharp]\n----\n"
            + (recipe / program).read_text(encoding="utf-8").rstrip("\n") + "\n----\n")


def mono(text):
    """Literal monospace for a table cell: no replacements (=> stays =>), no attribute
    references, and an escaped | does not end the cell. `+...+` cannot hold a +, nor begin or end
    with a space, so such text goes through pass:c[...], where only ] needs escaping."""
    text = text.replace("|", r"\|")
    if "+" not in text and text == text.strip():
        return "`+" + text + "+`"
    return "`pass:c[" + text.replace("]", r"\]") + "]`"


CELL_LINES = 12      # lines of one observed output the claims table shows


def observed_cell(text):
    """Observed output in a table cell, one line of monospace per line printed."""
    lines = printable(text).strip("\n").split("\n")
    cut = len(lines) > CELL_LINES
    shown = [mono(line) if line.strip() else "{empty}" for line in lines[:CELL_LINES]]
    return " +\n".join(shown + (["(and more)"] if cut else []))


def speaker(case):
    """Who prints the solution's output, in the sentence before it."""
    if "program" in case:
        return "the program"
    return f"`{case['run'].split()[0]}`"


def fixture_files(spec):
    """Every file a recipe's run needs, in order: the recipe's fixtures, then the solution case's own."""
    files = dict(spec.get("fixtures") or {})
    files.update(solution_case(spec).get("fixtures") or {})
    return files


def sh_quote(text):
    return "'" + text.replace("'", "'\\''") + "'"


def fixture_lines_sh(files, shown=()):
    """Shell lines that make the recipe's files, so nothing a command uses appears unannounced:
    mkdir for the folders (a .keep placeholder is only its folder), printf for a one-line file, a
    quoted heredoc for a longer one. A file in `shown` (the prose includes it in full) is named,
    not repeated."""
    folders, lines = [], []
    for path in files:
        parent = path.rsplit("/", 1)[0] if "/" in path else ""
        if parent and parent not in folders:
            folders.append(parent)
    if folders:
        lines.append("mkdir -p " + " ".join(shlex.quote(f) for f in folders))
    for path, content in files.items():
        if path.endswith("/.keep") or path == ".keep":
            continue
        target = shlex.quote(path)
        if path in shown:
            lines.append(f"# save {path}, shown in this recipe, here")
        elif content == "":
            lines.append(f": > {target}")
        elif content.endswith("\r\n") and "\r" not in content.replace("\r\n", ""):
            # Every line ends CRLF (mail): the lines as they read, and awk adds each CR as it writes.
            body = content[:-2].split("\r\n")
            end = "EOF"
            while end in body:
                end += "_"
            lines += [f"awk '{{printf \"%s\\r\\n\", $0}}' > {target} <<'{end}'"] + body + [end]
        elif any(ch == "\r" or (ord(ch) < 32 and ch not in "\n\t") for ch in content):
            # Another mix of line ends, or bytes a shell string cannot hold (STOMP's NUL): printf's
            # own escapes say each one, in octal.
            fmt = "".join("\\\\" if ch == "\\" else "%%" if ch == "%" else "\\n" if ch == "\n"
                          else f"\\{ord(ch):03o}" if ord(ch) < 32 and ch != "\t" else ch for ch in content)
            lines.append(f"printf {sh_quote(fmt)} > {target}")
        elif not content.endswith("\n"):
            lines.append(f"printf '%s' {sh_quote(content)} > {target}")
        elif content.count("\n") == 1:
            lines.append(f"printf '%s\\n' {sh_quote(content[:-1])} > {target}")
        else:
            body = content[:-1].split("\n")
            end = "EOF"
            while end in body:
                end += "_"
            lines += [f"cat > {target} <<'{end}'"] + body + [end]
    return lines


def ps_string(text):
    """A PowerShell double-quoted string holding text exactly, line ends included, whatever the
    line endings of the .ps1 file that holds it."""
    for a, b in (("`", "``"), ("$", "`$"), ('"', '`"'), ("\r", "`r"), ("\n", "`n"), ("\t", "`t"), ("\0", "`0")):
        text = text.replace(a, b)
    text = "".join(f"$([char]{ord(ch)})" if ord(ch) < 32 else ch for ch in text)
    return f'"{text}"'


def fixture_lines_ps(files):
    """The same files for run.ps1, written byte for byte (no BOM, no CRLF) with WriteAllText."""
    lines = []
    folders = []
    for path in files:
        parent = path.rsplit("/", 1)[0] if "/" in path else ""
        if parent and parent not in folders:
            folders.append(parent)
    if folders:
        lines.append("New-Item -ItemType Directory -Force -Path " + ", ".join("'" + f.replace("'", "''") + "'" for f in folders) + " | Out-Null")
    for path, content in files.items():
        if path.endswith("/.keep") or path == ".keep":
            continue
        lines.append(f"[IO.File]::WriteAllText((Join-Path $PWD '{path.replace(chr(39), chr(39) * 2)}'), {ps_string(content)})")
    return lines


def write_recipe_files(recipe, spec):
    gen = recipe / ".generated"
    gen.mkdir(exist_ok=True)
    # The fixtures, on disk, so a reader can run run.sh from the folder as checked out.
    for rel_path, content in (spec.get("fixtures") or {}).items():
        f = recipe / rel_path
        f.parent.mkdir(parents=True, exist_ok=True)
        f.write_text(content, encoding="utf-8", newline="")   # exactly as written: no CRLF on Windows
    values = book_values(spec)
    sol = solution_case(spec)
    servers = solution_servers(spec, values)   # only those the solution talks to
    v = spec["verified"]

    # attributes.adoc: everything the prose or the renderer might want to show.
    attrs = [f":recipe-key: {spec['key']}", f":recipe-status: {v.get('status', 'draft')}",
             f":recipe-tier: {spec['tier']}", f":recipe-protocols: {', '.join(spec['protocols'])}"]
    attrs.append(f":recipe-surface: {spec['surface']}")
    if v.get("status") == "verified":
        attrs.append(f":recipe-verified: {versions_text(v)}, {v['date']}, {', '.join(v['platforms'])}")
    (gen / "attributes.adoc").write_text("// Generated by build.py from recipe.yml. Do not edit.\n"
                                         + "\n".join(attrs) + "\n", encoding="utf-8")

    # solution.adoc: the commands as the book shows them, then what they print.
    observed = v.get("observed") or {}
    sol_cmd = case_command(sol, values)
    setup = setup_commands(spec, values)
    seed = seed_commands(spec, values)
    # Every file the commands use is made in front of the reader (no file appears unannounced):
    # a file the prose already shows in full is named instead of repeated.
    files = fixture_files(spec)
    adoc = (recipe / "recipe.adoc").read_text(encoding="utf-8")
    shown = {n for n in files if f"include::{n}[" in adoc}
    cmds = fixture_lines_sh(files, shown) + setup + [s + " &" for s in servers] + seed + [sol_cmd]
    # surl prints one Listening line per listen URL on its command line, in order.
    # A listen URL is a whole argument; a URL inside an option's value (--fault "...;listener=...") is not.
    listening = [line for cmd in servers for line in listen_lines(shlex.split(cmd))]
    printed = listening + expected_lines(sol, observed.get(sol["id"]))
    status_note = ""
    if v.get("status") == "verified":
        status_note = (f"\n[.verified]\n_Verified against {versions_text(v)} on "
                       f"{', '.join(v['platforms'])}, {v['date']}._\n")
    elif v.get("status") == "partial":
        status_note = (f"\nNOTE: Every claim passed against {versions_text(v)}, {v['date']}, but this recipe is not "
                       f"counted as verified: it {' and '.join(v['partial'])}.\n")
    elif v.get("status") == "broken":
        status_note = (f"\nWARNING: This recipe failed verification against {versions_text(v)} on "
                       f"{', '.join(v['platforms'])}, {v['date']}; do not rely on it until it is fixed.\n")
    else:
        status_note = ("\nNOTE: Draft: this build has no verify result for the recipe as it stands. "
                       "It is new, or changed since the last verify run against the pinned releases.\n")
    program = source_block(recipe, sol["program"]) + "\n" if "program" in sol else ""
    who = "a second `surl`" if speaker(sol) == "`surl`" else speaker(sol)
    quiet = not any(expected_lines(sol))
    if servers:
        said = (f"`surl` prints that it is listening; {who} prints nothing and exits {sol['expect'].get('exit', 0)}:"
                if quiet else f"`surl` prints that it is listening, then {who} prints what it got:")
    else:
        said = (f"{who[0].upper()}{who[1:]} prints nothing and exits {sol['expect'].get('exit', 0)}." if quiet
                else f"{who[0].upper()}{who[1:]} prints:")
    (gen / "solution.adoc").write_text(
        "// Generated by build.py from recipe.yml. Do not edit.\n" + program + shell_block(cmds)
        + f"\n{said}\n\n" + (shell_block(printed, "text") if printed else "") + status_note, encoding="utf-8")

    # claims.adoc: every non-solution case, as a checked claim with its command and result.
    rows = []
    for c in spec["cases"]:
        if c is sol:
            continue
        mark = {"pass": "✔", "fail": "✘", "skipped": "–"}.get((v.get("cases") or {}).get(c["id"]), "·")
        result = f"exit {c['expect'].get('exit', 0)}"
        if c["id"] in observed:
            result += ", printed:" + (" +\n" + observed_cell(observed[c["id"]]) if observed[c["id"]].strip() else " nothing")
        elif "stdout-matches" in c["expect"]:
            result += ", prints text matching the pattern " + mono(c["expect"]["stdout-matches"])
        elif any(expected_lines(c)):
            result += ", prints " + mono(" ".join(expected_lines(c)))
        elif c["expect"].get("stdout") == "":
            result += ", prints nothing"
        command = mono(case_command(c, values))
        if c.get("platforms"):
            names = {"windows": "Windows", "linux": "Linux", "macos": "macOS"}
            command = command + " (" + " and ".join(names[p] for p in c["platforms"]) + " only)"
        if c.get("restart"):
            command = "after restarting " + ", ".join(f"`{n}`" for n in c["restart"]) + ": " + command
        rows.append(f"| {mark} | {str(c['claim']).replace('|', chr(92) + '|')} | {command} | {result}")
    claims = ("// Generated by build.py from recipe.yml. Do not edit.\n"
              ".Checked claims\n[cols=\"1,6,6,3\",options=\"header\"]\n|===\n| | Claim | Command | Result\n"
              + "\n".join(rows) + "\n|===\n") if rows else "// No checked claims beyond the solution.\n"
    if any(c["id"] in observed for c in spec["cases"] if c is not sol):
        claims += ("\n\"Printed\" is the output seen in the last verify run, with its ports and folder written as this "
                   "book writes them. Dates, identifiers and timings differ from run to run; the test checks the part "
                   "that does not, with the pattern in the recipe{apos}s `recipe.yml`.\n")
    # The servers the claims use that the Solution has not shown (a default server beside a
    # loosened one, for instance), so a reader can run every claim as printed.
    others = [s for s in server_commands(spec, values) if s not in servers]
    if others and rows:
        claims += "\nThe claims also use these servers, started the same way:\n\n" + shell_block([s + " &" for s in others])
    # The source of every program a claim runs that the Solution has not already shown.
    for prog in programs(spec):
        if prog != sol.get("program"):
            claims += "\n" + source_block(recipe, prog)
    (gen / "claims.adoc").write_text(claims, encoding="utf-8")

    # run.sh and run.ps1: the solution, for a reader to run.
    head = f"# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.\n# Generated by build.py from recipe.yml for recipe {spec['key']}. Do not edit.\n"
    # Run as a file, each script works in its own folder. Pasted into a shell, it has no folder: then it
    # stays where the reader is. Without the test, PowerShell 7 went to the home folder and wrote there.
    sh = ["#!/usr/bin/env sh", head.rstrip(), "set -e", 'case "$0" in *run.sh) cd "$(dirname "$0")" ;; esac'] + fixture_lines_sh(files) + setup
    for s in servers:
        sh.append(s + " &")
    # A solution that is meant to fail must not end the script before the server is stopped.
    fails = "expect" in sol and sol["expect"].get("exit", 0) != 0
    sh += (["sleep 1"] if servers else []) + seed + [sol_cmd + (" || true" if fails else "")] + (["kill $(jobs -p)"] if servers else [])
    (recipe / "run.sh").write_text("\n".join(sh) + "\n", encoding="utf-8")
    (recipe / "run.sh").chmod(0o755)
    # Setup lines run through cmd, so a redirect writes bytes, not Windows PowerShell 5.1's UTF-16.
    ps_values = {**values, "null": "NUL", "dir": PS_DIR}
    # {{dir}} (ADR-0025): the script's folder as a file:// URL path, computed where the script runs.
    uses_dir = "{{dir}}" in (recipe / "recipe.yml").read_text(encoding="utf-8")
    ps_dir = ["$surlyDir = '/' + ((Get-Location).Path.Replace([char]92, [char]47).Replace(' ', '%20'))"] if uses_dir else []
    ps = [head.rstrip(), "if ($PSScriptRoot) { Set-Location $PSScriptRoot }"] + ps_dir + fixture_lines_ps(files) + [
        "cmd /c '" + c.replace("'", "''") + "'" for c in setup_commands(spec, ps_values)]
    for i, s in enumerate(servers):
        exe, *args = s.replace("{{null}}", "NUL").split()
        ps.append(f"$server{i} = Start-Process {exe} -ArgumentList {', '.join(repr(a) for a in args)} -PassThru -NoNewWindow")
    ps_cmd = case_command(sol, ps_values)
    if ps_cmd.startswith("curl "):
        ps_cmd = "curl.exe " + ps_cmd[len("curl "):]
    ps += [c.replace("curl ", "curl.exe ", 1) if c.startswith("curl ") else c
           for c in seed_commands(spec, ps_values)] if not servers else []
    if servers:
        ps.append("Start-Sleep 1")
        ps += [c.replace("curl ", "curl.exe ", 1) if c.startswith("curl ") else c
               for c in seed_commands(spec, ps_values)]
        chains = sorted({chain for s in servers if (chain := served_chain(spec, s))})
        if chains:
            ps += PS_REMOVE_INTERMEDIATES
        ps.append("try { " + ps_cmd + " } finally { "
                  + "; ".join([f"Stop-Process $server{i} -PassThru | Wait-Process" if chains else f"Stop-Process $server{i}"
                               for i in range(len(servers))]
                              + [f"Remove-Intermediates '{chain}'" for chain in chains]) + " }")
    else:
        ps.append(ps_cmd)
    (recipe / "run.ps1").write_text("\n".join(ps) + "\n", encoding="utf-8")
    if spec["surface"] == "mcp":
        # mcp.json: the two hosts, for a reader's own MCP client; run.sh runs the C# agent.
        (recipe / "mcp.json").write_text(mcp_config(spec), encoding="utf-8")


def problem_sentence(recipe):
    text = (recipe / "recipe.adoc").read_text(encoding="utf-8")
    m = re.search(r"==== Problem\s+(.+?)\n\n", text, re.S)
    return without_asciidoc_marks(" ".join(m.group(1).split())) if m else ""


def run(cmd):
    # Resolve the program through PATH and PATHEXT: npm installs asciidoctor as a .cmd on
    # Windows, which a bare name does not reach.
    exe = shutil.which(cmd[0])
    if not exe:
        sys.exit(f"{cmd[0]} not found on PATH (npm install -g asciidoctor)")
    r = subprocess.run([exe] + cmd[1:], capture_output=True, text=True)
    if r.returncode:
        sys.exit(r.stderr or r.stdout)
    if r.stderr.strip():
        print(r.stderr.strip(), file=sys.stderr)


def feature_options(protocol):
    """The options of a curl feature with no URL scheme (ADR-0023), as protocols.yml lists them."""
    options = protocol.get("options") or []
    if not options:
        return "no options of its own"
    return ("option " if len(options) == 1 else "options ") + ", ".join(f"`{o}`" for o in options)


def protocols_appendix(by_proto):
    """The Protocols: every protocol the recipes use, numbered, with its URL schemes, the standard
    that defines it, a summary, its sources and how many recipes use it (references/protocols.yml)."""
    data = protocol_rows(by_proto)
    wire, features = protocols_and_features(data)
    cell = lambda t: str(t).replace("|", "\\|")
    rows = [f"| {p['number']} | <<{p['id']},{cell(p['name'])}>> +\n{', '.join(f'`{s}`' for s in p['schemes'])} | "
            f"{cell(p['standard'])} | {cell(p['summary'])} | {', '.join(f'<<{c}>>' for c in p['cites'])} | {len(p['recipes'])}"
            for p in data]
    sections = []
    for p in data:
        sections.append(
            f"\n[[{p['id']}]]\n=== {p['number']}. {p['name']}\n\n"
            f"{p['summary']}\n\n"
            + (f"Curl feature:: `{p['schemes'][0]}`, with no URL scheme; {feature_options(p)}\n" if "options" in p
               else f"URL schemes:: {', '.join(f'`{s}`' for s in p['schemes'])}\n")
            + f"Standard:: {p['standard']}\n"
            f"Sources:: {', '.join(f'<<{c}>>' for c in p['cites'])}\n\n"
            f".The {len(p['recipes'])} recipe{'s' if len(p['recipes']) != 1 else ''} that use it\n"
            + "".join(f"* <<{k}>>\n" for k in p["recipes"]))
    return ("[appendix]\n== The Protocols\n\n"
            f"The {len(wire)} protocols the recipes use, with the URL schemes `surl` and `curl` give each, the standard that "
            f"defines it, and its sources in the bibliography; then, numbered on from them, {len(features)} curl features "
            "that have no URL scheme of their own, such as `graphql` or download checksums, each listed by its name and "
            "options. Each entry has a section of its own below, with the "
            "recipes that use it.\n\n"
            "[cols=\"1,4,4,6,3,1\",options=\"header\"]\n|===\n| No. | Protocol | Standard | Summary | Sources | Recipes\n"
            + "\n".join(rows) + "\n|===\n"
            # Each section carries the protocol's own number, as the table does, so AsciiDoc's
            # appendix numbering (A.1, A.2) is off for them and back on after.
            + "\n:sectnums!:\n" + "".join(sections) + "\n:sectnums:\n")


SCORE_WEIGHTS = {"use": 0.4, "stand-in": 0.3, "open": 0.15, "ease": 0.15}
CANDIDATE_STATUSES = ("in work", "candidate", "rejected")     # in the order they are listed


def candidate_rows():
    """references/candidate-protocols.yml (ADR-0024), each with its score and anchor id: those in
    work, then the candidates ranked by score, highest first, then the rejected ones, also by score. Ties go by name."""
    data = yaml.safe_load((BOOK / "references" / "candidate-protocols.yml").read_text(encoding="utf-8"))["candidates"]
    rows = []
    for c in data:
        if set(c["scores"]) != set(SCORE_WEIGHTS) or c["status"] not in CANDIDATE_STATUSES:
            sys.exit(f"candidate-protocols.yml: {c['name']} needs scores {sorted(SCORE_WEIGHTS)} "
                     f"and a status from {', '.join(CANDIDATE_STATUSES)}")
        score = round(sum(c["scores"][k] * w for k, w in SCORE_WEIGHTS.items()), 2)
        slug = re.sub(r"[^a-z0-9]+", "-", c["name"].lower()).strip("-")
        rows.append({**c, "score": score, "id": "candidate-" + slug})
    rows.sort(key=lambda c: (CANDIDATE_STATUSES.index(c["status"]), -c["score"], c["name"].lower()))
    rank = 0
    for c in rows:
        if c["status"] == "candidate":
            rank += 1
            c["rank"] = rank
    return rows


def candidates_appendix():
    """Protocols to Come: the protocols and oddities Surl and Curl might add, ranked (ADR-0024)."""
    rows = candidate_rows()
    chosen = [c for c in rows if c["status"] == "candidate"]
    rejected = [c for c in rows if c["status"] == "rejected"]
    in_work = [c for c in rows if c["status"] == "in work"]
    cell = lambda t: str(t).replace("|", "\\|")
    schemes = lambda c: ", ".join(f"`{s}`" for s in c["schemes"]) or "none of its own"
    serves = {"surl": "Surl (a stand-in server)", "curl": "Curl (a client)", "both": "Surl and Curl"}
    table = lambda items, first: "\n".join(
        f"| {first(c)} | <<{c['id']},{cell(c['name'])}>> | {schemes(c)} | {c['kind']} | {c['for']} | {c['score']:.2f}"
        for c in items)

    def section(c, heading):
        s = c["scores"]
        return (f"\n[[{c['id']}]]\n=== {heading}\n\n"
                f"What it is:: {c['what']}\n"
                f"{'Why it was rejected' if c['status'] == 'rejected' else 'Why it was chosen'}:: {c['why'].removeprefix('Rejected. ')}\n"
                f"URL schemes:: {schemes(c)}\n"
                f"Standard:: {c['standard']}\n"
                f"For:: {serves[c['for']]}; {c['kind']}\n"
                f"Score:: {c['score']:.2f} (use {s['use']}, stand-in {s['stand-in']}, open {s['open']}, ease {s['ease']})\n"
                f"Researched:: {c['researched']}\n")

    header = "[cols=\"1,6,4,2,2,1\",options=\"header\"]\n|===\n| {} | Protocol | Schemes | Kind | For | Score\n"
    being_built = ""
    if in_work:
        being_built = ("=== In work\n\nChosen to be built next in Surl and Curl, from one shared specification.\n\n"
                       + header.format("No.") + table(in_work, lambda c: in_work.index(c) + 1) + "\n|===\n"
                       + "".join(section(c, f"In work: {c['name']}").replace("\n=== ", "\n==== ") for c in in_work)
                       + "\n=== Candidates\n\n")
    return ("[appendix]\n== Protocols to Come\n\n"
            "Protocols and oddities that Surl, Curl and this book do not have yet: a list to pick from when adding "
            "new ones. An oddity is a feature, format or way of working rather than a plain new protocol. "
            "The list grows with each round of research, and an entry leaves it when Surl or Curl adopts it, "
            "for The Protocols appendix and recipes of its own.\n\n"
            "Each entry is scored from 1 to 10 on four questions, and ranked by their weighted sum: "
            "how many people use it (use, 40%); how much a test wants a stand-in server for it (stand-in, 30%); "
            "how open and stable its standard is (open, 15%); and how little work it is to build (ease, 15%). "
            f"{len(chosen)} candidates are ranked below, from the most appropriate to the least, "
            f"then {len(rejected)} rejected entries with the reason, so that later rounds do not propose them again.\n\n"
            + being_built + header.format("Rank") + table(chosen, lambda c: c["rank"]) + "\n|===\n"
            + "\n:sectnums!:\n"
            + "".join(section(c, f"{c['rank']}. {c['name']}") for c in chosen)
            + "\n=== Rejected\n\n" + header.format("No.")
            + table(rejected, lambda c: rejected.index(c) + 1) + "\n|===\n"
            + "".join(section(c, f"Rejected: {c['name']}") for c in rejected)
            + "\n:sectnums:\n")


def protocol_rows(by_proto):
    """references/protocols.yml, numbered, each with its anchor id and the recipes of all its schemes,
    in book order. build.py's appendix and site.py's contents both read it from here."""
    data = yaml.safe_load((BOOK / "references" / "protocols.yml").read_text(encoding="utf-8"))["protocols"]
    rows = []
    for n, p in enumerate(data, 1):
        keys = []
        for s in p["schemes"]:
            keys += [k for k in by_proto.get(s, []) if k not in keys]
        rows.append({**p, "number": n, "id": "protocol-" + p["schemes"][0].replace("+", "-"), "recipes": keys})
    return rows


def version_attributes():
    """AsciiDoc attributes for the versions a reader installs (ADR-0010), so the preface's install
    commands follow every re-pin: {surly-curl-version} and the like from packages.yml, one per
    package pinned at a version, and {surl-release} (the GitHub release tag) from pins.yml."""
    here = Path(__file__).resolve().parent
    pins = yaml.safe_load((here / "packages.yml").read_text(encoding="utf-8")) or {}
    lines = [f":{name.lower().replace('.', '-')}-version: {v}" for name, v in pins.items() if v not in (None, "*")]
    release = re.search(r"^surl:\s*[0-9a-f]{40}\s*#\s*Surl\s+(v[0-9][^\s,]*)", (here / "pins.yml").read_text(encoding="utf-8"), re.M)
    if release:
        lines.append(f":surl-release: {release.group(1)}")
    return "".join(line + "\n" for line in lines)


def foreword_attribute():
    """:has-foreword: once the author has written one, so that book.adoc shows no empty heading."""
    text = (BOOK / "front-matter" / "foreword.adoc").read_text(encoding="utf-8")
    written = [l for l in text.splitlines() if l.strip() and not l.startswith(("//", "[", "="))]
    return ":has-foreword:\n" if written else ""


def main():
    import argparse
    ap = argparse.ArgumentParser(description="Build the book.")
    ap.add_argument("--only", action="append", metavar="KEY",
                    help="render only this recipe's page, and not the whole book (repeat for several)")
    only = set(ap.parse_args().only or [])
    if only - {spec["key"] for _, _, _, spec in recipes(only)}:
        sys.exit(f"--only: no recipe named {', '.join(sorted(only - {s['key'] for _, _, _, s in recipes(only)}))}")
    GEN.mkdir(exist_ok=True)
    (OUT / "recipes").mkdir(parents=True, exist_ok=True)
    ident = yaml.safe_load((BOOK / "book.yml").read_text(encoding="utf-8"))
    (GEN / "identity.adoc").write_text(
        f"= {ident['title']}: {ident['subtitle']}\n{ident['author']}\n"
        f":publisher: {ident['publisher']}\n:edition: {ident['edition']}\n"
        f":copyright: {ident['copyright']}\n:revnumber: {ident['edition']}\n:revdate: {ident['year']}\n"
        + version_attributes() + foreword_attribute(), encoding="utf-8")

    spine, index, by_proto = [], [], {}
    seen_part = seen_chapter = None
    # --only reads only those recipes, so a half-written recipe elsewhere cannot stop it.
    for part, chapter, recipe, spec in recipes(only or None):
        if part != seen_part:
            spine.append(f"include::../{part.relative_to(BOOK).as_posix()}/part.adoc[]\n\n")
            seen_part = part
        if chapter != seen_chapter:
            spine.append(f"include::../{chapter.relative_to(BOOK).as_posix()}/chapter.adoc[]\n\n")
            seen_chapter = chapter
        write_recipe_files(recipe, spec)
        rel = (recipe / "recipe.adoc").relative_to(BOOK).as_posix()
        spine.append(f"include::../{rel}[]\n\n")
        v = spec["verified"]
        index.append({
            "key": spec["key"], "title": spec["title"], "problem": problem_sentence(recipe),
            "protocols": spec["protocols"], "tier": spec["tier"], "surface": spec["surface"],
            "surl-options": spec.get("surl-options", []), "curl-options": spec.get("curl-options", []),
            "api-types": spec.get("api-types", []),
            "programs": [f"{recipe.relative_to(BOOK).as_posix()}/{p}" for p in programs(spec)],
            "exit-codes": spec.get("exit-codes", []), "references": spec.get("references", []),
            "claims": [without_asciidoc_marks(c["claim"]) for c in spec["cases"]],
            "status": v.get("status", "draft"), "verified": {k: v[k] for k in ("versions", "date", "platforms", "partial", "evidence") if k in v},
            "part": part.name, "chapter": chapter.name,
            "source": rel, "spec": f"{recipe.relative_to(BOOK).as_posix()}/recipe.yml",
            "run": f"{recipe.relative_to(BOOK).as_posix()}/{'mcp.json' if 'mcp' in solution_case(spec) else 'run.sh'}",
            "mcp-tools": spec.get("mcp-tools", []),
            "rendered": f"out/recipes/{spec['key']}.html"})
        for p in spec["protocols"]:
            by_proto.setdefault(p, []).append(spec["key"])
        single = GEN / f"recipe-{spec['key']}.adoc"
        single.write_text("include::identity.adoc[]\n:doctype: article\n:xrefstyle: short\n:icons: font\n"
                          ":source-highlighter: highlight.js\n:experimental:\n\n"
                          f"include::../{rel}[leveloffset=-1]\n\ninclude::../references/bibliography.adoc[]\n",
                          encoding="utf-8")
        if not only or spec["key"] in only:
            run(["asciidoctor", "-o", str(OUT / "recipes" / f"{spec['key']}.html"), str(single)])

    if only:
        # The spine, index and appendix cover the whole book; only a whole build writes them.
        print(f"rendered {', '.join(sorted(only))}; the whole book was not rendered")
        return
    (GEN / "spine.adoc").write_text("".join(spine), encoding="utf-8")
    (GEN / "index.json").write_text(json.dumps({"book": ident, "recipes": index}, indent=2), encoding="utf-8")
    (GEN / "by-protocol.adoc").write_text("// Generated. Do not edit.\n" + protocols_appendix(by_proto), encoding="utf-8")
    (GEN / "candidate-protocols.adoc").write_text("// Generated. Do not edit.\n" + candidates_appendix(), encoding="utf-8")
    run(["asciidoctor", "-o", str(OUT / "surly.html"), str(BOOK / "book.adoc")])
    print(f"{len(index)} recipe(s); book at {OUT / 'surly.html'}; index at {GEN / 'index.json'}")


if __name__ == "__main__":
    main()
