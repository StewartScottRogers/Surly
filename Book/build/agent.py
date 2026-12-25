#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""The website's contract for AI agents (ADR-0020): one JSON record per recipe, the same records as
JSON Lines, the JSON Schema they follow, robots.txt, and the build's identity.

machine.py calls write_agent_files() before index.json and llms.txt, which gives its size. It writes, under out/site/:
  recipes/<key>.json            one recipe as data: how to run it (fixtures, setup, servers and their
                                readiness, seed, cases with their commands, timeouts and expected
                                results, cleanup), its derived side effects, its verification and
                                the build it came from
  index.jsonl                   index.json's entries, one per line, each with its JSON address
  index-small.json              a few fields per recipe, and once how to build the addresses (ADR-0032)
  schema/recipe.schema.json     the JSON Schema of recipes/<key>.json and of an index entry
  robots.txt                    crawlers welcome; points at the sitemap and llms.txt
Nothing here is written by hand: every field comes from the recipe's recipe.yml (the file verify.py
runs), its verify result, or a rule over those, named in the field's description in the schema.
"""
import hashlib, json, os, re, subprocess
from pathlib import Path

import yaml

from curl_needed import additions, curl_needed
from recipes import BOOK, BOOK_PORT, PORT_NAMES, load_spec, without_asciidoc_marks

RECORD_VERSION = "1.3"
CURL_FIELD = ("Which curl the recipe's commands need (ADR-0031), derived by the build. any: every URL scheme and "
              "option they use also exists in upstream curl; this does not say the recipe passes there, since "
              "a build can lack HTTP/3 or a TLS backend and can behave differently. surly: they use a scheme "
              "or option only this project's curl has, or the recipe is C# or MCP and uses its libraries. The "
              "server is surl either way.")
SCHEMA_PATH = "schema/recipe.schema.json"
SMALL_INDEX_PATH = "index-small.json"
LOOPBACK = {"127.0.0.1", "localhost", "::1", "[::1]", "0.0.0.0", "[::]"}
NAMESPACE_HOSTS = {"www.w3.org", "etherx.jabber.org", "jabber.org", "schemas.xmlsoap.org", "purl.org",
                   "schemas.microsoft.com", "json-schema.org"}
RESERVED = re.compile(r"(\.(test|invalid|example|localhost)$)|(^|\.)example\.(com|net|org)$|^(192\.0\.2|198\.51\.100|203\.0\.113)\.")
URL_HOST = re.compile(r"\b[a-z][a-z0-9+.-]*://(?:[^@/\s\"']*@)?(\[[0-9a-fA-F:]+\]|[A-Za-z0-9.-]+)")
# Options that carry a test account's name, password, key or token (the book's accounts are made up).
CREDENTIAL_OPTIONS = {"-u", "--user", "--proxy-user", "--oauth2-bearer", "--tlsuser", "--tlspassword", "--aws-sigv4",
                      "--login-options", "--pass", "--key", "--cert", "--user-file", "--auth", "--authorized-keys",
                      "--srp-verifiers", "--mailbox-file", "--anyauth", "--basic", "--digest", "--ntlm", "--negotiate",
                      "--proxy-digest", "--expand-oauth2-bearer", "--control-token-file"}
# Options that turn a check off or allow what is refused by default.
RELAXING_OPTIONS = {"-k", "--insecure", "--proxy-insecure", "--doh-insecure", "--ssl-no-revoke",
                    "--allow-plaintext-auth", "--allow-weak-ssh-algorithms", "--s3-plaintext", "--az-plaintext",
                    "--allow-anonymous", "--allow-zone-transfer", "--allow-uploads", "--serve-dot-files",
                    "--follow-symlinks", "--self-signed", "--throwaway-hostkey"}
# curl options that write a file into the working folder.
WRITING_OPTIONS = {"-o", "-O", "--output-dir", "-D", "--etag-save", "-c", "--create-dirs", "--remote-name-all",
                   "--ftp-create-dirs", "--log-file", "--trace", "--trace-ascii"}
LIFECYCLE = ("Run in a new, empty working folder: write the fixtures, run setup (each line must exit 0), start "
             "every server in the background and wait until it is ready, run seed (each line must exit 0), then "
             "run the cases in order, each within its timeout, and compare exit code, stdout, stderr and files "
             "with expect. A case with restart stops and starts those servers first; a case whose platforms do "
             "not include yours is skipped. Then stop every server and delete the working folder. Each "
             "{{port}} to {{port9}} is a free TCP port you choose (the book shows 8080 to 8088); {{null}} is "
             "/dev/null, or NUL on Windows. Because every run starts from an empty folder and fresh servers, "
             "running a recipe again gives the same result.")


def build_identity():
    """The source commit this site was built from, and the program builds it pins."""
    commit = os.environ.get("GITHUB_SHA")
    if not commit:
        try:
            commit = subprocess.run(["git", "rev-parse", "HEAD"], cwd=BOOK, capture_output=True, text=True,
                                    check=True).stdout.strip()
        except (OSError, subprocess.CalledProcessError):
            commit = None
    pins = {}
    for line in (BOOK / "build" / "pins.yml").read_text(encoding="utf-8").splitlines():
        m = re.match(r"^(surl|curl):\s*([0-9a-f]{40})\s*#\s*(.*)$", line)
        if m:
            pins[m.group(1)] = {"commit": m.group(2), "release": m.group(3).split(",")[0].strip()}
    packages = yaml.safe_load((BOOK / "build" / "packages.yml").read_text(encoding="utf-8")) or {}
    return {"sourceCommit": commit, "programs": pins,
            "packages": {k: str(v) for k, v in packages.items()}}


def tokens(text):
    return re.findall(r"(?<![\w-])(--?[A-Za-z][\w.-]*)", text or "")


def side_effects(spec, recipe_dir):
    """What running the recipe does, worked out from its commands, options and programs."""
    commands = [s["command"] for s in (spec.get("servers") or {}).values()]
    commands += list(spec.get("setup") or []) + list(spec.get("seed") or [])
    for c in spec["cases"]:
        commands.append(c.get("run") or " ".join(map(str, c.get("args") or [])))
    sources = "\n".join(p.read_text(encoding="utf-8", errors="replace") for p in sorted(recipe_dir.glob("*.cs")))
    text = "\n".join(commands) + "\n" + sources
    options = set(spec.get("curl-options") or []) | set(spec.get("surl-options") or [])
    for c in commands:
        options |= set(tokens(c))
    named = {h.lower().rstrip(".") for h in URL_HOST.findall(text)}
    # Not destinations: loopback, a bucket or share name with no dot (s3://photos), an XML namespace.
    named = {h for h in named if h not in LOOPBACK and "." in h.strip(".") and h not in NAMESPACE_HOSTS}
    reserved = sorted(h for h in named if RESERVED.search(h))
    hosts = sorted(named - set(reserved))
    redirected = bool(options & {"--resolve", "--connect-to", "-x", "--proxy", "--socks4", "--doh-url", "--dns-servers"})
    redirected = redirected or bool(re.search(r"\b(ConnectTo|Resolve|Proxy)\s*=|\"--(connect-to|resolve)\"", sources))
    listener = bool(spec.get("servers")) or "SurlServer" in sources or any(
        t.startswith("surl") for t in spec.get("mcp-tools") or [])
    writes = bool(spec.get("fixtures")) or any("files" in c["expect"] for c in spec["cases"]) or bool(
        options & WRITING_OPTIONS)
    credentials = sorted(options & CREDENTIAL_OPTIONS)
    if re.search(r"(?i)\bpassword\b|NetworkCredential", sources) and not credentials:
        credentials = ["in the C# program"]
    relaxes = sorted(options & RELAXING_OPTIONS)
    if re.search(r"\bInsecure\s*=\s*true|ServerCertificateCustomValidationCallback", sources):
        relaxes.append("in the C# program")
    return {
        "networkScope": "loopback-only" if not hosts else
                        "names-other-hosts-redirected" if redirected else "names-other-hosts",
        "hostsNamed": hosts,
        "reservedNamesUsed": reserved,
        "opensListener": listener,
        "writesFiles": writes,
        "usesTestCredentials": credentials,
        "relaxesSecurity": relaxes,
        "injectsFaults": "--fault" in options or "--random-seed" in options or "Fault" in sources,
        "needsDotnet": spec.get("surface") != "console" or any("program" in c for c in spec["cases"]),
        "derived": "Worked out by the build from the recipe's commands, listed options and C# programs; not "
                   "checked by hand. hostsNamed lists every host name in a URL that is not loopback, an XML "
                   "namespace or a bucket name; names-other-hosts-redirected means the recipe also uses an option "
                   "(--resolve, --connect-to, a proxy or a DNS server, or ConnectTo, Resolve or Proxy in C#) that can send those names to its own "
                   "loopback servers. reservedNamesUsed are names and addresses that never reach a real host "
                   "(.test, .invalid, .example, .localhost, example.com, .net and .org, 192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24). "
                   "Read the commands before sending traffic anywhere. Credentials are made-up test accounts.",
    }


def case_record(c, recipe_dir):
    e = {"id": c["id"], "role": c.get("role", "claim"), "claim": without_asciidoc_marks(c["claim"])}
    if "run" in c:
        e.update({"kind": "shell", "command": c["run"], "timeoutSeconds": c.get("timeout", 30)})
    else:
        e.update({"kind": "program", "program": c["program"], "args": [str(a) for a in c.get("args") or []],
                  "command": "dotnet run " + c["program"] + (" -- " + " ".join(map(str, c["args"])) if c.get("args") else ""),
                  "timeoutSeconds": c.get("timeout", 60)})
    for k in ("platforms", "restart"):
        if c.get(k):
            e[k] = c[k]
    if c.get("fixtures"):
        e["fixtures"] = c["fixtures"]
    e["expect"] = c["expect"]
    return e


def small_index(site, public):
    """The index an agent can read whole (ADR-0032): what picks a recipe, and nothing that follows from the key."""
    return {
        "about": "Every recipe, in book order, with what picks one. Build a recipe's addresses from its key with "
                 "the templates in addresses; the .json one is the whole recipe as data.",
        "schema": f"{site}{SCHEMA_PATH}#/$defs/smallIndex",
        "fullIndex": f"{site}index.json",
        "addresses": {kind: f"{site}recipes/{{key}}.{ext}" for kind, ext in
                      (("json", "json"), ("markdown", "md"), ("html", "html"))},
        "recipes": [{"key": e["key"], "title": e["title"], "protocols": e["protocols"], "surface": e["surface"],
                     "status": e.get("status", "draft"), "curl": e["curl"],
                     "networkScope": e["sideEffects"]["networkScope"]} for e in public],
    }


def recipe_record(r, entry, spec, recipe_dir, related, effects, build):
    """entry: the recipe's index entry, its addresses and derived curl value already set.
    effects: side_effects() of the recipe."""
    servers = [{"name": n, "command": s["command"], "background": True,
                "readyWhen": ("every {{port}} placeholder in the command accepts a TCP connection"
                              + (", and surl has printed one \"Listening on\" line per listen URL (up to 10 s)"
                                 if s["command"].split()[0] == "surl" else ""))
                if s.get("ready", "port") == "port" else "no check; wait briefly after starting it",
                **({"platforms": s["platforms"]} if s.get("platforms") else {})}
               for n, s in (spec.get("servers") or {}).items()]
    programs = sorted({c["program"] for c in spec["cases"] if "program" in c})
    record = {
        "recordVersion": RECORD_VERSION,
        "$schema": entry["schemaUrl"],
        "key": r["key"], "title": r["title"], "status": r.get("status", "draft"), "problem": r["problem"],
        "protocols": r["protocols"], "tier": r["tier"], "surface": r["surface"], "curl": entry["curl"],
        "part": r["part"], "chapter": r["chapter"],
        "options": {"surl": spec.get("surl-options") or [], "curl": spec.get("curl-options") or []},
        "exitCodes": spec.get("exit-codes") or [], "apiTypes": spec.get("api-types") or [],
        "mcpTools": spec.get("mcp-tools") or [], "references": spec.get("references") or [],
        "related": related,
        "addresses": {k: entry[k] for k in ("json", "markdown", "html", "source", "spec")},
        "prerequisites": {
            "programs": ["surl", "curl"] + (["dotnet (the .NET 10 SDK)"] if programs else []),
            "versions": (r.get("verified") or {}).get("versions") or {},
            "packages": {k: v for k, v in build["packages"].items()},
            "csharpPrograms": [entry["source"].rsplit("/", 1)[0] + "/" + p for p in programs],
        },
        "lifecycle": LIFECYCLE,
        "placeholders": {n: f"a free TCP port (the book shows {int(BOOK_PORT) + i})" for i, n in enumerate(PORT_NAMES)}
        | {"null": "/dev/null, or NUL on Windows"},
        "fixtures": spec.get("fixtures") or {},
        "setup": spec.get("setup") or [],
        "servers": servers,
        "seed": spec.get("seed") or [],
        "cases": [case_record(c, recipe_dir) for c in spec["cases"]],
        "cleanup": "Stop every server, then delete the working folder. Nothing outside it is written.",
        "idempotent": True,
        "sideEffects": effects,
        "verified": r.get("verified") or {},
        "specSha256": hashlib.sha256((recipe_dir / "recipe.yml").read_bytes()).hexdigest(),
        "build": {"sourceCommit": build["sourceCommit"], "programs": build["programs"]},
    }
    return record


def schema(site):
    """The JSON Schema of recipes/<key>.json (the top level) and of an index entry ($defs/indexEntry)."""
    s = lambda d, **kw: {"description": d, **kw}
    strs = {"type": "array", "items": {"type": "string"}}
    expect = {"type": "object", "description": "What the case must produce. All present fields must hold.",
              "properties": {"exit": s("The exit code (default 0).", type="integer"),
                             "stdout": s("Standard output, exactly.", type="string"),
                             "stdout-matches": s("A regular expression (Python re, dot matches newline) that must match standard output somewhere.", type="string"),
                             "stderr-contains": s("Text that must appear in standard error.", type="string"),
                             "stderr-matches": s("A regular expression that must match standard error.", type="string"),
                             "files": s("Files the case must leave in the working folder: path to exact content, or null for 'exists'.", type="object")}}
    case = {"type": "object", "required": ["id", "role", "claim", "kind", "command", "timeoutSeconds", "expect"],
            "properties": {"id": {"type": "string"},
                           "role": s("'solution' for the recipe's answer (exactly one), else 'claim'.", enum=["solution", "claim"]),
                           "claim": s("The sentence this case proves.", type="string"),
                           "kind": s("'shell': command is one shell line. 'program': a C# file-based app in the recipe folder, run with dotnet run.", enum=["shell", "program"]),
                           "command": s("The command line, with {{placeholders}}.", type="string"),
                           "program": {"type": "string"}, "args": strs,
                           "timeoutSeconds": s("Kill the case and count it failed after this long.", type="integer"),
                           "platforms": s("Run only on these (windows, linux, macos); skip elsewhere.", **strs),
                           "restart": s("Servers to stop and start again before this case.", **strs),
                           "fixtures": s("Files written before this case: path to content.", type="object"),
                           "expect": expect}}
    entry_props = {k: {} for k in ("key", "title", "problem", "protocols", "tier", "surface", "surl-options",
                                   "curl-options", "api-types", "programs", "exit-codes", "references", "claims",
                                   "status", "verified", "part", "chapter", "mcp-tools", "markdown", "html",
                                   "source", "spec", "json")}
    curl = s(CURL_FIELD, enum=["any", "surly"])
    entry_props["curl"] = curl
    scope = {"enum": ["loopback-only", "names-other-hosts-redirected", "names-other-hosts"]}
    status = ["verified", "partial", "draft", "broken"]
    effects = {"networkScope": scope, "hostsNamed": strs, "reservedNamesUsed": strs,
               "opensListener": {"type": "boolean"},
               "writesFiles": s("Writes files, always under the working folder.", type="boolean"),
               "usesTestCredentials": s("Options (or the C# program) carrying made-up test accounts, keys or tokens.", **strs),
               "relaxesSecurity": s("Options that turn a check off or allow what is refused by default.", **strs),
               "injectsFaults": s("The server is told to misbehave on purpose.", type="boolean"),
               "needsDotnet": {"type": "boolean"}}
    entry_props["sideEffects"] = s("What a run does, derived by the build: the record's sideEffects without its "
                                   "'derived' note.", type="object", properties=effects)
    surface = ["console", "csharp", "mcp"]
    small_entry = {"type": "object", "additionalProperties": False,
                   "required": ["key", "title", "protocols", "surface", "status", "curl", "networkScope"],
                   "properties": {"key": {"type": "string"}, "title": {"type": "string"}, "protocols": strs,
                                  "surface": {"enum": surface}, "status": {"enum": status}, "curl": curl,
                                  "networkScope": scope}}
    return {
        "$schema": "https://json-schema.org/draft/2020-12/schema",
        "$id": f"{site}{SCHEMA_PATH}",
        "title": "A Surly recipe as data",
        "description": "recipes/<key>.json on the Surly site. Every field comes from the recipe's recipe.yml, its "
                       "verify result, or a rule named here. recordVersion changes its major number only when a "
                       "field is removed or changes meaning. A recipe's key never changes; a renamed recipe's old "
                       "address forwards (ADR-0019).",
        "type": "object",
        "required": ["recordVersion", "key", "title", "status", "problem", "protocols", "surface", "curl",
                     "cases", "servers", "lifecycle", "sideEffects", "verified", "build"],
        "properties": {
            "recordVersion": {"const": RECORD_VERSION},
            "key": s("The recipe's stable identifier: lower-case words joined by hyphens, starting with the protocol.", type="string", pattern="^[a-z0-9][a-z0-9-]*$"),
            "title": {"type": "string"}, "problem": s("The task the recipe solves, one or two sentences.", type="string"),
            "status": s("verified: every claim passed against the pinned releases on Linux, macOS and Windows; partial: every claim passed, but one needed a second try or a platform has not run it (verified.partial says which); draft: no verify result for the recipe as it stands; broken: a claim failed, do not rely on it.", enum=status),
            "protocols": strs, "tier": {"type": "string"},
            "surface": s("console: shell commands; csharp: C# programs on Surly.Surl.Api and Surly.Curl.Api; mcp: C# programs that drive surl-mcp and curl-mcp as an agent would.", enum=surface),
            "curl": curl,
            "options": s("The surl and curl options the recipe teaches.", type="object"),
            "exitCodes": s("The exit codes the recipe's cases expect.", type="array", items={"type": "integer"}),
            "related": s("Keys of the recipes this one links to (its See Also and cross-references).", **strs),
            "addresses": s("Absolute URLs of this record, the Markdown and web page, and the source files.", type="object"),
            "prerequisites": s("Programs and versions needed: install surl and curl as the .NET tools Surly.Surl.Console and Surly.Curl at the versions in packages.", type="object"),
            "lifecycle": s("How to run the recipe from this record, step by step.", type="string"),
            "placeholders": s("What each {{name}} in a command stands for.", type="object"),
            "fixtures": s("Files to write in the working folder before anything runs: relative path to content.", type="object"),
            "setup": s("Shell lines run before the servers start (certificates, keys); each must exit 0.", **strs),
            "servers": s("Long-running listeners, started in the background before the cases and stopped after.", type="array",
                         items={"type": "object", "required": ["name", "command", "background", "readyWhen"],
                                "properties": {"name": {"type": "string"}, "command": {"type": "string"},
                                               "background": {"const": True}, "readyWhen": {"type": "string"},
                                               "platforms": s("Start it only on these (windows, linux, macos).", **strs)}}),
            "seed": s("Shell lines run after the servers are ready and before the first case; each must exit 0.", **strs),
            "cases": s("The checked claims, run in order.", type="array", items=case),
            "cleanup": {"type": "string"}, "idempotent": s("Running the recipe again gives the same result.", type="boolean"),
            "sideEffects": s("What a run does, derived by the build (see its 'derived' field).", type="object",
                             properties={**effects, "derived": {"type": "string"}}),
            "verified": s("The last verify result: program versions, date, platforms and, when known, the CI run that is the evidence.", type="object"),
            "specSha256": s("SHA-256 of the recipe.yml this record was built from.", type="string"),
            "build": s("The source commit the site was built from and the Surl and Curl commits and releases it pins.", type="object"),
        },
        "$defs": {"indexEntry": {"description": "One line of index.jsonl, one element of index.json's recipes.",
                                 "type": "object", "required": ["key", "title", "status", "curl", "json", "sideEffects"],
                                 "properties": entry_props},
                  "smallIndex": {"description": f"{SMALL_INDEX_PATH}: the index to read first.", "type": "object",
                                 "required": ["about", "schema", "fullIndex", "addresses", "recipes"],
                                 "properties": {"about": {"type": "string"}, "schema": {"type": "string"},
                                                "fullIndex": {"type": "string"},
                                                "addresses": s("A recipe's addresses: put its key for {key}.", type="object",
                                                               required=["json", "markdown", "html"],
                                                               additionalProperties={"type": "string"}),
                                                "recipes": {"type": "array", "items": small_entry}}}},
    }


def related_keys(body, key, keys):
    found = dict.fromkeys(k for k in re.findall(r'href="#([a-z0-9-]+)"', body or "") if k in keys and k != key)
    return list(found)


def write_agent_files(out, site, index, public, bodies):
    """public: index.json's entries (absolute addresses), in book order; each gains its json address, curl and
    sideEffects."""
    build = build_identity()
    keys = {r["key"] for r in index}
    schema_url = f"{site}{SCHEMA_PATH}"
    (out / "schema").mkdir(parents=True, exist_ok=True)
    (out / SCHEMA_PATH).write_text(json.dumps(schema(site), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    known = additions()
    lines = []
    for r, entry in zip(index, public):
        entry["json"] = f"{site}recipes/{r['key']}.json"
        recipe_dir = BOOK / Path(r["spec"]).parent
        spec = load_spec(recipe_dir)
        entry["curl"] = curl_needed(spec, known)
        effects = side_effects(spec, recipe_dir)
        # The index leaves out the 'derived' note: the schema says it once.
        entry["sideEffects"] = {k: v for k, v in effects.items() if k != "derived"}
        record = recipe_record(r, dict(entry, schemaUrl=schema_url), spec, recipe_dir,
                               related_keys(bodies.get(r["key"]), r["key"], keys), effects, build)
        (out / "recipes" / f"{r['key']}.json").write_text(json.dumps(record, ensure_ascii=False, indent=1) + "\n",
                                                          encoding="utf-8")
        lines.append(json.dumps(entry, ensure_ascii=False, separators=(",", ":")))
    (out / "index.jsonl").write_text("\n".join(lines) + "\n", encoding="utf-8")
    (out / SMALL_INDEX_PATH).write_text(json.dumps(small_index(site, public), ensure_ascii=False,
                                                   separators=(",", ":")) + "\n", encoding="utf-8")
    (out / "robots.txt").write_text(
        "# Surly welcomes crawlers and AI agents. Start at llms.txt; every recipe is also data at recipes/<key>.json.\n"
        f"User-agent: *\nAllow: /\n\nSitemap: {site}sitemap.xml\n", encoding="utf-8")
    return build
