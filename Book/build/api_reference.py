# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""The site's API reference (ADR-0029), from references/api.json (build/api_extract.py writes it).

Under out/site/api/:
  index.md                    the three libraries, for agents; linked from llms.txt
  <Package>/index.md          the library's types, one line each
  <Package>/<Type>.md         one type: signatures, starting values, descriptions, the recipes that use it
  index.html, <Package>.html  the same for people: one page per library, each type folded
"""
import functools, html, json, re

from recipes import BOOK, program_packages, programs, load_spec

API_FILE = BOOK / "references" / "api.json"
LIBRARIES = {
    "Surly.Surl.Api": "The server, run inside your own process.",
    "Surly.Curl.Api": "The client: requests, responses, WebSockets and transfers.",
    "Surly.Libcurl": "The client in the shape of libcurl: easy, multi, share, URL and MIME handles.",
}
SECTIONS = [("constructor", "Constructors"), ("property", "Properties"), ("method", "Methods"), ("event", "Events"),
            ("field", "Fields"), ("value", "Values")]
RECIPES_SHOWN = 10


@functools.cache
def api():
    return json.loads(API_FILE.read_text(encoding="utf-8"))


def types_of(package):
    return [t for t in api()["types"] if t["package"] == package]


def file_name(api_type):
    """CurlCallback<T> -> CurlCallback; a nested type keeps its owner's name."""
    return re.sub(r"<.*", "", api_type["name"])


@functools.cache
def packages_used(key, spec_path):
    """The library packages a recipe's C# programs name."""
    recipe_dir = (BOOK / spec_path).parent
    used = set()
    for program in programs(load_spec(recipe_dir)):
        used |= set(program_packages(recipe_dir / program))
    return used & set(LIBRARIES)


def types_in(r):
    """{package: [type name]} for the recipe's api-types that the reference describes."""
    named = r.get("api-types") or []
    if not named:
        return {}
    found, placed = {}, set()
    # Two packages can describe one supporting type (an exit code, say); the recipe links the first.
    for package in LIBRARIES:
        if package not in packages_used(r["key"], r["spec"]):
            continue
        known = {file_name(t) for t in types_of(package)}
        here = [n for n in named if n in known and n not in placed]
        placed |= set(here)
        if here:
            found[package] = here
    return found


def recipes_by_type(index):
    """{(package, type name): [recipe, in the book's order]}."""
    uses = {}
    for r in index:
        for package, names in types_in(r).items():
            for name in names:
                uses.setdefault((package, name), []).append(r)
    return uses


def other_namespaces(t):
    """{namespace: [type name]} for the library's types that t's signatures name from another namespace:
    the using lines a caller needs besides t's own."""
    signatures = " ".join([t["declaration"], *(m["signature"] for m in t["members"])])
    words = set(re.findall(r"\w+", signatures))
    found = {}
    for other in types_of(t["package"]):
        if other["namespace"] != t["namespace"] and file_name(other) in words:
            found.setdefault(other["namespace"], []).append(file_name(other))
    return found


def sentence(text):
    return " ".join(text.split())


def first_sentence(text):
    return re.split(r"(?<=[.;])\s", sentence(text), maxsplit=1)[0].rstrip(";")


# --- Markdown, for agents -------------------------------------------------------------------------

def details_markdown(item):
    lines = [f"  - `{name}`: {sentence(text)}" for name, text in item.get("parameters", {}).items()]
    lines += [f"  - returns: {sentence(item['returns'])}"] if item.get("returns") else []
    lines += [f"  - throws `{e['type']}`: {sentence(e['when'])}" for e in item.get("exceptions", [])]
    lines += [f"  - remarks: {sentence(item['remarks'])}"] if item.get("remarks") else []
    lines += ["  - example:\n\n" + "\n".join("    " + l for l in ["```csharp", *item["example"].splitlines(), "```"])] \
        if item.get("example") else []
    return lines


def type_markdown(t, site, uses):
    package, name = t["package"], file_name(t)
    out = [f"# {t['name']}",
           f"package: {package} {api()['packages'][package]}\nnamespace: {t['namespace']}\ndeclaration: `{t['declaration']}`"
           + "".join(f"\nalso using: {namespace} ({', '.join(names)})" for namespace, names in other_namespaces(t).items())]
    if t.get("summary"):
        out.append(t["summary"])
    elif t["isSupporting"]:
        out.append("Supporting type: the package ships it and its signatures name it, without descriptions.")
    # A record's constructor repeats the type's own parameters; a delegate has no constructor to carry them.
    own = {k: v for k, v in t.items() if k != "parameters" or not t["members"]}
    if notes := details_markdown(own):
        out.append("\n".join(notes))
    for kind, heading in SECTIONS:
        rows = []
        for m in (m for m in t["members"] if m["kind"] == kind):
            starts = f" (starts as `{m['default']}`)" if m.get("default") is not None else ""
            summary = f": {sentence(m['summary'])}" if m.get("summary") else ""
            rows += [f"- `{m['signature']}`{starts}{summary}", *details_markdown(m)]
        if rows:
            out += [f"## {heading}", "\n".join(rows)]
    using = uses.get((package, name), [])
    if using:
        more = (f"\n- {len(using) - RECIPES_SHOWN} more: filter {site}index.jsonl on `api-types`"
                if len(using) > RECIPES_SHOWN else "")
        out += ["## Recipes", "\n".join(f"- [{r['title']}]({site}recipes/{r['key']}.md)" for r in using[:RECIPES_SHOWN]) + more]
    return "\n\n".join(out) + "\n"


def library_markdown(package, site):
    def rows(types):
        return "\n".join(f"- [{t['name']}]({site}api/{package}/{file_name(t)}.md): "
                         + (first_sentence(t["summary"]) if t.get("summary") else t["declaration"].split(" : ")[0])
                         + (f" (namespace {t['namespace']})" if t["namespace"] != home else "")
                         for t in types)
    home = package.removeprefix("Surly.")       # the namespace a reader expects from the package's name
    main = [t for t in types_of(package) if not t["isSupporting"]]
    supporting = [t for t in types_of(package) if t["isSupporting"]]
    return "\n\n".join([
        f"# {package} {api()['packages'][package]}", f"> {LIBRARIES[package]}",
        f"install: {site}getting-started.md\naddress: {site}api/{package}/<Type>.md",
        "## Types", rows(main), "## Supporting types named in signatures", rows(supporting)]) + "\n"


def write_markdown(out, site, index):
    uses = recipes_by_type(index)
    for package in LIBRARIES:
        folder = out / "api" / package
        folder.mkdir(parents=True, exist_ok=True)
        for stale in folder.glob("*.md"):
            stale.unlink()
        for t in types_of(package):
            (folder / f"{file_name(t)}.md").write_text(type_markdown(t, site, uses), encoding="utf-8")
        (folder / "index.md").write_text(library_markdown(package, site), encoding="utf-8")
    lines = [f"- [{p}]({site}api/{p}/index.md) {api()['packages'][p]}: {about} {len(types_of(p))} types"
             for p, about in LIBRARIES.items()]
    (out / "api" / "index.md").write_text(
        "# API reference\n\n> Every public type of the three C# libraries: signatures, starting values, descriptions, "
        "recipes. Generated from the packages at the versions shown.\n\n"
        f"address: {site}api/<Package>/<Type>.md\n\n" + "\n".join(lines) + "\n", encoding="utf-8")


def recipe_fact(r, site):
    """The recipe's line that says where its types are described, or nothing."""
    found = types_in(r)
    if not found:
        return ""
    return (f"api-reference: {site}api/<Package>/<Type>.md; "
            + "; ".join(f"{package}: {', '.join(names)}" for package, names in found.items()))


# --- HTML, for people -----------------------------------------------------------------------------

def linked_prose(text, names):
    """Escape a description; `code` becomes <code>, and a type on this page becomes a link to it."""
    def code(match):
        shown = match.group(1)
        target = shown.split(".")[0]
        marked = f"<code>{shown}</code>"
        return f'<a href="#{target}">{marked}</a>' if target in names else marked
    paragraphs = re.sub(r"`([^`]+)`", code, html.escape(text, quote=False)).split("\n\n")
    return "</p><p>".join(paragraphs)


def details_html(item, names):
    rows = [f"<li><code>{html.escape(name)}</code>: {linked_prose(text, names)}</li>"
            for name, text in item.get("parameters", {}).items()]
    rows += [f"<li>Returns: {linked_prose(item['returns'], names)}</li>"] if item.get("returns") else []
    rows += [f"<li>Throws <code>{html.escape(e['type'])}</code>: {linked_prose(e['when'], names)}</li>"
             for e in item.get("exceptions", [])]
    out = "<ul>" + "".join(rows) + "</ul>" if rows else ""
    if item.get("remarks"):
        out += f"<p>{linked_prose(item['remarks'], names)}</p>"
    if item.get("example"):
        out += f"<pre><code>{html.escape(item['example'])}</code></pre>"
    return out


def type_html(t, names, uses):
    package, name = t["package"], file_name(t)
    own = {k: v for k, v in t.items() if k != "parameters" or not t["members"]}
    body = [f'<p class="meta">Namespace <code>{html.escape(t["namespace"])}</code>'
            + "".join(f'; its signatures also use <code>{html.escape(namespace)}</code> ({html.escape(", ".join(others))})'
                      for namespace, others in other_namespaces(t).items()) + "</p>",
            f"<pre><code>{html.escape(t['declaration'])}</code></pre>",
            f"<p>{linked_prose(t['summary'], names)}</p>" if t.get("summary") else "", details_html(own, names)]
    for kind, heading in SECTIONS:
        members = [m for m in t["members"] if m["kind"] == kind]
        if not members:
            continue
        body.append(f"<h3>{heading}</h3><dl>")
        for m in members:
            starts = f' <span class="meta">starts as <code>{html.escape(m["default"])}</code></span>' if m.get("default") is not None else ""
            about = f"<p>{linked_prose(m['summary'], names)}</p>" if m.get("summary") else ""
            body.append(f"<dt><code>{html.escape(m['signature'])}</code>{starts}</dt><dd>{about}{details_html(m, names)}</dd>")
        body.append("</dl>")
    using = uses.get((package, name), [])
    if using:
        more = f", and {len(using) - RECIPES_SHOWN} more" if len(using) > RECIPES_SHOWN else ""
        links = ", ".join(f'<a href="../recipes/{r["key"]}.html">{html.escape(r["title"])}</a>' for r in using[:RECIPES_SHOWN])
        body.append(f"<h3>Recipes that use it</h3><p>{links}{more}.</p>")
    about = f'<span class="problem">{linked_prose(first_sentence(t["summary"]), set())}</span>' if t.get("summary") else ""
    return (f'<details class="fold recipe" id="{html.escape(name)}"><summary><span>{html.escape(t["name"])}{about}</span></summary>'
            + "".join(body) + "</details>")


def write_html(out, values, page, index, foldbar):
    uses = recipes_by_type(index)
    (out / "api").mkdir(exist_ok=True)
    for package, about in LIBRARIES.items():
        version = api()["packages"][package]
        types = types_of(package)
        names = {file_name(t) for t in types}
        main = "".join(type_html(t, names, uses) for t in types if not t["isSupporting"])
        supporting = "".join(type_html(t, names, uses) for t in types if t["isSupporting"])
        body = (f'<div class="api"><h1>{package}</h1><p>{html.escape(about)} This page describes version {html.escape(version)}, '
                f'the one the recipes are verified with. Open a type to see its members.</p>{foldbar}'
                f"<h2>Types</h2>{main}<h2>Supporting types</h2><p>The types above name these in their signatures. "
                f"The package ships them without descriptions.</p>{supporting}</div>")
        (out / "api" / f"{package}.html").write_text(
            page(values, f"{package} API reference", f"Every public type and member of {package} {version}. {about}", body, root="../",
                 crumbs='<p class="crumbs"><a href="../contents.html">Contents</a> › <a href="index.html">API reference</a></p>',
                 path=f"api/{package}.html", markdown=f"api/{package}/index.md"), encoding="utf-8")
    cards = "".join(f'<li><a class="part" href="{p}.html">{p}</a><div class="meta">version {html.escape(api()["packages"][p])}, '
                    f'{len(types_of(p))} types</div><p>{html.escape(a)}</p></li>' for p, a in LIBRARIES.items())
    (out / "api" / "index.html").write_text(
        page(values, "API reference", "Every public type and member of the three C# libraries the recipes use.",
             "<h1>API reference</h1><p>The recipes show the libraries at work. Come here when you need a type, a setting or a "
             "method that no recipe shows, or the exact default of one that a recipe leaves alone.</p>"
             f'<ul class="parts">{cards}</ul>', root="../",
             crumbs='<p class="crumbs"><a href="../contents.html">Contents</a></p>', path="api/index.html",
             markdown="api/index.md"), encoding="utf-8")


def recipe_types_html(r):
    """On a C# recipe's page: its types, each a link to its description."""
    links = [f'<a href="../api/{package}.html#{name}"><code>{html.escape(name)}</code></a>'
             for package, names in types_in(r).items() for name in names]
    return f'<p class="types">Types in this recipe: {", ".join(links)}.</p>' if links else ""
