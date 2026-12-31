#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Build the website: the cover and the whole book in one look (site/surly.css).

Reads book.yml (identity), site/template.html (the cover), site/page.html (every
book page), generated/index.json and the pages build.py rendered, and writes:
  out/site/index.html          the cover, with the book's live status and its parts
  out/site/contents.html       every part, chapter and recipe, with its Problem and status
  out/site/recipes/<key>.html  one page per recipe, with breadcrumbs and previous/next
  out/site/book.html           the whole book on one page
  dist/                        the pitch for handing out: pitch.html, pitch.pdf, pitch.md, pitch.txt, cover.png, cover.svg
                               (the still cover), cover-live.svg and the film's still behind it
Run build.py first. The cover PNG and the pitch PDF need Node with playwright; without
it they are skipped with a warning, and the site is complete without them.
"""
import base64, datetime, functools, html, json, re, shutil, subprocess, sys
from pathlib import Path
import segno
import yaml
from api_reference import recipe_types_html, write_html as write_api_pages
from recipes import BOOK, recipes, without_asciidoc_marks, protocols_and_features
from machine import status_sentence, plural, pinned_packages
from highlight import colour
from verified import rows as verification_rows

SITE, DIST, OUT = BOOK / "site", BOOK / "dist", BOOK / "out" / "site"
# Past this many recipes the whole book stops inlining every recipe and fetches each one when its
# fold is opened, so the page stays small; SURLY_LAZY_AT overrides it (to test the lazy path).
LAZY_AT = int(__import__("os").environ.get("SURLY_LAZY_AT", "300"))
REPO = "https://github.com/StewartScottRogers/Surly"
SITE_URL = "https://surly.ohreallymedia.com/"     # canonical URLs, social previews, structured data
# What the book is, for search engines: every page's keywords meta tag and its structured data.
SEO_KEYWORDS = ["executable documentation", "a protocol cookbook", "a conformance/test corpus",
                "a reference for humans", "structured knowledge for AI agents"]
# Recipes whose published key changed, old key: new key (ADR-0019). The old page forwards to the new.
RENAMED_RECIPES = {"smtp-assert-mail-in-an-xunit-fixture": "smtp-assert-mail-in-an-mstest-fixture"}
CURL = "https://github.com/StewartScottRogers/Curl"
SURL = "https://github.com/StewartScottRogers/Surl"




def unlink_examples(body):
    """Asciidoctor links every URL it finds, so an example such as ftp://127.0.0.1:8080/ or
    file:/// becomes a link to the reader's own machine. Keep the text, drop the link, for any
    scheme but http, https and mailto, and for any address on the loopback."""
    def plain(m):
        href = m.group(1)
        web = href.startswith(("http://", "https://", "mailto:")) or not re.match(r"[a-z][a-z0-9+.-]*:", href)
        local = re.match(r"[a-z][a-z0-9+.-]*://(127\.0\.0\.1|localhost|\[::1\])", href)
        return m.group(0) if web and not local else m.group(2)
    return re.sub(r'<a href="([^"]+)"[^>]*>(.*?)</a>', plain, body, flags=re.S)


@functools.cache
def planned_titles():
    """Every recipe key in editorial/plan.yml, written or not, with its title."""
    plan = yaml.safe_load((BOOK / "editorial" / "plan.yml").read_text(encoding="utf-8"))["recipes"]
    return {r["key"]: r["title"] for r in plan}


def recipes_to_come(content, keys):
    """A cross-reference to a recipe the plan has but nobody has written yet (a twin still to come, or
    a parked one) renders as a dead `[key]` link. Show the planned title, marked as to come, with no
    link; once the recipe is written its key is in `keys` and the link is made as usual."""
    titles = {key: title for key, title in planned_titles().items() if key not in keys}

    def to_come(match):
        key = match.group(1)
        if key not in titles:
            return match.group(0)
        return f'<em>{html.escape(titles[key])}</em> (to come)'
    return re.sub(r'<a href="#([a-z0-9-]+)">\[\1\]</a>', to_come, content)


def rendered_content(path):
    """The body Asciidoctor wrote for a page: everything inside <div id="content">."""
    text = path.read_text(encoding="utf-8")
    m = re.search(r'<div id="content">(.*)</div>\s*<div id="footer">', text, re.S)
    return unlink_examples(m.group(1) if m else text)


def part_and_chapter_titles():
    """{folder name: (title, description)} from each part.adoc and chapter.adoc."""
    titles = {}
    adocs = list((BOOK / "parts").glob("*/part.adoc")) + list((BOOK / "parts").glob("*/chapters/*/chapter.adoc"))
    for adoc in adocs:
        lines = [l for l in adoc.read_text(encoding="utf-8").splitlines() if l.strip() and not l.startswith("//")]
        title = re.sub(r"^=+\s*", "", lines[0]) if lines else adoc.parent.name
        titles[adoc.parent.name] = (title, without_asciidoc_marks(" ".join(lines[1:])))
    return titles


def inline(text):
    """Escape prose for HTML and turn `code` into <code>, as the book's sentences use it."""
    return re.sub(r"`([^`]+)`", r"<code>\1</code>", html.escape(text))


def cited_references_only(body):
    """A one-recipe page carries the whole bibliography; keep only the entries it cites."""
    start = body.find('id="_references"')
    if start < 0:
        return body
    cited = set(re.findall(r'href="#([a-z0-9-]+)"', body[:start]))

    def keep(m):
        anchor = re.search(r'<a id="([a-z0-9-]+)"', m.group(0))
        return m.group(0) if anchor and anchor.group(1) in cited else ""
    return body[:start] + re.sub(r"<li>.*?</li>", keep, body[start:], flags=re.S)


# The whole Gource film of the source growing (build/film.py), where the still covers' code points.
FILM_URL = "https://surly.ohreallymedia.com/surly-history.mp4"
# What build/film.py makes, copied to the site: the film, the README's loop, and the cover's panel cuts.
FILM_FILES = ["surly-history.mp4", "surly-history.webp", "surly-history-cover.mp4", "surly-history-cover.jpg"]


def nest_svg(cover, href, svg_text):
    """Put one SVG inside the cover where <image href="..."> stands. The cover is shown through <img>, and
    an SVG shown that way may not load another file, so the <image> would be left blank."""
    m = re.search(r'<image href="' + re.escape(href) + r'" x="([\d.]+)" y="([\d.]+)" width="([\d.]+)" height="([\d.]+)"/>', cover)
    if not m:
        return cover
    x, y, w, h = m.groups()
    inner = re.sub(r"^\s*<svg\b[^>]*>", "", svg_text.strip(), count=1)
    inner = re.sub(r"</svg>\s*$", "", inner)
    view_box = re.search(r'viewBox="([^"]+)"', svg_text)
    view_box = view_box.group(1) if view_box else "0 0 {} {}".format(*re.search(r'width="(\d+)" height="(\d+)"', svg_text).groups())
    return cover[:m.start()] + f'<svg x="{x}" y="{y}" width="{w}" height="{h}" viewBox="{view_box}">{inner}</svg>' + cover[m.end():]


def film_code_svg():
    """A QR code to the whole film, in the cover's ink on its sand."""
    code = segno.make(FILM_URL, error="m")
    return code.svg_inline(scale=4, dark="#1C1A17", light="#F3E6D0", border=2)


def stage_of(ident):
    """The stage book.yml gives the book ({"label", "short", and "banner" if unfinished}), or None. An unknown stage stops
    the build: a typo must not publish the book without its warning."""
    name = ident.get("stage")
    if not name:
        return None
    stages = ident.get("stages") or {}
    if name not in stages:
        sys.exit(f"book.yml: unknown stage {name!r}; stages defines: {', '.join(stages) or 'none'}")
    return stages[name]


def warning_of(stage):
    """The stage of an unfinished book, or None. A stage without a "banner", such as released, warns of nothing."""
    return stage if stage and stage.get("banner") else None


def stage_note(stage):
    """The stage in one line, for llms.txt: "Beta, still being tested." and its banner, if it has one."""
    if not stage:
        return ""
    return " ".join(filter(None, [f"{stage['label']}, {stage['short'].lower()}.", stage.get("banner")]))


def with_ribbon(cover, stage):
    """The cover with the stage's ribbon across its foot. It has the place and size (the lowest 13%) of the
    ribbon the publisher's catalog lays over this same picture, so the two never show as a pair.
    The author, the line below and the imprint stand where the ribbon goes, so they move up clear of it;
    "Preview edition" is left out, because the ribbon names the stage."""
    if not stage:
        return cover
    for low, clear in (('<text x="96" y="1380"', '<text x="96" y="1262"'),
                       ('<text x="96" y="1430"', '<text x="96" y="1364"'),
                       ('<g transform="translate(1104 1510)"', '<g transform="translate(96 1310)"'),
                       ('text-anchor="end">\n    <text x="0" y="0"', 'text-anchor="start">\n    <text x="0" y="0"'),
                       ('    <text x="0" y="38" font-size="22" fill="#6B5E4D">Preview edition</text>\n', "")):
        if cover.count(low) != 1:
            sys.exit(f"images/cover.svg: expected one {low!r}, to move it clear of the stage's ribbon")
        cover = cover.replace(low, clear)
    ribbon = (f'  <g id="stage-ribbon"><rect x="0" y="1392" width="1200" height="208" fill="#E8752A"/>'
              f'<text x="609" y="1528" font-family="Helvetica Neue, Helvetica, Arial, sans-serif" font-size="90" '
              f'font-weight="800" letter-spacing="18" fill="#1C1A17" text-anchor="middle">'
              f'{html.escape(stage["label"].upper())}</text></g>\n')
    end = cover.rindex("</svg>")
    return cover[:end] + ribbon + cover[end:]


def stage_banner(stage):
    if not warning_of(stage):
        return ""
    label = html.escape(stage["label"])
    return (f'<aside class="stage-banner" aria-label="{label} notice"><p><strong>{label}: '
            f'{html.escape(stage["short"].lower())}.</strong> {html.escape(stage["banner"])}</p></aside>\n')


def cover_still():
    """The cover as one picture: the Gila monster, a still of the film in the title panel, and a code to
    the whole film. For cover.png, social previews, the pitch's PDF and anywhere a cover cannot move."""
    cover = (BOOK / "images" / "cover.svg").read_text(encoding="utf-8")
    cover = nest_svg(cover, "gila-monster.svg", (BOOK / "images" / "gila-monster.svg").read_text(encoding="utf-8"))
    cover = nest_svg(cover, "film-qr.svg", film_code_svg())
    still = base64.b64encode((BOOK / "images" / "surly-history-cover.jpg").read_bytes()).decode("ascii")
    return cover.replace('href="surly-history-cover.jpg"', f'href="data:image/jpeg;base64,{still}"')


def cover_live():
    """The website's cover: the same picture with its title panel left clear, laid over the film's panel loop
    (site/template.html), so the source grows behind the title. The code is left out: the film is right there."""
    cover = (BOOK / "images" / "cover.svg").read_text(encoding="utf-8")
    cover = nest_svg(cover, "gila-monster.svg", (BOOK / "images" / "gila-monster.svg").read_text(encoding="utf-8"))
    cover = re.sub(r'\s*<rect id="film-backing"[^>]*/>', "", cover)
    cover = re.sub(r'\s*<image id="film-still"[^>]*/>', "", cover)
    return re.sub(r'\s*<g id="film-qr">.*?</g>', "", cover, flags=re.S)


def meta_description(text, limit=160):
    """A search-result snippet: one line, cut at a word boundary to about 160 characters."""
    text = " ".join(str(text).split())
    if len(text) <= limit:
        return text
    cut = text[:limit - 1].rsplit(" ", 1)[0].rstrip(",;:")
    return cut + "\u2026"


def json_ld(data):
    """Structured data for a <script type="application/ld+json"> block, safe inside HTML."""
    return json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("</", "<\\/")


def page(values, page_title, description, body, root="", crumbs="", prevnext="", current="", path="",
         og_type="website", ld=None, markdown=""):
    """One book page in the site's frame (site/page.html). path is the page's address under the site
    (contents.html, recipes/<key>.html), for its canonical URL; ld is its structured data; markdown is
    the address of the same content as Markdown, for machines (machine.py), or llms.txt by default."""
    out = (SITE / "page.html").read_text(encoding="utf-8")
    url = SITE_URL + path
    ld = ld or {"@context": "https://schema.org", "@type": "WebPage", "name": page_title, "url": url,
                "description": meta_description(description), "keywords": ", ".join(SEO_KEYWORDS),
                "isPartOf": {"@type": "Book", "name": values["title"], "url": SITE_URL}}
    fill = {**values, "page_title": html.escape(page_title), "description": html.escape(meta_description(description)),
            "body": body, "url": html.escape(url), "og_type": og_type, "jsonld": json_ld(ld),
            "keywords": html.escape(", ".join(SEO_KEYWORDS)),
            "root": root, "crumbs": crumbs, "prevnext": prevnext,
            "markdown": html.escape(SITE_URL + (markdown or "llms.txt")),
            # A recipe page's data is its recipes/<key>.json; any other page's is the index.
            "data": html.escape(SITE_URL + (markdown[:-3] + ".json" if markdown.startswith("recipes/") else "index.json")),
            "current_contents": ' aria-current="page"' if current == "contents" else "",
            "current_book": ' aria-current="page"' if current == "book" else ""}
    for k, v in fill.items():
        out = out.replace("{{" + k + "}}", str(v))
    return out


def recipe_ld(values, r):
    """A recipe page as a schema.org TechArticle, part of the book."""
    surface = {"console": "the command line", "csharp": "C#", "mcp": "an AI agent (MCP)"}.get(r.get("surface"), "")
    return {"@context": "https://schema.org", "@type": "TechArticle", "headline": r["title"],
            "description": meta_description(r["problem"]), "url": f'{SITE_URL}recipes/{r["key"]}.html',
            "inLanguage": "en", "author": {"@type": "Person", "name": values["author"]},
            "keywords": ", ".join([*r.get("protocols", []), "surl", "curl", *([surface] if surface else []), *SEO_KEYWORDS]),
            "proficiencyLevel": "Beginner" if r.get("tier") == "foundations" else "Expert"
            if r.get("tier") in ("advanced", "scenarios") else "Intermediate",
            "isPartOf": {"@type": "Book", "name": values["title"], "url": SITE_URL},
            "image": SITE_URL + "cover.png"}


def badges(r):
    b = ""
    if r["surface"] != "console":
        b += '<span class="badge">' + ("C#" if r["surface"] == "csharp" else "MCP") + "</span>"
    status = r.get("status", "draft")
    return b + f'<span class="badge {status}">{status}</span>'


def fold_claims_and_references(content):
    """On a recipe page, fold the checked-claims table (with the servers and programs it lists)
    and the references: Problem, Solution and Discussion stay open."""
    caption = content.find("Checked claims</caption>")
    if caption >= 0:
        start = content.rfind("<table", 0, caption)
        see_also = content.find('<div class="sect2">', caption)
        end = content.rfind("</div>", start, see_also if see_also >= 0 else len(content))
        rows = content.count("<tr>", start, end) - 1
        content = (content[:start] + f'<details class="fold claims"><summary>Checked claims '
                   f'<span class="count">{rows}</span></summary>' + content[start:end] + "</details>" + content[end:])
    head = content.find('<h2 id="_references">')
    if head >= 0:
        close = content.find("</h2>", head) + len("</h2>")
        refs = content.count("<li>", close)
        last = content.rstrip().rfind("</div>")
        content = (content[:head] + f'<details class="fold refs" id="_references"><summary>References '
                   f'<span class="count">{refs}</span></summary>' + content[close:last] + "</details>" + content[last:])
    return content


def raised_headings(content):
    """A recipe's text with every heading one level up, for its own page: in the book its title is an h2
    under the part and chapter, and on its own page it is the h1. The ids stay."""
    return re.sub(r"<(/?)h([2-6])\b", lambda m: f"<{m.group(1)}h{int(m.group(2)) - 1}", content)


def search_text(r):
    """What the contents page's search looks in besides the item's own text (its title and Problem,
    which surly.js reads from the page): key, surface, protocols, options, types, tools."""
    words = [r["key"], r["surface"], " ".join(r["protocols"]),
             " ".join(r.get("surl-options", [])), " ".join(r.get("curl-options", [])),
             " ".join(r.get("api-types", [])), " ".join(r.get("mcp-tools", []))]
    return html.escape(" ".join(words).lower(), quote=True)


FOLDBAR = ('<div class="foldbar"><button type="button" data-fold="open">Expand all</button>'
           '<button type="button" data-fold="close">Collapse all</button>{extra}</div>')


def write_book_pages(values, index, titles):
    """contents.html, recipes/<key>.html and book.html, all in the site's look, folded."""
    keys = {r["key"] for r in index}
    (OUT / "recipes").mkdir(parents=True, exist_ok=True)
    part_numbers = {p: i + 1 for i, p in enumerate(dict.fromkeys(r["part"] for r in index))}
    parts = list(dict.fromkeys(r["part"] for r in index))

    def chapters_of(part):
        return list(dict.fromkeys(r["chapter"] for r in index if r["part"] == part))

    # Contents: folded parts and chapters, and a search over every recipe.
    body = ["<h1>Contents</h1>",
            '<p>Looking for a C# type, setting or method? See the <a href="api/index.html">API reference</a>.</p>',
            '<input id="search" type="search" placeholder="Search: a word, a protocol, an option such as --user" '
            'aria-label="Search recipes" autocomplete="off">',
            FOLDBAR.format(extra='<span id="search-count"></span>')]
    for part in parts:
        n = part_numbers[part]
        title, about = titles.get(part, (part, ""))
        in_part = [r for r in index if r["part"] == part]
        body.append(f'<details class="fold part" id="part-{n}"><summary><h2>Part {n}. {html.escape(title)}</h2>'
                    f'<span class="count">{len(in_part)} recipes</span></summary><p>{inline(about)}</p>')
        for chapter in chapters_of(part):
            in_chapter = [r for r in in_part if r["chapter"] == chapter]
            body.append(f'<details class="fold chapter"><summary><h3>{html.escape(titles.get(chapter, (chapter, ""))[0])}</h3>'
                        f'<span class="count">{len(in_chapter)}</span></summary><ol>')
            for r in in_chapter:
                body.append(f'<li data-search="{search_text(r)}"><a href="recipes/{r["key"]}.html">{html.escape(r["title"])}</a>'
                            f'{badges(r)}<p>{inline(r["problem"])}</p></li>')
            body.append("</ol></details>")
        body.append("</details>")
    # The Protocols, as in the book's appendix: one leaf per protocol, with its standard, summary and
    # recipes. Its list items carry no data-search, so a search counts each recipe once, in its part.
    import yaml
    protocols = yaml.safe_load((BOOK / "references" / "protocols.yml").read_text(encoding="utf-8"))["protocols"]
    title_of = {r["key"]: r["title"] for r in index}
    body.append(f'<details class="fold part" id="protocols"><summary><h2>The Protocols</h2>'
                f'<span class="count">{protocol_counts(protocols)}</span></summary>'
                '<p>Every protocol the recipes use, numbered, with the standard that defines it and the recipes that use it; '
                'then the curl features that have no URL scheme of their own.</p>')
    for n, p in enumerate(protocols, 1):
        # Not "keys": that name holds every recipe's key, which the recipe pages below need for their links.
        in_protocol = [r["key"] for r in index if set(r.get("protocols") or []) & set(p["schemes"])]
        schemes = ", ".join(f"<code>{html.escape(s)}</code>" for s in p["schemes"])
        if "options" in p:
            # A curl feature with no URL scheme (ADR-0023): its name, then its options.
            options = ", ".join(f"<code>{html.escape(o)}</code>" for o in p["options"]) or "no options of its own"
            schemes = f"Curl feature {schemes}, with no URL scheme; {options}"
        body.append(f'<details class="fold chapter" id="protocol-{html.escape(p["schemes"][0].replace("+", "-"))}">'
                    f'<summary><h3>{n}. {html.escape(p["name"])}</h3><span class="count">{len(in_protocol)}</span></summary>'
                    f'<p>{html.escape(p["summary"])}</p><p>{schemes}. Standard: {html.escape(p["standard"])}.</p><ol>')
        body += [f'<li><a href="recipes/{k}.html">{html.escape(title_of[k])}</a></li>' for k in in_protocol]
        body.append("</ol></details>")
    body.append("</details>")
    # Protocols to Come, as in the book's appendix (ADR-0024): ranked candidates, then the rejected.
    from build import candidate_rows
    candidates = candidate_rows()
    ranked = [c for c in candidates if c["status"] == "candidate"]
    in_work = sum(c["status"] == "in work" for c in candidates)
    body.append(f'<details class="fold part" id="protocols-to-come"><summary><h2>Protocols to Come</h2>'
                f'<span class="count">{len(ranked)} candidates, {in_work} in work</span></summary>'
                '<p>Protocols and oddities Surl and Curl might add. Those in work come first; the rest are ranked '
                'from the most appropriate to the least by '
                'use (40%), the need for a stand-in server (30%), an open standard (15%) and ease of building (15%).</p>')
    for c in candidates:
        label = f'{c["rank"]}.' if c["status"] == "candidate" else f'{c["status"].capitalize()}:'
        reason = "Why it was rejected" if c["status"] == "rejected" else "Why it was chosen"
        schemes = ", ".join(f"<code>{html.escape(s)}</code>" for s in c["schemes"]) or "No scheme of its own"
        body.append(f'<details class="fold chapter" id="{html.escape(c["id"])}">'
                    f'<summary><h3>{label} {html.escape(c["name"])}</h3><span class="count">{c["score"]:.2f}</span></summary>'
                    f'<p>{html.escape(c["what"])}</p>'
                    f'<p><strong>{reason}:</strong> {html.escape(c["why"].removeprefix("Rejected. "))}</p>'
                    f'<p>{schemes}. Standard: {html.escape(c["standard"])}. For {html.escape(c["for"])}; {html.escape(c["kind"])}.</p>'
                    '</details>')
    body.append("</details>")
    (OUT / "contents.html").write_text(
        page(values, "Contents", "Every recipe in the book, by part and chapter, with a search.",
             '<div class="contents">' + "\n".join(body) + "</div>", current="contents", path="contents.html"),
        encoding="utf-8")

    # One page per recipe, its claims and references folded.
    bodies, cited = {}, {}
    for i, r in enumerate(index):
        content = rendered_content(BOOK / r["rendered"])
        bodies[r["key"]] = content
        content = cited[r["key"]] = cited_references_only(content)
        content = colour(content)               # the web page's code in colour; machines get it plain
        content = recipes_to_come(content, keys)
        content = re.sub(r'href="#([a-z0-9-]+)"',
                         lambda m: f'href="{m.group(1)}.html"' if m.group(1) in keys else m.group(0), content)
        content = fold_claims_and_references(content)
        n = part_numbers[r["part"]]
        part_title = titles.get(r["part"], (r["part"], ""))[0]
        chapter_title = titles.get(r["chapter"], (r["chapter"], ""))[0]
        crumbs = (f'<p class="crumbs"><a href="../contents.html">Contents</a> › '
                  f'<a href="../contents.html#part-{n}">Part {n}. {html.escape(part_title)}</a> › {html.escape(chapter_title)}'
                  f' <a class="md" href="{r["key"]}.md" type="text/markdown">This recipe as Markdown</a></p>')
        links = []
        if i > 0:
            prev = index[i - 1]
            links.append(f'<a class="prev" href="{prev["key"]}.html"><span>Previous</span><b>{html.escape(prev["title"])}</b></a>')
        if i + 1 < len(index):
            nxt = index[i + 1]
            links.append(f'<a class="next" href="{nxt["key"]}.html"><span>Next</span><b>{html.escape(nxt["title"])}</b></a>')
        prevnext = '<nav class="prevnext" aria-label="Recipe">' + "".join(links) + "</nav>"
        (OUT / "recipes" / f'{r["key"]}.html').write_text(
            page(values, r["title"], r["problem"],
                 f'<div class="recipe-page">{raised_headings(content + recipe_types_html(r))}</div>', root="../", crumbs=crumbs, prevnext=prevnext,
                 path=f'recipes/{r["key"]}.html', og_type="article", ld=recipe_ld(values, r),
                 markdown=f'recipes/{r["key"]}.md'), encoding="utf-8")

    # A renamed recipe's old address forwards to its new one, so no outside link breaks (ADR-0019).
    keys = {r["key"] for r in index}
    for old, new in RENAMED_RECIPES.items():
        if new in keys and old not in keys:
            target = f"{new}.html"
            (OUT / "recipes" / f"{old}.html").write_text(
                f'<!DOCTYPE html>\n<html lang="en"><head><meta charset="utf-8"><title>Moved</title>\n'
                f'<link rel="canonical" href="{SITE_URL}recipes/{target}">\n'
                f'<meta name="robots" content="noindex">\n<meta http-equiv="refresh" content="0; url={target}">\n'
                f'</head><body><p>This recipe moved to <a href="{target}">{target}</a>.</p></body></html>\n',
                encoding="utf-8")

    # The API reference: one page per C# library (ADR-0029).
    write_api_pages(OUT, values, page, index, FOLDBAR.format(extra=""))

    # The whole book on one page: front matter open, then parts > chapters > recipes folded, then
    # the appendix and the references once. A recipe's own heading becomes its fold's summary.
    whole = rendered_content(BOOK / "out" / "surly.html")
    first_part = whole.find('class="sect0"')
    front = whole[:whole.rfind("<h1", 0, first_part)] if first_part >= 0 else ""
    tail_at = whole.find('id="_the_protocols"')
    tail = whole[whole.rfind('<div class="sect1">', 0, tail_at):] if tail_at >= 0 else ""
    book = ["<h1>The whole book</h1>", FOLDBAR.format(extra=""), front]
    for part in parts:
        n = part_numbers[part]
        title, about = titles.get(part, (part, ""))
        book.append(f'<details class="fold part" id="part-{n}"><summary><h2>Part {n}. {html.escape(title)}</h2></summary>'
                    f'<p>{inline(about)}</p>')
        for chapter in chapters_of(part):
            chapter_title, chapter_about = titles.get(chapter, (chapter, ""))
            in_chapter = [r for r in index if r["chapter"] == chapter and r["part"] == part]
            book.append(f'<details class="fold chapter"><summary><h3>{html.escape(chapter_title)}</h3>'
                        f'<span class="count">{len(in_chapter)}</span></summary><p>{inline(chapter_about)}</p>')
            for r in in_chapter:
                content = colour(bodies[r["key"]])
                if '<h2 id="_references">' in content:
                    content = content[:content.rfind('<div class="sect1">', 0, content.find('<h2 id="_references">'))]
                content = re.sub(r'<h2 id="' + re.escape(r["key"]) + r'">.*?</h2>', "", content, count=1, flags=re.S)
                if len(index) > LAZY_AT:
                    # A big book stays small: the recipe's text is fetched from its own page when
                    # the fold is opened (surly.js); without the script, the link below still works.
                    content = f'<div class="lazy" data-src="recipes/{r["key"]}.html"></div>'
                book.append(f'<details class="fold recipe" id="{r["key"]}"><summary><span>{html.escape(r["title"])}'
                            f'{badges(r)}<span class="problem">{inline(r["problem"])}</span></span></summary>'
                            f'{content}<p><a href="recipes/{r["key"]}.html">This recipe on its own page</a></p></details>')
            book.append("</details>")
        book.append("</details>")
    if tail:
        book.append('<details class="fold part" id="appendix"><summary><h2>Appendices and references</h2></summary>'
                    + tail + "</details>")
    (OUT / "book.html").write_text(
        page(values, "The whole book", values["pitch_one_line"], "\n".join(book), current="book", path="book.html"),
        encoding="utf-8")

    # The path for machines: llms.txt, chapter and protocol lists, Markdown recipes, index.json, sitemap.xml.
    from machine import write_machine_files
    write_machine_files(OUT, values, index, titles, cited, protocols, part_numbers)


def protocol_counts(entries):
    """"40 protocols and 44 curl features": the two are counted apart (ADR-0030)."""
    wire, features = protocols_and_features(entries)
    return f"{plural(len(wire), 'protocol')} and {plural(len(features), 'curl feature')}"


def status_and_parts(index, titles):
    """The cover's live status (numbers counted from the build) and its list of parts."""
    total = len(index)
    claims = sum(len(r["claims"]) for r in index)
    entries = yaml.safe_load((BOOK / "references" / "protocols.yml").read_text(encoding="utf-8"))["protocols"]
    wire, features = protocols_and_features(entries)
    surfaces = {s: sum(1 for r in index if r["surface"] == s) for s in ("console", "csharp", "mcp")}
    tiles = [(total, "recipes"), (claims, "checked claims"), (len(wire), "protocols"), (len(features), "more curl features"),
             (surfaces["console"], "on the console"), (surfaces["csharp"], "in C#"), (surfaces["mcp"], "from an agent (MCP)")]
    status = '<div class="stats">' + "".join(f'<div class="stat"><b>{n}</b><span>{label}</span></div>'
                                             for n, label in tiles) + "</div>"
    state = status_sentence(index)
    status += f'<p class="asof">{state} Counted from the build of {datetime.date.today().isoformat()}.</p>'
    parts = []
    for n, part in enumerate(dict.fromkeys(r["part"] for r in index), 1):
        title, about = titles.get(part, (part, ""))
        in_part = [r for r in index if r["part"] == part]
        chapters = len({r["chapter"] for r in in_part})
        parts.append(f'<li><a class="part" href="contents.html#part-{n}">Part {n}. {html.escape(title)}</a>'
                     f'<div class="meta">{len(in_part)} recipes in {chapters} chapters</div><p>{inline(about)}</p></li>')
    parts += appendix_entries(index)
    return status, '<ul class="parts">' + "".join(parts) + "</ul>"


def appendix_entries(index):
    """The two appendices after the parts on the front page, so a reader finds them without opening
    the contents: The Protocols, and the ranked Protocols to Come (ADR-0024). Each opens its folded
    section of the contents page; the counts come from the same files the appendices are made from."""
    protocols = yaml.safe_load((BOOK / "references" / "protocols.yml").read_text(encoding="utf-8"))["protocols"]
    from build import candidate_rows
    ranked = [c for c in candidate_rows() if c["status"] == "candidate"]
    entries = [
        ("protocols", "The Protocols", protocol_counts(protocols),
         "Every protocol and curl feature the recipes use, numbered, with the standard that defines it and the "
         "recipes that use it."),
        ("protocols-to-come", "Protocols to Come", f"{len(ranked)} candidates, ranked",
         "The protocols and oddities Surl and Curl do not have yet, ranked by how many people use them, how much "
         "a test wants a stand-in, how open their standard is and how little work they are: the list new "
         "protocols are picked from."),
    ]
    items = [f'<li><a class="part" href="contents.html#{anchor}">Appendix. {html.escape(title)}</a>'
             f'<div class="meta">{html.escape(meta)}</div><p>{html.escape(about)}</p></li>'
             for anchor, title, meta, about in entries]
    items.append('<li><a class="part" href="api/index.html">API reference</a>'
                 '<div class="meta">the three C# libraries</div><p>Every public type and member, with its signature, '
                 'starting value and description, and the recipes that use it.</p></li>')
    verified = sum(1 for r in index if r.get("status") == "verified")
    items.append('<li><a class="part" href="verification.html">Verification: what is not verified yet</a>'
                 f'<div class="meta">{verified:,} of {len(index):,} recipes verified</div><p>Every recipe not yet proved against the current Surl and Curl on all '
                 'three platforms, with the reason: broken or not run on a platform, not accepted yet, or not '
                 'written yet. Filter it by part, protocol, surface or reason.</p></li>')
    return items


def write_verification_page(values, index):
    """verification.html: every recipe not fully verified, and why (ADR-0028). The same list as
    build/verified.py, from generated/verification.json (written by verify_results.py) and plan.yml."""
    all_rows, record = verification_rows()
    built = {r["key"] for r in index}
    open_rows = [r for r in all_rows if r["reasons"]]
    counts = {}
    for r in open_rows:
        for x in r["reasons"]:
            counts[x] = counts.get(x, 0) + 1
    if record and record.get("run"):
        source = (f'From CI verify run <a href="{html.escape(record["url"])}">{record["run"]}</a> of {record["date"]}, '
                  'the newest made with the builds the book is pinned to.')
    else:
        source = "No CI verify run was made with the builds the book is pinned to yet, so no written recipe counts as verified."
    reasons = {
        "not-written": "planned, not written yet", "not-accepted": "written, not accepted by the author yet",
        "no-run": "no CI run with the current pins yet", "changed": "changed since the CI run",
        "new": "newer than the CI run", "broken-here": "broken on the author's machine",
    }
    def meaning(x):
        if x in reasons:
            return reasons[x]
        state, _, os_name = x.partition("-")
        if state == "not":
            return "not run on " + x.removeprefix("not-run-")
        return {"broken": "a case failed on ", "flaky": "passed only on a retry on "}[state] + os_name
    # The same count as the front page and llms.txt: a recipe's status, not the length of this list, which
    # also holds planned recipes and those waiting for the author (ADR-0030).
    verified = sum(1 for r in index if r.get("status") == "verified")
    pins = pinned_packages()
    builds = f"surl {pins['Surly.Surl.Console']} and Curl {pins['Surly.Curl']}"
    body = [f'<p>{verified:,} of {len(index):,} recipes are verified against the pinned releases, {builds}: every case '
            f'passed the first time on Linux, macOS and Windows. {plural(len(open_rows), "recipe")} '
            f'{"is" if len(open_rows) == 1 else "are"} listed below, each with its reasons. {source}</p>',
            '<p>The same list, with filters, on the command line: <code>python3 build/verified.py --help</code>.</p>',
            '<input class="vfilter" type="search" placeholder="Filter: a key, protocol, surface or reason" '
            'oninput="var q=this.value.toLowerCase();document.querySelectorAll(\'#vtable tbody tr\').forEach('
            'function(tr){tr.hidden=q&&tr.textContent.toLowerCase().indexOf(q)<0})">',
            '<ul>' + "".join(f'<li><code>{html.escape(k)}</code> {n}: {html.escape(meaning(k))}</li>'
                             for k, n in sorted(counts.items())) + '</ul>',
            '<table class="audience" id="vtable"><thead><tr><th>Recipe</th><th>Surface</th><th>Protocols</th>'
            '<th>Reasons</th></tr></thead><tbody>']
    for r in open_rows:
        title = html.escape(r["title"])
        name = f'<a href="recipes/{r["key"]}.html">{title}</a>' if r["key"] in built else f'<em>{title}</em>'
        body.append(f'<tr><td>{name}<br><code>{html.escape(r["key"])}</code></td><td>{r["surface"]}</td>'
                    f'<td>{html.escape(", ".join(r["protocols"]))}</td>'
                    f'<td>{html.escape(" ".join(r["reasons"]))}</td></tr>')
    body.append("</tbody></table>")
    (OUT / "verification.html").write_text(
        page(values, "Verification", "Every recipe in the book not yet verified on all three platforms, and why.",
             "<h1>Verification</h1>" + "\n".join(body), path="verification.html"),
        encoding="utf-8")


def write_not_found_page(values):
    """404.html, which GitHub Pages serves for every wrong address: where the book's maps are and how a
    recipe's address is made. Its links are absolute, because it is served at any depth. It stands alone,
    with no style sheet or script, so that it reads the same as text."""
    title = html.escape(values["title"])
    (OUT / "404.html").write_text(f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="robots" content="noindex">
<title>No such page · {title}</title>
<!-- Copyright (c) {values["year"]} {html.escape(values["author"])}. Generated by Book/build/site.py. -->
</head>
<body style="font: 18px/1.5 sans-serif; max-width: 42em; margin: 3em auto; padding: 0 1em">
<h1>No such page</h1>
<p>Nothing in {title} is at this address. Start from one of these:</p>
<ul>
<li><a href="{SITE_URL}llms.txt">{SITE_URL}llms.txt</a>: the map of the site, for AI agents</li>
<li><a href="{SITE_URL}index-small.json">{SITE_URL}index-small.json</a>: every recipe's key and title, as JSON</li>
<li><a href="{SITE_URL}contents.html">{SITE_URL}contents.html</a>: every recipe, with a search</li>
<li><a href="{SITE_URL}">{SITE_URL}</a>: the front page</li>
</ul>
<p>A recipe is at <code>{SITE_URL}recipes/&lt;key&gt;.html</code>, or <code>.md</code> or <code>.json</code> for a program.
The key is lower-case words joined by hyphens, starting with the protocol: <code>http-serve-a-directory</code>.</p>
</body>
</html>
""", encoding="utf-8")


def check_links(out):
    """Fail the build if a page links to a file the site lacks, or to an anchor its target page lacks.
    The recipe pages' cross-references broke unnoticed from 2026-11-29 to 2026-12-06; this keeps it from
    happening again. External links are not fetched."""
    pages = list(out.rglob("*.html"))
    anchors = {p.resolve(): set(re.findall(r'\b(?:id|name)="([^"]+)"', p.read_text(encoding="utf-8"))) for p in pages}
    broken = []
    for p in pages:
        for href in re.findall(r'<a\b[^>]*\bhref="([^"]*)"', p.read_text(encoding="utf-8")):
            href = html.unescape(href)
            if href.startswith(SITE_URL):
                href = str(out / href[len(SITE_URL):])
            elif re.match(r"^[a-z][a-z0-9+.-]*:", href):
                continue
            path, _, frag = href.partition("#")
            target = (p.parent / path).resolve() if path else p.resolve()
            if target.is_dir():
                target = target / "index.html"
            if not target.exists():
                broken.append(f"{p.relative_to(out)}: {href} (no such file)")
            elif frag and target.suffix == ".html" and frag not in anchors.get(target, set()):
                broken.append(f"{p.relative_to(out)}: {href} (no such anchor)")
    if broken:
        sys.exit(f"{len(broken)} broken link(s) in the site, for example:\n  " + "\n  ".join(broken[:20]))
    print(f"links: every internal link and anchor in {len(pages)} pages resolves")


def check_headings(out):
    """Fail the build if a page does not have exactly one h1, before its other headings, or skips a level on
    the way down. Every recipe page lacked its h1 until 2026-12-28. A page that only forwards has no headings."""
    wrong = []
    pages = [p for p in out.rglob("*.html") if 'http-equiv="refresh"' not in p.read_text(encoding="utf-8")]
    for p in pages:
        levels = [int(n) for n in re.findall(r"<h([1-6])\b", p.read_text(encoding="utf-8"))]
        if levels[:1] != [1] or levels.count(1) != 1 or any(b > a + 1 for a, b in zip(levels, levels[1:])):
            wrong.append(f"{p.relative_to(out)}: h{', h'.join(map(str, levels[:12]))}")
    if wrong:
        sys.exit(f"{len(wrong)} page(s) with headings out of order, for example:\n  " + "\n  ".join(wrong[:20]))
    print(f"headings: one h1 and no skipped level in {len(pages)} pages")


def render_png_and_pdf():
    """cover.png and dist/pitch.pdf. The browser is given the pages under the website's address, so that a link in the
    PDF leads to the website and not to a folder of the computer that made it."""
    script = f"""
const {{chromium}} = require('playwright');
const fs = require('fs'), path = require('path');
const site = {json.dumps(OUT.as_posix())}, dist = {json.dumps(DIST.as_posix())}, home = {json.dumps(SITE_URL)};
const types = {{'.html': 'text/html', '.svg': 'image/svg+xml', '.css': 'text/css', '.js': 'text/javascript',
               '.jpg': 'image/jpeg', '.png': 'image/png'}};
(async () => {{
  const b = await chromium.launch();
  const c = await b.newContext({{deviceScaleFactor: 1}});
  await c.route('**/*', r => {{
    const url = r.request().url();
    const file = path.join(site, decodeURIComponent(url.slice(home.length).split(/[?#]/)[0]));
    if (!url.startsWith(home) || !fs.existsSync(file)) return r.abort();
    return r.fulfill({{body: fs.readFileSync(file), contentType: types[path.extname(file)] || 'application/octet-stream'}});
  }});
  let p = await c.newPage();
  await p.setViewportSize({{width: 1200, height: 1600}});
  await p.goto(home + 'cover.svg');
  await p.screenshot({{path: site + '/cover.png'}});
  p = await c.newPage();
  await p.setViewportSize({{width: 1000, height: 1400}});
  await p.goto(home + 'index.html');
  await p.emulateMedia({{media: 'print'}});
  await p.pdf({{path: dist + '/pitch.pdf', format: 'Letter', printBackground: true, margin: {{top: '0.6in', bottom: '0.6in', left: '0.6in', right: '0.6in'}}}});
  await b.close();
}})().catch(e => {{ console.error(e.stack); process.exit(1); }});
"""
    r = subprocess.run(["node", "-e", script], capture_output=True, text=True, cwd=BOOK)
    if r.returncode:
        if "Cannot find module 'playwright'" in r.stderr:
            print("warning: Node has no playwright, so cover.png and pitch.pdf were not made (CI makes them)",
                  file=sys.stderr)
            return False
        sys.exit(r.stderr)
    return True


def main():
    ident = yaml.safe_load((BOOK / "book.yml").read_text(encoding="utf-8"))
    stage = stage_of(ident)
    stage_label = stage["label"] if stage else "Preview"
    OUT.mkdir(parents=True, exist_ok=True)
    DIST.mkdir(exist_ok=True)
    shutil.copy(BOOK / "images" / "gila-monster.svg", OUT / "gila-monster.svg")
    # The film of the source growing and its cuts (build/film.py makes them; CI renders them each publish).
    for name in FILM_FILES:
        shutil.copy(BOOK / "images" / name, OUT / name)
    (OUT / "cover.svg").write_text(with_ribbon(cover_still(), stage), encoding="utf-8")
    (OUT / "cover-live.svg").write_text(with_ribbon(cover_live(), stage), encoding="utf-8")
    today = datetime.date.today().isoformat()
    # The cover leads with what the book does (it proves its claims), then how: Surl and Curl come after.
    tagline = "Network documentation that proves its claims."
    pitch = ("Every recipe is a test that runs: a surl that listens, a curl that talks to it, and the observed result "
             "printed beside each claim. The claims are checked against the current builds of the open-source programs "
             "they describe, and the same recipes are read by people, run as test cases and looked up by AI agents.")
    index = json.loads((BOOK / "generated" / "index.json").read_text(encoding="utf-8"))["recipes"]
    total, verified = len(index), sum(1 for r in index if r.get("status") == "verified")
    # Counted from the verify results this build has, as the status sentence is (machine.status_sentence).
    headline = f"{total:,} executable recipes · {verified:,} of them verified"
    titles = part_and_chapter_titles()
    status_html, parts_html = status_and_parts(index, titles)
    values = {**ident, "pitch": pitch, "tagline": tagline, "headline": headline, "recipe_total": f"{total:,}",
              # The search-result snippet: under 160 characters, so it is not cut.
              "pitch_one_line": f"{tagline} {total:,} executable network protocol recipes, each a test that runs "
                                "a server and a client.", "date": today,
              "repo": REPO, "curl": CURL, "surl": SURL, "first_recipe": index[0]["key"],
              "status_html": status_html, "parts_html": parts_html, "site_url": SITE_URL,
              "keywords": html.escape(", ".join(SEO_KEYWORDS)),
              "stage_label": stage_label, "stage_banner": stage_banner(stage),
              "stage_in_title": f" ({stage['label'].lower()})" if warning_of(stage) else "",
              "stage_note": stage_note(stage)}
    values["cover_jsonld"] = json_ld({
        "@context": "https://schema.org", "@type": "Book", "name": f'{ident["title"]}: {ident["subtitle"]}',
        "url": SITE_URL, "author": {"@type": "Person", "name": ident["author"]}, "inLanguage": "en",
        "description": meta_description(values["pitch_one_line"]), "image": SITE_URL + "cover.png",
        "genre": "Computer networking", "keywords": ", ".join(SEO_KEYWORDS), "isAccessibleForFree": True,
        "license": "https://creativecommons.org/licenses/by-nd/4.0/"})
    shutil.copy(SITE / "surly.css", OUT / "surly.css")
    shutil.copy(SITE / "surly.js", OUT / "surly.js")
    cover = (SITE / "template.html").read_text(encoding="utf-8")
    for k, v in values.items():
        cover = cover.replace("{{" + k + "}}", str(v))
    (OUT / "index.html").write_text(cover, encoding="utf-8")
    (OUT / ".nojekyll").write_text("", encoding="utf-8")
    write_book_pages(values, index, titles)
    write_verification_page(values, index)
    write_not_found_page(values)
    # The README's badge reads its count from here (shields.io's endpoint format), so it cannot go stale.
    (OUT / "badge-verified.json").write_text(json.dumps({
        "schemaVersion": 1, "label": "recipes verified", "message": f"{verified:,} of {total:,}",
        "color": "2E7D32" if verified else "lightgrey"}), encoding="utf-8")
    check_links(OUT)
    check_headings(OUT)
    made_images = render_png_and_pdf()

    # Distribution copies of the pitch.
    shutil.copy(OUT / "index.html", DIST / "pitch.html")
    shutil.copy(OUT / "surly.css", DIST / "surly.css")
    if made_images:
        shutil.copy(OUT / "cover.png", DIST / "cover.png")
    shutil.copy(OUT / "cover.svg", DIST / "cover.svg")
    # The pitch's cover is the live one; in dist/ it shows the film's still behind the title.
    shutil.copy(OUT / "cover-live.svg", DIST / "cover-live.svg")
    shutil.copy(OUT / "surly-history-cover.jpg", DIST / "surly-history-cover.jpg")
    shutil.copy(OUT / "gila-monster.svg", DIST / "gila-monster.svg")
    md = f"""# {ident['title']}: {ident['subtitle']}

*{stage_label}, updated {today}. {ident['author']}. {ident['publisher']}.*

**{tagline}** {headline}.

{pitch}

## One recipe, three readers

The same recipe is documentation, a test and an AI's source.

- **People:** a problem → the recipe → why it works.
- **AI agents:** a key, protocol, option or exit code → llms.txt, then index-small.json or index.json → one recipe, as Markdown.
- **Tests:** the recipe's specification → a `surl` and a `curl`, run → the observed result, printed beside each claim.

## A book and a corpus

The book is recipes to read, simple to hard. The corpus is the same {total:,} recipes as executable protocol cases: point `SURLY_CURL` or `SURLY_SURL` at another build and run `verify.py`, and every case passes or shows where that build differs. It serves developers, protocol implementers, testers, AI agents, educators and tool authors.

## What it is

Every recipe puts a `surl` that listens face to face with a `curl` that talks to it, as two commands, as a C# program, or as an AI agent driving both. [Surl]({SURL}) is the server-side mate of curl, built to answer every scheme curl can request; [Curl]({CURL}) is a drop-in replacement for the curl command-line tool. Both are open source, both written in C# on .NET 10 as a matched pair, so each recipe shows a protocol conversation from both ends.

- **Recipes that run.** A recipe is an executable specification. Every claim the text makes is a test case run against the two programs, and the book prints the result beside the claim.
- **Simple to hard.** Ordered by difficulty, not by protocol. Open at any page; each recipe stands alone.

## How it is made

Surl, Curl, their NuGet packages, this book and its website are created, maintained and extended in dark factories: unattended production lines operated by Claude agents, with Stewart Rogers setting the direction.

Written and checked with AI agents following a published method: every recipe passes three checks (shape, truth, review), and the author decides what is published. Every decision and its reasons are in the repository.

## The author

**{ident['author']}**, Principal Software Engineer, thirty years on the Microsoft stack. Author of Curl and Surl, both built with the AI-assisted process he designed. https://github.com/StewartScottRogers

Landing page: {SITE_URL} · Source: {REPO}

{ident['copyright']} Text CC BY-ND 4.0; example code Apache 2.0.
"""
    (DIST / "pitch.md").write_text(md, encoding="utf-8")
    txt = re.sub(r"\[([^\]]+)\]\(([^)]+)\)", r"\1 (\2)", md)
    txt = re.sub(r"^#+ |[*`]", "", txt, flags=re.M)
    (DIST / "pitch.txt").write_text(txt, encoding="utf-8")
    print(f"site at {OUT / 'index.html'}; distribution in {DIST}")


if __name__ == "__main__":
    main()
