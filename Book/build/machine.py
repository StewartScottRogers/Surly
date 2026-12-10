#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""The website's path for machines (ADR-0004 items 9 and 10, ADR-0014): what an AI agent that is
given only the site's address needs to find one recipe and read it, without reading the book.

site.py calls write_machine_files() after the HTML pages. It writes, under out/site/:
  llms.txt                         the map, in the llms.txt form (https://llmstxt.org): what the book is,
                                   how to use it, and one line per chapter and per protocol
  chapters/<part>/<chapter>.md     one chapter's recipes: title, Problem, surface, protocols, status
  protocols/<scheme>.md            one protocol's recipes, with its standard
  recipes/<key>.md                 one recipe as Markdown: its metadata, then Problem, Solution,
                                   Discussion, the checked claims (claim, command, result) and the
                                   references it cites
  index.json                       the machine index, every recipe, with absolute addresses
  sitemap.xml                      every page, for crawlers (sitemaps.org)
and, through agent.py, recipes/<key>.json, index.jsonl, schema/recipe.schema.json and robots.txt.
Every link in them is an absolute address, so a file read on its own still leads somewhere.
"""
import html, json, re
from html.parser import HTMLParser

from agent import SCHEMA_PATH, build_identity, write_agent_files
from recipes import pinned_packages, version_label, versions_text
from xml.sax.saxutils import escape as xml_escape

VOID = {"br", "col", "img", "hr", "input", "meta", "link", "wbr"}
# A protocol used by more recipes than this lists its chapters, not its recipes, to keep each file small.
PROTOCOL_LIST_MAX = 60
SURFACE = {"console": "the command line", "csharp": "C#", "mcp": "an AI agent (MCP)"}
STATUS = {"verified": "verified: every claim passed against the released programs named below",
          "draft": "draft: every claim is a test, but this build has no verify result for the recipe as it stands (it is new, or changed since the last verify run)",
          "broken": "broken: at least one claim failed against the released programs; do not rely on it"}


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
        if caption and "Checked claims" in caption.text():
            return [self.claims(rows)]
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

    def claims(self, rows):
        """The checked-claims table as a numbered list: a table of code is hard to read as text."""
        # build.py's marks: pass, fail, skipped, and not run (no verify result for this build).
        mark = {"✔": "passed", "✘": "failed", "–": "skipped",
                "·": "not recorded: this build has no verify result for it"}
        items = []
        for tr in rows:
            cells = self.cells(tr)
            if len(cells) < 4 or cells[0].tag == "th":
                continue
            flag = cells[0].text().strip()
            state = mark.get(flag, flag or mark["·"])
            claim, command, result = (" ".join(" ".join(self.blocks(c)).split()) for c in cells[1:4])
            items.append(f"{len(items) + 1}. {claim}\n   - Checked by: {command}\n   - Result: {result} ({state})")
        return ("## Checked claims\n\nEach claim is a test: the command checks it, and the result is what the "
                "programs did.\n\n" + "\n".join(items))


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

    # Drop the recipe's own heading (it is the H1 below) and the References preamble.
    body = re.sub(r'<h2 id="' + re.escape(r["key"]) + r'">.*?</h2>', "", body, count=1, flags=re.S)
    refs_at = body.find('<h2 id="_references">')
    references = ""
    if refs_at >= 0:
        section = body[refs_at:]
        body = body[:body.rfind('<div class="sect1">', 0, refs_at)]
        cited = re.findall(r'<li>\s*<p><a id="([a-z0-9-]+)"></a>(.*?)</p>\s*</li>', section, flags=re.S)
        md = Markdown(link)
        references = "\n".join("- " + md.para(parse(f"<p>{t}</p>").children[0]) for _, t in cited)
    md = Markdown(link)
    text = "\n\n".join(md.blocks(parse(body)))

    v = r.get("verified") or {}
    status = r.get("status", "draft")
    facts = [f"- Key: `{r['key']}`", f"- Status: {STATUS.get(status, status)}"]
    if v.get("versions"):
        versions = versions_text(v)
        facts.append(f"- Last verified: {versions}, on {', '.join(v.get('platforms', []))}, {v.get('date', '')}")
        if v.get("evidence"):
            facts.append(f"- Verify run (the evidence): {v['evidence']}")
    facts += [f"- Written for: {SURFACE.get(r['surface'], r['surface'])}",
              f"- Protocols: {', '.join(r['protocols']) or 'none'}",
              f"- In the book: {ctx['part_title'](r)} › {ctx['chapter_title'](r)} "
              f"([chapter list]({ctx['chapter_url'](r)}))",
              f"- Web page: {urls['html'](r['key'])}",
              f"- As data (to run it): {ctx['site']}recipes/{r['key']}.json",
              f"- Source: [recipe.adoc]({urls['source'](r['source'])}); every claim's test: "
              f"[recipe.yml]({urls['source'](r['spec'])})",
              "- Licence: text CC BY-ND 4.0, example code Apache 2.0"]
    out = [f"# {r['title']}", "\n".join(facts), text]
    if references:
        out += ["## References", references]
    return "\n\n".join(out) + "\n"


def status_sentence(index):
    """The book's status in one sentence, counted from the verify results this build has (ADR-0016)."""
    total = len(index)
    count = lambda s: sum(1 for r in index if r.get("status", "draft") == s)
    verified, broken = count("verified"), count("broken")
    draft = total - verified - broken
    if not verified and not broken:
        return f"This build has no verify results, so all {total} recipes show as drafts."
    runs = [r["verified"] for r in index if r.get("status") == "verified" and r.get("verified")]
    latest = max(runs, key=lambda v: v.get("date", ""))
    recorded = latest.get("versions", {})
    port = pinned_packages().get("Surly.Curl")
    labels = [version_label("surl", recorded["surl"])] if "surl" in recorded else []
    if "curl" in recorded:  # the pinned port by its own version, then the curl release it reports
        labels.append(f"Curl {port} (the .NET port of curl {recorded['curl']})" if port else version_label("curl", recorded["curl"]))
    versions = " and ".join(labels)
    said = (f"{verified} of {total} recipes are verified: every claim passed against the pinned releases"
            + (f", {versions}," if versions else "") + f" on {', '.join(latest.get('platforms', []))}, {latest.get('date')}.")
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
           "chapter_url": chapter_url, "site": site}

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

    # One list per protocol.
    by_protocol = []
    for p in protocols:
        in_protocol = [r for r in index if set(r.get("protocols") or []) & set(p["schemes"])]
        if not in_protocol:
            continue
        slug = p["schemes"][0].replace("+", "-")
        schemes = ", ".join(f"`{s}`" for s in p["schemes"])
        lines = [f"# {p['name']}", f"> {' '.join(p['summary'].split())}",
                 f"URL schemes: {schemes}. Standard: {p['standard']}."]
        if len(in_protocol) <= PROTOCOL_LIST_MAX:
            lines += [f"{plural(len(in_protocol), 'recipe')} use it. Each link is the recipe as Markdown.",
                      "## Recipes", "\n".join(recipe_line(r, urls) for r in in_protocol)]
        else:
            # Too many to list in one small file: name the chapters that use it, each a short list.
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
        by_protocol.append(f"- [{p['name']}]({site}protocols/{slug}.md): {schemes}; {plural(len(in_protocol), 'recipe')}")

    # The map.
    total, verified = len(index), sum(1 for r in index if r.get("status") == "verified")
    build = build_identity()
    status = status_sentence(index)
    llms = [f"# {values['title']}: {values['subtitle']}",
            f"> A cookbook of network protocol recipes. Each recipe pairs a `surl` that listens with a `curl` "
            f"that talks to it, as two commands, as a C# program, or as an AI agent driving both over the Model "
            f"Context Protocol. Every claim a recipe makes is a test, and the recipe shows the command that "
            f"checks it and the result.",
            "How to use this site without reading the whole book: pick a chapter or a protocol below, read its "
            "list (a few kilobytes), then read the one recipe you need as Markdown. Each recipe's Markdown starts "
            "with its status and the program versions it was last verified against, and ends with its checked "
            "claims: each claim, the command that checks it, and the result. To filter by option, exit code, "
            "API type or MCP tool, read index.json. Every recipe's Markdown is at "
            f"{site}recipes/<key>.md and its web page at {site}recipes/<key>.html.",
            status,
            "## For agents",
            "\n".join([
                f"- `GET {site}llms.txt`: this map",
                f"- `GET {site}index.jsonl`: one JSON line per recipe (key, title, Problem, protocols, options, exit "
                f"codes, claims, status, addresses); `{site}index.json` holds the same as one array",
                f"- `GET {site}recipes/<key>.json`: one recipe as data, to run it without reading prose: fixtures, "
                f"setup, servers with their readiness condition, seed, and each case's command, timeout and expected "
                f"exit code, stdout, stderr and files; then cleanup, side effects and verification",
                f"- `GET {site}recipes/<key>.md`: the same recipe as Markdown, for reading",
                f"- `GET {site}{SCHEMA_PATH}`: the JSON Schema of recipes/<key>.json and of an index entry",
                "- Keys never change; a renamed recipe's old address forwards to the new one.",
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
                f"- [Index of every recipe]({site}index.json): JSON, one entry per recipe with key, title, Problem, "
                f"protocols, surface, options, exit codes, claims, status, and the addresses of its Markdown, web "
                f"page and source ({total} recipes; large, for a program that filters it rather than for reading "
                f"whole)",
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
             "## Optional",
             "\n".join([f"- [Contents]({site}contents.html): every recipe on one HTML page, {size(out / 'contents.html')}",
                        f"- [The whole book]({site}book.html): the book on one HTML page, {size(out / 'book.html')}",
                        f"- [Source repository]({repo}): the recipes' AsciiDoc and test specifications, and how the "
                        f"book is written (Book/AI.md)",
                        f"- [Surl]({values['surl']}) and [Curl]({values['curl']}): the two programs"])]
    (out / "llms.txt").write_text("\n\n".join(llms) + "\n", encoding="utf-8")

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
            "llms": f"{site}llms.txt", "built": values["date"], "recipes": len(public),
            "schema": f"{site}{SCHEMA_PATH}", "jsonl": f"{site}index.jsonl",
            "sourceCommit": build["sourceCommit"], "programs": build["programs"]}
    (out / "index.json").write_text(json.dumps({"book": meta, "recipes": public}, ensure_ascii=False,
                                               separators=(",", ":")), encoding="utf-8")

    # The sitemap: the HTML pages and the map; Markdown copies are linked from each page instead.
    pages = ["", "contents.html", "book.html", "llms.txt"] + [f"recipes/{r['key']}.html" for r in index]
    sitemap = ['<?xml version="1.0" encoding="UTF-8"?>',
               '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">']
    sitemap += [f"<url><loc>{xml_escape(site + p)}</loc><lastmod>{values['date']}</lastmod></url>" for p in pages]
    sitemap.append("</urlset>")
    (out / "sitemap.xml").write_text("\n".join(sitemap) + "\n", encoding="utf-8")
