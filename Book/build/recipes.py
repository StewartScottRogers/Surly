#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Shared knowledge of what a recipe is: where they live, how recipe.yml is
read, how placeholders are substituted, how a case's command is spelled, and
what the generated files are. Used by build.py, verify.py and lint.py so the
three cannot disagree.

Schema 1 cases are shell lines (run:). Schema 2 (ADR-0008) adds program:, a C#
file-based app beside recipe.yml run with `dotnet run`. An mcp recipe's cases are
programs too, on the official MCP SDK (ADR-0008 item 7, amended 2026-11-19)."""
import json, re, sys
from pathlib import Path
import yaml

BOOK = Path(__file__).resolve().parent.parent
BOOK_PORT = "8080"                      # the port the book shows; verify allocates a real one
# {{port}} and {{port2}} to {{port9}}: one free port each, shown in the book as 8080 to 8088.
PORT_NAMES = ["port"] + [f"port{i}" for i in range(2, 10)]
# {{dir}}: the absolute path of the folder a case runs in, in the form a file:// URL takes after
# "file://" (ADR-0025): file://{{dir}}/data/hello.txt. The book and run.sh show it as $PWD, run.ps1
# computes it as $surlyDir, and verify.py gives the real working folder, percent-encoded.
BOOK_DIR = "$PWD"
PS_DIR = "$surlyDir"
PLACEHOLDER = re.compile(r"\{\{([a-z0-9-]+)\}\}")
REQUIRED = ["schema", "key", "title", "protocols", "tier", "cases"]
TIERS = ["foundations", "working-servers", "secure-servers", "advanced", "new-protocols", "scenarios"]
SCHEMAS = [1, 2]
SURFACES = ["console", "csharp", "mcp"]
CASE_KINDS = ["run", "program", "mcp"]
PACKAGE_LINE = re.compile(r"^#:package\s+([A-Za-z0-9_.-]+)(?:@(\S+))?\s*$", re.M)
PROJECT_LINE = re.compile(r"^#:project\s+(\S+)", re.M)
PACKAGES_FILE = Path(__file__).resolve().parent / "packages.yml"
MCP_HOSTS = {"surl": "surl-mcp", "curl": "curl-mcp"}      # the two MCP hosts an mcp recipe's programs start


def recipes(only=None):
    """only: a set of keys; folders with other names are skipped before their recipe.yml
    is read, so a half-written recipe elsewhere cannot stop a run of these."""
    """Yield (part_dir, chapter_dir, recipe_dir, spec) in book order."""
    for part in sorted((BOOK / "parts").iterdir()):
        if not (part / "part.adoc").exists():
            continue
        for chapter in sorted((part / "chapters").iterdir()) if (part / "chapters").is_dir() else []:
            if not (chapter / "chapter.adoc").exists():
                continue
            for recipe in sorted((chapter / "recipes").iterdir()):
                if (recipe / "recipe.yml").exists() and (not only or recipe.name in only):
                    yield part, chapter, recipe, load_spec(recipe)


def load_spec(recipe_dir):
    spec = yaml.safe_load((recipe_dir / "recipe.yml").read_text(encoding="utf-8"))
    missing = [k for k in REQUIRED if k not in spec]
    if missing:
        sys.exit(f"{recipe_dir / 'recipe.yml'}: missing {missing}")
    if spec["key"] != recipe_dir.name:
        sys.exit(f"{recipe_dir / 'recipe.yml'}: key '{spec['key']}' must equal the folder name '{recipe_dir.name}'")
    where = recipe_dir / "recipe.yml"
    if spec["schema"] not in SCHEMAS:
        sys.exit(f"{where}: schema must be one of {SCHEMAS}")
    if spec["tier"] not in TIERS:
        sys.exit(f"{where}: tier must be one of {TIERS}")
    spec.setdefault("surface", "console")
    if spec["surface"] not in SURFACES:
        sys.exit(f"{where}: surface must be one of {SURFACES}")
    if spec["surface"] != "console" and spec["schema"] < 2:
        sys.exit(f"{where}: surface {spec['surface']} needs schema: 2")
    solutions = [c for c in spec["cases"] if c.get("role") == "solution"]
    if len(solutions) != 1:
        sys.exit(f"{where}: exactly one case must have role: solution")
    for c in spec["cases"]:
        for k in ("id", "claim"):
            if k not in c:
                sys.exit(f"{where}: case {c.get('id', '?')} lacks '{k}'")
        kinds = [k for k in CASE_KINDS if k in c]
        if len(kinds) != 1:
            sys.exit(f"{where}: case {c['id']} must have exactly one of {CASE_KINDS}, has {kinds or 'none'}")
        if kinds[0] != "run" and spec["schema"] < 2:
            sys.exit(f"{where}: case {c['id']} uses {kinds[0]}:, which needs schema: 2")
        if kinds[0] == "mcp":
            sys.exit(f"{where}: case {c['id']}: the mcp: call list is retired (ADR-0008 item 7, amended "
                     "2026-11-19); write the case as a C# program: on the MCP SDK")
        if "expect" not in c:
            sys.exit(f"{where}: case {c['id']} lacks 'expect'")
        if kinds[0] == "program":
            program = c["program"]
            if not isinstance(program, str) or not program.endswith(".cs") or Path(program).is_absolute() or ".." in Path(program).parts:
                sys.exit(f"{where}: case {c['id']}: program must be a .cs file inside the recipe folder")
            if not (recipe_dir / program).is_file():
                sys.exit(f"{where}: case {c['id']}: program {program} does not exist")
            if not isinstance(c.get("args", []), list):
                sys.exit(f"{where}: case {c['id']}: args must be a list")
    for field in ("setup", "seed"):
        lines = spec.get(field) or []
        if not isinstance(lines, list) or not all(isinstance(c, str) for c in lines):
            sys.exit(f"{where}: {field} must be a list of command lines")
        if lines and spec["schema"] < 2:
            sys.exit(f"{where}: {field} needs schema: 2")
    for name, server in (spec.get("servers") or {}).items():
        check_platforms(server, f"{where}: server {name}")
    for c in spec["cases"]:
        check_platforms(c, f"{where}: case {c['id']}")
        if "restart" in c:
            names = c["restart"] if isinstance(c["restart"], list) else [c["restart"]]
            unknown = [n for n in names if n not in (spec.get("servers") or {})]
            if unknown or spec["schema"] < 2:
                sys.exit(f"{where}: case {c['id']}: restart names a server under servers: (schema 2); not {unknown}")
            c["restart"] = names
    spec["verified"] = load_verified(recipe_dir)
    return spec


def check_platforms(entry, where):
    """Stop unless platforms:, when a server or a case has it, lists only known platforms."""
    if "platforms" not in entry:
        return
    named = entry["platforms"]
    bad = [p for p in named if p not in ("windows", "linux", "macos")] if isinstance(named, list) else [named]
    if bad or not named:
        sys.exit(f"{where}: platforms is a list of windows, linux, macos; not {bad}")


def load_verified(recipe_dir):
    p = recipe_dir / "verified.yml"
    return yaml.safe_load(p.read_text(encoding="utf-8")) if p.exists() else {"status": "draft"}


def substitute(text, values):
    """Replace {{name}} placeholders; %{http_code} and other single braces are untouched."""
    def one(m):
        name = m.group(1)
        if name not in values:
            sys.exit(f"unknown placeholder {{{{{name}}}}} in: {text}")
        return str(values[name])
    return PLACEHOLDER.sub(one, text)


def book_values(spec=None):
    """Placeholder values as the book shows them (POSIX form)."""
    values = {name: str(int(BOOK_PORT) + i) for i, name in enumerate(PORT_NAMES)}
    values["null"] = "/dev/null"
    values["dir"] = BOOK_DIR
    return values


def dir_url_path(folder):
    """A folder as the path part of a file:// URL: absolute, forward slashes, a leading slash
    before a Windows drive (/C:/Users/...), and spaces and other reserved characters percent-encoded."""
    from urllib.parse import quote
    path = Path(folder).resolve().as_posix()
    return quote(path if path.startswith("/") else "/" + path, safe="/:")


def windows_values(ports, root=None):
    """ports: {placeholder name: free port number}, one for each of PORT_NAMES; root: the case's folder."""
    return {**ports, "null": "NUL", **({"dir": dir_url_path(root)} if root else {})}


def posix_values(ports, root=None):
    return {**ports, "null": "/dev/null", **({"dir": dir_url_path(root)} if root else {})}


def listening_ports(command):
    """The port placeholders a server command listens on: a stand-in's first, and each of surl's
    URL arguments that names nothing after the port (a URL with a path points at another server)."""
    if command.startswith("python3 "):
        return set(re.findall(r"\{\{(port\d*)\}\}", command)[:1])
    return set(re.findall(r"(?<![\"=])\b[a-z0-9+.-]+://[^ /\"]*:\{\{(port\d*)\}\}/?(?= |$)", command))


def solution_servers(spec, values):
    """The server commands the solution needs: those sharing a port placeholder with the
    solution's command, and those they in turn pass requests to; or every server when the
    solution names no port (a program, MCP)."""
    sol = solution_case(spec)
    text = sol.get("run", "") + " " + " ".join(map(str, sol.get("args", [])))
    ports = lambda t: {n for n in PORT_NAMES if "{{" + n + "}}" in t}
    used = ports(text)
    commands = [s["command"] for s in (spec.get("servers") or {}).values()]
    chosen = {c for c in commands if not used or ports(c) & used}
    while True:
        needed = {p for c in chosen for p in ports(c) - listening_ports(c)}
        more = {c for c in commands if c not in chosen and listening_ports(c) & needed}
        if not more:
            break
        chosen |= more
    return [substitute(c, values) for c in commands if c in chosen]


def setup_commands(spec, values):
    """The preparation commands (certificates, keys) run before any server starts."""
    return [substitute(c, values) for c in spec.get("setup") or []]


def served_chain(spec, command):
    """The file a surl command serves a certificate chain from (--cert), or None. On Windows, .NET puts the chain's
    intermediates into the user's CA store, and surl takes them out only when it is asked to stop: whoever stops it by
    force (run.ps1, verify.py) must take them out. Only a recipe whose setup makes an intermediate serves such a chain."""
    makes_intermediate = "intermediate" in str(spec.get("setup") or "").lower()
    found = re.search(r"--cert (\S+)", command)
    return found.group(1) if makes_intermediate and found else None


def seed_commands(spec, values):
    """The commands that put things into the running servers before the first case."""
    return [substitute(c, values) for c in spec.get("seed") or []]


def server_commands(spec, values):
    return [substitute(s["command"], values) for s in (spec.get("servers") or {}).values()]


def solution_case(spec):
    return next(c for c in spec["cases"] if c.get("role") == "solution")


def quote(arg):
    """Quote one argument for display and for both shells, only when it needs it."""
    return arg if re.fullmatch(r"[A-Za-z0-9_@%+=:,./{}-]+", arg) else '"' + arg.replace('"', '\\"') + '"'


def mcp_hosts(spec):
    """The MCP hosts a recipe uses: both, for an mcp recipe, whose C# programs start them by
    name (surl-mcp, curl-mcp) from PATH."""
    return sorted(MCP_HOSTS.values()) if spec.get("surface") == "mcp" else []


CALL_TOOL = re.compile(r'CallToolAsync' + r'\(\s*"([a-z_]+)"')


def mcp_tools_used(spec, recipe_dir=None):
    """The tools a recipe calls: every CallToolAsync("name", ...) in its C# programs."""
    found = []
    if recipe_dir is not None:
        for program in programs(spec):
            found += CALL_TOOL.findall((Path(recipe_dir) / program).read_text(encoding="utf-8"))
    return list(dict.fromkeys(found))


def case_command(case, values):
    """The command a case runs, as one line: the shell line, or `dotnet run` for a program."""
    if "run" in case:
        return substitute(case["run"], values)
    args = [quote(substitute(a, values)) for a in case.get("args", [])]
    return " ".join(["dotnet", "run", case["program"]] + (["--"] + args if args else []))


def programs(spec):
    """The distinct C# program files a recipe's cases run, in case order."""
    return list(dict.fromkeys(c["program"] for c in spec["cases"] if "program" in c))


def program_packages(path):
    """{package: version or None} for every #:package line in a C# file-based app."""
    return {m.group(1): m.group(2) for m in PACKAGE_LINE.finditer(Path(path).read_text(encoding="utf-8"))}


def program_projects(path):
    """Every #:project line, which the book does not allow (ADR-0008 item 5)."""
    return PROJECT_LINE.findall(Path(path).read_text(encoding="utf-8"))


def without_asciidoc_marks(text):
    """Recipe text as a reader outside AsciiDoc needs it: the sources write {apos} for an apostrophe
    (lint.py says why), and only Asciidoctor turns that back into one."""
    return text.replace("{apos}", "'")


def pinned_packages():
    """{package: version or None}: the one place package versions are pinned (ADR-0008 item 6)."""
    return yaml.safe_load(PACKAGES_FILE.read_text(encoding="utf-8")) or {}


def version_label(tool, version):
    """How one recorded tool version reads in the book. verify.py records the version a program prints
    for --version. The book verifies the .NET Curl port, a drop-in replacement that prints the curl release
    it follows ('curl 8.23.0 ...'), so a bare 'curl 8.23.0' would read as the original curl, written in C.
    verified.yml and the JSON for agents keep the raw value; only the text for readers names the port."""
    if tool == "curl":
        return f"Surly.Curl {pinned_packages()['Surly.Curl']} (the .NET port of curl {version})"
    return f"{tool} {version}"


def protocols_and_features(entries):
    """references/protocols.yml's entries, split: wire protocols with a URL scheme, and curl features
    with none (ADR-0023), which the book counts and names apart (ADR-0030)."""
    return [p for p in entries if "options" not in p], [p for p in entries if "options" in p]


def versions_text(v):
    """'surl 1.0, Curl (the .NET port of curl 8.23.0), dotnet 11.0.100, Surl.Api 0.1.0' from a verified.yml record."""
    return ", ".join(version_label(k, ver) for k, ver in (v.get("versions") or {}).items())
