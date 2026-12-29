#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""The website's path for machines (ADR-0004 items 9 and 10, ADR-0014): what an AI agent that is
given only the site's address needs to find one recipe and read it, without reading the book.

site.py calls write_machine_files() after the HTML pages. It writes, under out/site/:
  llms.txt                         the map, in the llms.txt form (https://llmstxt.org): what the book is,
                                   how to use it, and one line per chapter and per protocol
  chapters/<part>/<chapter>.md     one chapter's recipes: title, Problem, surface, protocols, status
  protocols/<scheme>.md            one protocol's recipes, with its standard
  recipes/<key>.md                 one recipe, compact, for an agent to read (ADR-0027): key: value facts,
                                   then fixtures, servers, every case (command -> expected result, claim,
                                   verify result), the C# programs, related recipes and references; no
                                   prose: the Discussion is on the HTML page, for people
  index.json                       the machine index, every recipe, with absolute addresses
  index-small.json                 the small index llms.txt offers first (agent.py, ADR-0032)
  sitemap.xml                      every page, for crawlers (sitemaps.org)
and, through agent.py, recipes/<key>.json, index.jsonl, schema/recipe.schema.json and robots.txt.
Every link in them is an absolute address, so a file read on its own still leads somewhere.
"""
import html, json, re
from html.parser import HTMLParser
from pathlib import Path

from api_reference import LIBRARIES, recipe_fact, write_markdown as write_api_markdown
from agent import SCHEMA_PATH, SMALL_INDEX_PATH, related_keys, side_effects, write_agent_files
from curl_needed import additions, curl_needed
from recipes import (BOOK, BOOK_PORT, book_values, case_command, load_spec, mcp_tools_used, pinned_packages, without_asciidoc_marks,
                     programs, substitute, version_label)
from xml.sax.saxutils import escape as xml_escape

VOID = {"br", "col", "img", "hr", "input", "meta", "link", "wbr"}
# A protocol used by more recipes than this lists its chapters, not its recipes, to keep each file small.
PROTOCOL_LIST_MAX = 60
SURFACE = {"console": "the command line", "csharp": "C#", "mcp": "an AI agent (MCP)"}


# ---- HTML to Markdown, for the HTML Asciidoctor renders ----------------------------------------

class Node:
    def __init__(self, tag, attrs=None, parent=None):
        self.tag, self.attrs, self.parent, self.children = tag, dict(attrs or {}), parent, []

    def cls(self):
        return self.attrs.get("class", "").split()

    def find(self, pred):
        for c in self.children:
            if isinstance(c, Node):
                if pred(c):
                    return c
                hit = c.find(pred)
                if hit:
                    return hit
        return None

    def text(self):
        return "".join(c if isinstance(c, str) else c.text() for c in self.children)


class Tree(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.root = self.at = Node("root")

    def handle_starttag(self, tag, attrs):
        node = Node(tag, attrs, self.at)
        self.at.children.append(node)
        if tag not in VOID:
            self.at = node

    def handle_startendtag(self, tag, attrs):
        self.at.children.append(Node(tag, attrs, self.at))

    def handle_endtag(self, tag):
        node = self.at
        while node is not self.root and node.tag != tag:
            node = node.parent
        if node is not self.root:
            self.at = node.parent

    def handle_data(self, data):
        self.at.children.append(data)


def parse(fragment):
    tree = Tree()
    tree.feed(fragment)
    tree.close()
    return tree.root


def code_span(text):
    """`text`, with a longer fence when the text holds a backtick."""
    fence = "``" if "`" in text else "`"
    pad = " " if text.startswith("`") or text.endswith("`") else ""
    return f"{fence}{pad}{text}{pad}{fence}"


class Markdown:
    """Renders the parsed tree. link(href, text) gives a Markdown link, or plain text, for an <a>."""

    HEADING = {"h1": "#", "h2": "##", "h3": "##", "h4": "###", "h5": "####", "h6": "####"}

    def __init__(self, link):
        self.link = link

    # Inline: text, code, emphasis, links.
    def inline(self, node):
        if isinstance(node, str):
            return node
        tag, inner = node.tag, lambda: "".join(self.inline(c) for c in node.children)
        if tag == "code" or tag == "kbd":
            return code_span(" ".join(node.text().split()))
        if tag == "em" or tag == "i":
            body = inner().strip()
            return f"*{body}*" if body else ""
        if tag == "strong" or tag == "b":
            body = inner().strip()
            return f"**{body}**" if body else ""
        if tag == "sup":
            return "^" + inner()
        if tag == "br":
            return "\n"
        if tag == "a":
            return self.link(node.attrs.get("href", ""), inner())
        return inner()

    def para(self, node):
        text = "".join(self.inline(c) for c in node.children)
        lines = [" ".join(l.split()) for l in text.split("\n")]
        return "  \n".join(l for l in lines if l)

    # Blocks.
    def blocks(self, node):
        out = []
        for c in node.children:
            if isinstance(c, str):
                if c.strip():
                    out.append(" ".join(c.split()))
                continue
            out += self.block(c)
        return [b for b in out if b.strip()]

    def block(self, node):
        tag, cls = node.tag, node.cls()
        if tag in self.HEADING:
            return [f"{self.HEADING[tag]} {self.para(node)}"]
        if tag == "p":
            return [self.para(node)]
        if tag in ("ul", "ol"):
            return [self.listing(node)]
        if tag == "pre":
            return [self.fenced(node)]
        if tag == "table":
            return self.table(node)
        if tag in ("colgroup", "col", "script", "style", "caption"):
            return []
        if tag == "div" and ("listingblock" in cls or "literalblock" in cls):
            title = node.find(lambda n: n.tag == "div" and "title" in n.cls())
            pre = node.find(lambda n: n.tag == "pre")
            head = [f"**{self.para(title)}**"] if title else []
            return head + ([self.fenced(pre)] if pre else [])
        if tag == "div" and "admonitionblock" in cls:
            icon = node.find(lambda n: n.tag == "i" and n.attrs.get("title"))
            label = icon.attrs["title"] if icon else (cls[1].title() if len(cls) > 1 else "Note")
            body = node.find(lambda n: n.tag == "td" and "content" in n.cls())
            text = "\n\n".join(self.blocks(body) if body else [])
            return ["\n".join("> " + l if l else ">" for l in f"**{label}:** {text}".split("\n"))]
        if tag in ("div", "details", "section", "article", "summary", "span", "dl", "dd", "dt", "li"):
            return self.blocks(node)
        return [self.para(node)]

    def fenced(self, pre):
        code = pre.find(lambda n: n.tag == "code")
        lang = (code.attrs.get("data-lang") if code else "") or ""
        text = (code or pre).text().rstrip("\n")
        fence = "```"
        while fence in text:
            fence += "`"
        return f"{fence}{lang}\n{text}\n{fence}"

    def listing(self, node, depth=0):
        lines, n = [], 0
        for li in node.children:
            if not isinstance(li, Node) or li.tag != "li":
                continue
            n += 1
            marker = f"{n}. " if node.tag == "ol" else "- "
            parts = []
            for c in li.children:
                if isinstance(c, Node) and c.tag in ("ul", "ol"):
                    parts.append(self.listing(c, depth + 1))
                elif isinstance(c, Node):
                    parts += self.block(c)
                elif c.strip():
                    parts.append(" ".join(c.split()))
            indent = " " * len(marker)
            first, rest = (parts[0] if parts else ""), parts[1:]
            item = marker + first.replace("\n", "\n" + indent)
            for p in rest:
                item += "\n" + indent + p.replace("\n", "\n" + indent)
            lines.append(item)
        return "\n".join(lines)

    def cells(self, tr):
        return [c for c in tr.children if isinstance(c, Node) and c.tag in ("td", "th")]

    def table(self, node):
        caption = node.find(lambda n: n.tag == "caption")
        rows = []

        def walk(n):
            for c in n.children:
                if isinstance(c, Node):
                    if c.tag == "tr":
                        rows.append(c)
                    elif c.tag in ("thead", "tbody", "tfoot"):
                        walk(c)
        walk(node)
        text = lambda c: " ".join(" ".join(self.blocks(c)).split()).replace("|", "\\|")
        grid = [[text(c) for c in self.cells(tr)] for tr in rows]
        if not grid:
            return []
        width = max(len(r) for r in grid)
        grid = [r + [""] * (width - len(r)) for r in grid]
        out = ["| " + " | ".join(grid[0]) + " |", "|" + "---|" * width]
        out += ["| " + " | ".join(r) + " |" for r in grid[1:]]
        head = [f"*{self.para(caption)}*"] if caption else []
        return head + ["\n".join(out)]


# ---- The files ---------------------------------------------------------------------------------

def site_urls(site_url, repo):
    return {"html": lambda k: f"{site_url}recipes/{k}.html", "md": lambda k: f"{site_url}recipes/{k}.md",
            "source": lambda p: f"{repo}/blob/master/Book/{p}"}


def recipe_markdown(r, body, ctx):
    """One recipe as Markdown: a header of facts, then the recipe's own text."""
    urls, keys = ctx["urls"], ctx["keys"]

    def link(href, text):
        text = text.strip()
        if href.startswith("#"):
            target = href[1:]
            if target in keys:
                label = ctx["title_of"][target] if text.strip("[]") == target else text
                return f"[{label}]({urls['md'](target)})"
            return text                     # a citation: the References list below gives its address
        if href.startswith(("http://", "https://")):
            return f"<{href}>" if text == href else f"[{text}]({href})"
        return text

    # Only the References are taken from the rendered page: the build resolves each citation key to its
    # address there. Problem, Solution and Discussion are prose for people and stay on the HTML page.
    references = ""
    refs_at = body.find('<h2 id="_references">')
    if refs_at >= 0:
        cited = re.findall(r'<li>\s*<p><a id="([a-z0-9-]+)"></a>(.*?)</p>\s*</li>', body[refs_at:], flags=re.S)
        md = Markdown(link)
        references = "\n".join("- " + md.para(parse(f"<p>{t}</p>").children[0]) for _, t in cited)

    recipe_dir = BOOK / Path(r["spec"]).parent
    spec = load_spec(recipe_dir)
    shown = book_values(spec)
    status = r.get("status", "draft")
    v = r.get("verified") or {}
    results = (spec.get("verified") or {}).get("cases") or {} if status != "draft" else {}

    status_line = f"status: {status} ({STATUS_SHORT.get(status, status)})"
    if v.get("versions"):
        versions = ", ".join(f"{k} {ver}" for k, ver in v["versions"].items())
        status_line += f"; {versions}; {', '.join(v.get('platforms', []))}; {v.get('date', '')}"
    effects = side_effects(spec, recipe_dir)
    effect_words = [effects["networkScope"]]
    effect_words += ["opens listener"] if effects["opensListener"] else []
    effect_words += ["writes files in its folder"] if effects["writesFiles"] else []
    effect_words += ["relaxes: " + ", ".join(effects["relaxesSecurity"])] if effects["relaxesSecurity"] else []
    effect_words += ["injects faults"] if effects["injectsFaults"] else []
    effect_words += ["needs dotnet"] if effects["needsDotnet"] else []
    options = "; ".join(f"{tool} {' '.join(opts)}" for tool in ("surl", "curl")
                        if (opts := spec.get(f"{tool}-options") or []))
    if v.get("partial"):
        status_line += "; " + "; ".join(v["partial"])
    facts = [f"key: {r['key']}",
             status_line,
             f"surface: {r['surface']}",
             f"curl: {curl_needed(spec, ctx['curl_additions'])}",
             f"protocols: {', '.join(r['protocols']) or 'none'}",
             f"problem: {' '.join(r['problem'].split())}"]
    facts += [f"options: {options}"] if options else []
    facts += [f"exit-codes: {', '.join(map(str, spec.get('exit-codes') or []))}"] if spec.get("exit-codes") else []
    facts += [f"api-types: {', '.join(spec['api-types'])}"] if spec.get("api-types") else []
    facts += [recipe_fact(r, ctx["site"])]
    facts += [f"mcp-tools: {', '.join(mcp)}"] if (mcp := mcp_tools_used(spec, recipe_dir)) else []
    facts += [f"side-effects: {'; '.join(effect_words)}",
              f"ports: as shown, {BOOK_PORT} upward; any free port works (the JSON writes {{{{port}}}})"
              if "{{port" in (recipe_dir / "recipe.yml").read_text(encoding="utf-8") else "",
              f"evidence: {v['evidence']}" if v.get("evidence") else "",
              f"chapter: {ctx['part_title'](r)} > {ctx['chapter_title'](r)} {ctx['chapter_url'](r)}",
              f"prose: {urls['html'](r['key'])}",
              f"data: {ctx['site']}recipes/{r['key']}.json",
              f"spec: {urls['source'](r['spec'])}",
              "licence: text CC BY-ND 4.0; code Apache 2.0"]
    out = [f"# {r['title']}", "\n".join(f for f in facts if f)]

    fixtures = dict(spec.get("fixtures") or {})
    for c in spec["cases"]:
        fixtures.update(c.get("fixtures") or {})
    if fixtures:
        lines = []
        for path, content in fixtures.items():
            short = literal(content)
            lines.append(f"- {path}: {short}" if short else
                         f"- {path}:\n" + "\n".join("  " + l for l in fenced(str(content).rstrip(chr(10)), "").split("\n")))
        out += ["## Fixtures", "\n".join(lines)]
    for field, heading in (("setup", "## Setup"), ("seed", "## Seed (after the servers start)")):
        if spec.get(field):
            out += [heading, "\n".join(f"- `{substitute(line, shown)}`" for line in spec[field])]
    if spec.get("servers"):
        out += ["## Servers (background)", "\n".join(
            f"- {name}: `{substitute(s['command'], shown)}`"
            + (" (ready: no check)" if s.get("ready", "port") != "port" else " (ready: port open)")
            + (" (" + " and ".join(s["platforms"]) + " only)" if s.get("platforms") else "")
            for name, s in spec["servers"].items())]

    cases = []
    for n, c in enumerate(spec["cases"], 1):
        result = RESULT_WORD.get(results.get(c["id"]), "not run")
        when = []
        when += [" and ".join(c["platforms"]) + " only"] if c.get("platforms") else []
        when += ["after restarting " + ", ".join(c["restart"])] if c.get("restart") else []
        line, blocks = expectation(c["expect"])
        item = (f"{n}. {c['id']} [{result}]{' (' + '; '.join(when) + ')' if when else ''}: "
                f"`{case_command(c, shown)}` -> {line}\n   claim: {without_asciidoc_marks(' '.join(c['claim'].split()))}")
        for name, text in blocks:
            item += f"\n   {name}:\n" + "\n".join("   " + l for l in fenced(text, "").split("\n"))
        cases.append(item)
    out += ["## Cases (the first is the solution)", "\n".join(cases)]

    for program in programs(spec):
        source = (recipe_dir / program).read_text(encoding="utf-8").rstrip("\n")
        out += [f"## Program: {program}", fenced(source, "csharp")]

    related = related_keys(body, r["key"], keys)
    if related:
        out += ["## Related", "\n".join(f"- [{ctx['title_of'][k]}]({urls['md'](k)})" for k in related)]
    if references:
        out += ["## References", references]
    return "\n\n".join(out) + "\n"


# How a verify result reads in a recipe's Markdown.
RESULT_WORD = {"pass": "passed", "fail": "FAILED", "skipped": "skipped"}
STATUS_SHORT = {"verified": "every case passed", "draft": "no verify result for this build",
                "partial": "every case passed, but not yet cleanly on every platform",
                "broken": "a case failed; do not rely on it"}
LITERAL_MAX = 160


def literal(text):
    """A file's or an output's exact text as one JSON string in code, or "" when it is too long for a line."""
    text = str(text)
    if len(text) <= LITERAL_MAX and text.count("\n") <= 2:
        return code_span(json.dumps(text, ensure_ascii=False))
    return ""


def fenced(text, lang):
    fence = "```"
    while fence in text:
        fence += "`"
    return f"{fence}{lang}\n{text}\n{fence}"


def expectation(expect):
    """A case's expect block as one line (exit 0; stdout "..."; stderr contains "..."), and the
    [(name, text)] too long for that line, each shown below it as a block."""
    parts, blocks = [f"exit {expect.get('exit', 0)}"], []

    def exact(name, text):
        short = literal(text)
        if short:
            return f"{name} {short}"
        blocks.append((name, str(text).rstrip("\n")))
        return f"{name} (below)"

    if "stdout" in expect:
        parts.append(exact("stdout", expect["stdout"]))
    if "stdout-matches" in expect:
        parts.append(f"stdout matches /{expect['stdout-matches']}/")
    for field, verb in (("stderr-contains", "stderr contains"), ("stderr-matches", "stderr matches")):
        if field in expect:
            wanted = expect[field] if isinstance(expect[field], list) else [expect[field]]
            parts += [f"{verb} /{w}/" if verb.endswith("matches") else exact(verb, w) for w in wanted]
    for path, content in (expect.get("files") or {}).items():
        parts.append(exact(f"file {path} =", content))
    return "; ".join(parts), blocks


def status_sentence(index):
    """The book's status in one sentence, counted from the verify results this build has (ADR-0016)."""
    total = len(index)
    count = lambda s: sum(1 for r in index if r.get("status", "draft") == s)
    verified, partial, broken = count("verified"), count("partial"), count("broken")
    draft = total - verified - partial - broken
    if not verified and not partial and not broken:
        return f"This build has no verify results, so all {total} recipes show as drafts."
    runs = [r["verified"] for r in index if r.get("status") in ("verified", "partial", "broken") and r.get("verified")]
    latest = max(runs, key=lambda v: (len(v.get("platforms", [])), v.get("date", "")))
    recorded = latest.get("versions", {})
    port = pinned_packages().get("Surly.Curl")
    labels = [version_label("surl", recorded["surl"])] if "surl" in recorded else []
    if "curl" in recorded:  # the pinned port by its own version, then the curl release it reports
        labels.append(f"Curl {port} (the .NET port of curl {recorded['curl']})" if port else version_label("curl", recorded["curl"]))
    versions = " and ".join(labels)
    said = (f"{verified} of {total} recipes are verified: every claim passed against the pinned releases"
            + (f", {versions}," if versions else "") + f" on {', '.join(latest.get('platforms', []))}, {latest.get('date')}.")
    if partial:
        said += (f" {plural(partial, 'recipe')} passed every claim but {'is' if partial == 1 else 'are'} not counted: "
                 f"a claim needed a second try, or a platform has not run {'it' if partial == 1 else 'them'}.")
    if broken:
        said += f" {plural(broken, 'recipe')} failed: do not rely on {'it' if broken == 1 else 'them'}."
    if draft:
        said += f" {plural(draft, 'recipe')} {'is a draft' if draft == 1 else 'are drafts'}, new or changed since that run."
    return said


def plural(n, word):
    return f"{n} {word}" + ("" if n == 1 else "s")


def size(path):
    n = path.stat().st_size
    return f"about {round(n / 1e6, 1)} MB" if n >= 1e6 else f"about {round(n / 1e3)} KB"


def recipe_line(r, urls):
    tags = [SURFACE.get(r["surface"], r["surface"]), ", ".join(r["protocols"]), r.get("status", "draft")]
    problem = " ".join(r["problem"].split())
    return f"- [{r['title']}]({urls['md'](r['key'])}): {problem} *({'; '.join(t for t in tags if t)})*"


# The smallest C# recipe that serves and fetches. The getting-started page shows its verified program.
FIRST_PROGRAM_KEY = "http-serve-and-fetch-in-process"


# Curl BL-6739: on Windows the Surly.Curl .NET tool installs curl.cmd, so cmd.exe parses the arguments again.
# CMD_SHIM_SEEN_IN is the newest version seen to do it. A re-pin past it fails the build until someone installs
# the new version and either moves CMD_SHIM_SEEN_IN up or, once curl.cmd is gone, names CMD_SHIM_FIXED_IN.
CMD_SHIM_SEEN_IN = "0.4.0-preview.22"
CMD_SHIM_FIXED_IN = "0.4.0-preview.23"


def windows_curl_warning(version):
    """The Windows section of getting-started.md for the pinned Surly.Curl version."""
    if CMD_SHIM_FIXED_IN:
        return f"""## Windows: the `curl` tool

- Surly.Curl versions before {CMD_SHIM_FIXED_IN} installed a batch file, `curl.cmd`: cmd.exe parsed the arguments again, so text after `&` in a URL could run as a command. Use {CMD_SHIM_FIXED_IN} or later."""
    if version != CMD_SHIM_SEEN_IN:
        raise SystemExit(f"getting-started.md: Surly.Curl is pinned at {version}, but the Windows curl.cmd fault "
                         f"(Curl BL-6739) was last seen in {CMD_SHIM_SEEN_IN}. Install the new version with `dotnet "
                         "tool install --tool-path` on Windows, then set CMD_SHIM_SEEN_IN or CMD_SHIM_FIXED_IN "
                         "in Book/build/machine.py.")
    return f"""## Windows: do not use the installed `curl` tool with untrusted or special arguments

Affected: Surly.Curl {version}. `dotnet tool install` puts a batch file, `curl.cmd`, on PATH, and cmd.exe parses its arguments again. Called from PowerShell or from a program, even with the argument quoted there:

- text after `&` in a URL runs as a command
- `%NAME%` is replaced by the environment variable NAME
- `^` is dropped

Safe choices:

- `curl.exe` from the `curl-win-x64.zip` or `curl-win-arm64.zip` archive of https://github.com/StewartScottRogers/Curl/releases/tag/v{version}; run it by its full path, because Windows has its own `curl.exe`
- `curl-mcp` (below): arguments arrive as a list, with no command line to parse

Git Bash does not find `curl.cmd` by the name `curl`: after the install, `curl` there is still Git's own curl, with no message. Check with `curl --version`: `x86_64-w64-mingw32` in the first line is Git's curl. Windows' own `curl.exe` prints a first line like this project's, so confirm with `curl --extended-help`: only this project's `curl` accepts it."""


def mcp_host_configuration(pins):
    """The host configuration that starts curl-mcp. `dotnet dnx`, not `dnx`: on Windows dnx is a batch file,
    which a host that starts programs without a shell cannot run."""
    server = {"command": "dotnet", "args": ["dnx", f"Surly.Curl.Mcp@{pins['Surly.Curl.Mcp']}", "--yes"],
              "env": {"CURL_MCP_ROOT": "/absolute/path/to/an/existing/folder"}}
    return json.dumps({"mcpServers": {"curl": server}}, indent=2)


def getting_started_markdown(site, index):
    """getting-started.md: what to install, and a C# project that runs as it stands. The program is the
    verified recipe's own file with its #:package lines moved into the project file, so it cannot drift."""
    pins = pinned_packages()
    recipe = next(r for r in index if r["key"] == FIRST_PROGRAM_KEY)
    folder = (BOOK / recipe["source"]).parent
    source = next(folder.glob("*.cs"))
    program = "\n".join(line for line in source.read_text(encoding="utf-8").splitlines()
                        if not line.startswith(("#:package", "// Run:")))
    references = "\n".join(f'    <PackageReference Include="{name}" Version="{pins[name]}" />'
                           for name in ("Surly.Surl.Api", "Surly.Curl.Api"))
    return f"""# Getting started

requires: .NET SDK 10 or later (packages target net10.0; net10.0 and later projects can reference them)
packages: https://www.nuget.org/packages?q=Surly.&prerel=true
versions: exact, as below; without `--version`, `dotnet add package` takes the latest release, which can be newer

## Choose

| Goal | Package | Get it |
| --- | --- | --- |
| C# server in your process | Surly.Surl.Api | PackageReference, `{pins['Surly.Surl.Api']}` |
| C# client | Surly.Curl.Api | PackageReference, `{pins['Surly.Curl.Api']}` |
| C# client, libcurl-style API | Surly.Libcurl | PackageReference, `{pins['Surly.Libcurl']}` |
| `surl` command | Surly.Surl.Console | `dotnet tool install --global Surly.Surl.Console --version {pins['Surly.Surl.Console']}` |
| `curl` command | Surly.Curl | `dotnet tool install --global Surly.Curl --version {pins['Surly.Curl']}` |
| `surl-mcp` host | Surly.Surl.Mcp | `dotnet tool install --global Surly.Surl.Mcp --version {pins['Surly.Surl.Mcp']}` |
| `curl-mcp` host | Surly.Curl.Mcp | `dotnet tool install --global Surly.Curl.Mcp --version {pins['Surly.Curl.Mcp']}` |

- Run a tool once, no install: `dnx Surly.Surl.Console@{pins['Surly.Surl.Console']} --yes -- <arguments>`
- Surly.Curl's command is `curl`: it can shadow the system curl. Undo: `dotnet tool uninstall --global Surly.Curl`

{windows_curl_warning(pins['Surly.Curl'])}

## Connect an AI agent to curl-mcp

`curl-mcp` is a Model Context Protocol (MCP) server over standard input and output. The agent's host starts it; this needs no install. The file the configuration goes in, and its outer key, depend on the host.

```json
{mcp_host_configuration(pins)}
```

| Environment variable | Meaning |
| --- | --- |
| `CURL_MCP_ROOT` | Absolute path of an existing folder. Every file curl reads or writes must lie inside it; unset, every path is refused |
| `CURL_MCP_SOCKETS` | Optional. Named pipes and Unix sockets curl may connect through, separated by `;` on Windows and `:` elsewhere; a trailing `*` matches a prefix. Unset, all are refused |
| `CURL_MCP_MAX_RESPONSE_BYTES` | Optional. Most bytes of output a tool returns; default 1048576 (1 MiB) |

- `surl-mcp`, the server side: the same shape, with `Surly.Surl.Mcp@{pins['Surly.Surl.Mcp']}` and `SURL_MCP_ROOT`.

## C# project

App.csproj:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
{references}
  </ItemGroup>
</Project>
```

Program.cs:

```csharp
{program}
```

`dotnet run` -> exit 0; stdout (port varies):

```
listening on http://127.0.0.1:<port>/
200 OK
hello from surl
server stopped: Ok
```

source: {site}recipes/{FIRST_PROGRAM_KEY}.md

## From a recipe to a project

- Recipes are single files: `dotnet run <file>.cs`, SDK 10 or later, no project file.
- `#:package Name@Version` -> `<PackageReference Include="Name" Version="Version" />`; delete the `#:` line.
- API reference, every public type: {site}api/index.md
- Find a recipe by type: filter {site}index.jsonl on `api-types`, `protocols`, `surface` = `csharp`.
- Password over an unencrypted protocol: set `AllowPlaintextAuthentication = true` on the server, else the right password is refused as `LoginDenied`, the same as a wrong one.
- Uploads: set `AllowUploads = true` on the server.
"""


def start_here_table(tasks, index, urls):
    """A table of a protocol's basic recipes: one row per task, one column per surface."""
    by_key = {r["key"]: r for r in index}
    rows = ["| Task | Command line | C# | AI agent (MCP) |", "| --- | --- | --- | --- |"]
    for task, keys in tasks.items():
        cells = {by_key[k]["surface"]: f"[{by_key[k]['title']}]({urls['md'](k)})" for k in keys if k in by_key}
        rows.append(f"| {task} | " + " | ".join(cells.get(s, "-") for s in ("console", "csharp", "mcp")) + " |")
    return "\n".join(rows)


def write_machine_files(out, values, index, titles, bodies, protocols, part_numbers):
    """Write llms.txt, the chapter and protocol lists, one Markdown file per recipe, index.json and
    sitemap.xml under out (out/site). bodies: {key: the recipe's rendered HTML body}."""
    site, repo = values["site_url"], values["repo"]
    urls = site_urls(site, repo)
    keys = {r["key"] for r in index}
    part_title = lambda r: f"Part {part_numbers[r['part']]}. {titles.get(r['part'], (r['part'], ''))[0]}"
    chapter_title = lambda r: titles.get(r["chapter"], (r["chapter"], ""))[0]
    chapter_url = lambda r: f"{site}chapters/{r['part']}/{r['chapter']}.md"
    ctx = {"urls": urls, "keys": keys, "title_of": {r["key"]: r["title"] for r in index}, "part_title": part_title, "chapter_title": chapter_title,
           "chapter_url": chapter_url, "site": site, "curl_additions": additions()}

    for r in index:
        (out / "recipes" / f"{r['key']}.md").write_text(recipe_markdown(r, bodies[r["key"]], ctx), encoding="utf-8")

    # One list per chapter.
    chapters = list(dict.fromkeys((r["part"], r["chapter"]) for r in index))
    for part, chapter in chapters:
        in_chapter = [r for r in index if r["part"] == part and r["chapter"] == chapter]
        about = titles.get(chapter, (chapter, ""))[1]
        lines = [f"# {part_title(in_chapter[0])} › {chapter_title(in_chapter[0])}",
                 f"> {' '.join(about.split())}" if about.strip() else "",
                 f"{plural(len(in_chapter), 'recipe')}. Each link is the recipe as Markdown; the map of the whole book is "
                 f"{site}llms.txt.", "## Recipes", "\n".join(recipe_line(r, urls) for r in in_chapter)]
        path = out / "chapters" / part / f"{chapter}.md"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text("\n\n".join(l for l in lines if l) + "\n", encoding="utf-8")

    # One list per protocol and per curl feature.
    by_protocol, by_feature = [], []
    for p in protocols:
        in_protocol = [r for r in index if set(r.get("protocols") or []) & set(p["schemes"])]
        if not in_protocol:
            continue
        slug = p.get("slug") or p["schemes"][0].replace("+", "-")
        schemes = ", ".join(f"`{s}`" for s in p["schemes"])
        # A curl feature with no URL scheme (ADR-0023) lists its options instead.
        where = (f"Curl feature, no URL scheme: {schemes}; options: {', '.join(f'`{o}`' for o in p['options']) or 'none'}"
                 if "options" in p else f"URL schemes: {schemes}")
        lines = [f"# {p['name']}", f"> {' '.join(p['summary'].split())}",
                 f"{where}. Standard: {p['standard']}."]
        if len(in_protocol) <= PROTOCOL_LIST_MAX:
            lines += [f"{plural(len(in_protocol), 'recipe')} use it. Each link is the recipe as Markdown.",
                      "## Recipes", "\n".join(recipe_line(r, urls) for r in in_protocol)]
        else:
            # Too many to list in one small file: the basic recipes by task, then the chapters that use it.
            if p.get("start-here"):
                lines += ["## Start here", start_here_table(p["start-here"], index, urls)]
            lines += [f"{plural(len(in_protocol), 'recipe')} use it, in the chapters below. Each link is the "
                      f"chapter's list of recipes, as Markdown.", "## Chapters"]
            rows = []
            for part, chapter in chapters:
                here = [r for r in in_protocol if r["part"] == part and r["chapter"] == chapter]
                if here:
                    rows.append(f"- [{part_title(here[0])} › {chapter_title(here[0])}]({chapter_url(here[0])}): "
                                f"{plural(len(here), 'recipe')} using it")
            lines.append("\n".join(rows))
        (out / "protocols").mkdir(exist_ok=True)
        (out / "protocols" / f"{slug}.md").write_text("\n\n".join(lines) + "\n", encoding="utf-8")
        if p.get("slug"):
            # The list's address before it had a slug: kept, pointing at the new one.
            (out / "protocols" / f"{p['schemes'][0]}.md").write_text(
                f"# {p['name']}\n\nThis list is at {site}protocols/{slug}.md\n", encoding="utf-8")
        (by_feature if "options" in p else by_protocol).append(
            f"- [{p['name']}]({site}protocols/{slug}.md): {schemes}; {plural(len(in_protocol), 'recipe')}")

    # The machine index, with absolute addresses.
    public = []
    for r in index:
        e = {k: v for k, v in r.items() if k not in ("rendered", "run", "source", "spec")}
        e.update({"markdown": urls["md"](r["key"]), "html": urls["html"](r["key"]),
                  "source": urls["source"](r["source"]), "spec": urls["source"](r["spec"])})
        public.append(e)
    # Each recipe as data (recipes/<key>.json), index.jsonl, the schema and robots.txt (agent.py, ADR-0020).
    build = write_agent_files(out, site, index, public, bodies)
    meta = {"title": values["title"], "subtitle": values["subtitle"], "author": values["author"], "url": site,
            "llms": f"{site}llms.txt", "smallIndex": f"{site}{SMALL_INDEX_PATH}", "gettingStarted": f"{site}getting-started.md", "apiReference": f"{site}api/index.md", "built": values["date"], "recipes": len(public),
            "schema": f"{site}{SCHEMA_PATH}", "jsonl": f"{site}index.jsonl",
            "sourceCommit": build["sourceCommit"], "programs": build["programs"]}
    (out / "index.json").write_text(json.dumps({"book": meta, "recipes": public}, ensure_ascii=False,
                                               separators=(",", ":")), encoding="utf-8")

    # The map.
    total = len(index)
    status = status_sentence(index)
    small, full = size(out / SMALL_INDEX_PATH), size(out / "index.json")
    llms = [f"# {values['title']}: {values['subtitle']}{values['stage_in_title']}",
            f"> A cookbook of network protocol recipes. Each recipe pairs a `surl` that listens with a `curl` "
            f"that talks to it, as two commands, as a C# program, or as an AI agent driving both over the Model "
            f"Context Protocol. Every claim a recipe makes is a test, and the recipe shows the command that "
            f"checks it and the result.",
            *([values["stage_note"]] if values["stage_note"] else []),
            "How to use this site without reading the whole book: pick a chapter or a protocol below, read its "
            "list (a few kilobytes), then read the one recipe you need as Markdown. Each recipe's Markdown is compact: "
            "key: value facts (status, versions last verified, options, exit codes, side effects), then every "
            "case as command -> expected result, its claim and its verify result. The explanation for people is "
            "on the recipe's web page. To filter by option, exit code, "
            f"API type or MCP tool, read index.json; to pick by protocol, surface, status or network scope, "
            f"{SMALL_INDEX_PATH} is enough. Every recipe's Markdown is at "
            f"{site}recipes/<key>.md and its web page at {site}recipes/<key>.html.",
            status,
            "## For agents",
            "\n".join([
                f"- `GET {site}llms.txt`: this map",
                f"- `GET {site}{SMALL_INDEX_PATH}`: read this index first ({small}): key, title, protocols, "
                f"surface, status, curl and networkScope of every recipe, and once how to build each address from "
                f"the key",
                f"- `GET {site}index.jsonl`: the full index ({full}), one JSON line per recipe (key, title, Problem, "
                f"protocols, options, exit codes, claims, status, sideEffects, addresses); `{site}index.json` holds "
                f"the same as one array",
                f"- `GET {site}recipes/<key>.json`: one recipe as data, to run it without reading prose: fixtures, "
                f"setup, servers with their readiness condition, seed, and each case's command, timeout and expected "
                f"exit code, stdout, stderr and files; then cleanup, side effects and verification",
                f"- `GET {site}recipes/<key>.md`: the same recipe as compact Markdown: facts, commands, claims, results; "
                f"no prose",
                f"- `GET {site}{SCHEMA_PATH}`: the JSON Schema of recipes/<key>.json and of an index entry",
                "- Keys never change; a renamed recipe's old address forwards to the new one.",
                "- `curl: any` (in each recipe's Markdown, JSON and index entry): its curl commands use only schemes "
                "and options upstream curl also has, not that it passes there; `curl: surly` needs this project's "
                "curl or libraries. The server is surl either way.",
                "- Before running a recipe, read its `sideEffects`: every recipe listens and connects on loopback "
                "only unless `networkScope` says otherwise, writes only in its own working folder, and uses made-up "
                "test accounts; `relaxesSecurity` and `injectsFaults` say when a recipe turns a check off or makes "
                "the server misbehave on purpose. Run recipes in a sandbox or a throwaway folder.",
                "- Cite a recipe by its web page address and key, with the versions in its `verified` field.",
                f"- This build: source commit {build['sourceCommit'] or 'unknown'} of {repo}; "
                + "; ".join(f"{name} {p['release']} ({p['commit'][:10]})" for name, p in build["programs"].items())
                + ". Every recipe's JSON repeats them."]),
            "## Start here",
            "\n".join([
                f"- [Small index of every recipe]({site}{SMALL_INDEX_PATH}): JSON, {small}, {total} recipes with "
                f"key, title, protocols, surface, status, curl and network scope",
                f"- [Full index]({site}index.json): JSON, {full}, adds each recipe's Problem, options, exit codes, "
                f"claims, sideEffects and the addresses of its Markdown, web page and source; for a program that "
                f"filters it rather than for reading whole",
                f"- [Getting started]({site}getting-started.md): .NET version, packages, install commands, a C# project "
                f"file and program that run as they stand, the Windows warning for the curl tool, and the host configuration "
                f"that connects an AI agent to curl-mcp",
                f"- [API reference]({site}api/index.md): every public type of the C# libraries, one file each at "
                f"{site}api/<Package>/<Type>.md",
                f"- [The first recipe]({urls['md'](index[0]['key'])}): {index[0]['title']}",
                "- [The programs on nuget.org](https://www.nuget.org/packages?q=Surly.&prerel=true): surl and curl "
                "are the .NET tools Surly.Surl.Console and Surly.Curl; the C# libraries and the two MCP hosts are "
                "there too. Use the versions a recipe was verified with"]),
            ]
    for part in dict.fromkeys(r["part"] for r in index):
        in_part = [r for r in index if r["part"] == part]
        title, about = titles.get(part, (part, ""))
        llms.append(f"## Part {part_numbers[part]}. {title}")
        if about.strip():
            llms.append(" ".join(about.split()))
        lines = []
        for p, chapter in chapters:
            if p != part:
                continue
            in_chapter = [r for r in in_part if r["chapter"] == chapter]
            c_title, c_about = titles.get(chapter, (chapter, ""))
            note = f": {' '.join(c_about.split())}" if c_about.strip() else ""
            lines.append(f"- [{c_title}]({site}chapters/{part}/{chapter}.md) ({plural(len(in_chapter), 'recipe')}){note}")
        llms.append("\n".join(lines))
    llms += ["## By protocol", "\n".join(by_protocol),
             "## By curl feature", "Features of curl with no URL scheme of their own; some ride on a protocol above.",
             "\n".join(by_feature),
             "## Optional",
             "\n".join([f"- [Contents]({site}contents.html): every recipe on one HTML page, {size(out / 'contents.html')}",
                        f"- [The whole book]({site}book.html): the book on one HTML page, {size(out / 'book.html')}",
                        f"- [Source repository]({repo}): the recipes' AsciiDoc and test specifications, and how the "
                        f"book is written (Book/AI.md)",
                        f"- [Surl]({values['surl']}) and [Curl]({values['curl']}): the two programs"])]
    (out / "llms.txt").write_text("\n\n".join(llms) + "\n", encoding="utf-8")

    (out / "getting-started.md").write_text(getting_started_markdown(site, index), encoding="utf-8")

    write_api_markdown(out, site, index)

    # The sitemap: the HTML pages and the map; Markdown copies are linked from each page instead.
    pages = ["", "contents.html", "book.html", "llms.txt", "getting-started.md", "api/index.html"] + [f"api/{p}.html" for p in LIBRARIES] + [f"recipes/{r['key']}.html" for r in index]
    sitemap = ['<?xml version="1.0" encoding="UTF-8"?>',
               '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">']
    sitemap += [f"<url><loc>{xml_escape(site + p)}</loc><lastmod>{values['date']}</lastmod></url>" for p in pages]
    sitemap.append("</urlset>")
    (out / "sitemap.xml").write_text("\n".join(sitemap) + "\n", encoding="utf-8")
