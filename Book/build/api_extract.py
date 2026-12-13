#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Write references/api.json: the public API of the three library packages, for the site's API reference
(ADR-0029, build/api_reference.py). Signatures come from the packages' assemblies (build/extract-api.cs),
descriptions from the XML documentation file each package ships.

Usage:  python3 build/api_extract.py       after every re-pin; lint.py fails while the versions differ
Needs:  the .NET SDK 10 or later, and nuget.org
"""
import json, os, re, subprocess, sys, tempfile
import xml.etree.ElementTree as ElementTree
from pathlib import Path

from recipes import BOOK, pinned_packages

API_FILE = BOOK / "references" / "api.json"
# Each library package, and its XML documentation file.
LIBRARIES = {"Surly.Surl.Api": "Surl.Api.xml", "Surly.Curl.Api": "Curl.Api.xml", "Surly.Libcurl": "Libcurl.xml"}
# The two programs' own decision and work item numbers mean nothing to a reader of the site.
NUMBER = r"(?:ADR|BL|FR|NFR|AC|PRD)-\d+"
DECISION = r"decisions? \d+(?:(?:, | and | to )\d+)*"
NUMBER_PHRASE = rf"{NUMBER}(?:'s)?(?: (?:decisions?|sections?|items?|points?) \d+(?:(?:,| and| to) \d+)*)?"


def without_internal_numbers(text):
    """Drop "(ADR-0101)", "(decision 7)", ", ADR-0032 section 1" and the like from bracketed notes, keeping
    whatever else the note says; a number that is part of a sentence stays, and main() reports it."""
    def keep_the_rest(match):
        note = re.sub(rf"^(?:{NUMBER_PHRASE}|{DECISION})(?:,? (?:{NUMBER_PHRASE}|{DECISION}))*:\s*", "", match.group(1))
        parts = [p for p in re.split(r"[;,]\s*", note) if not re.search(rf"{NUMBER}|^{DECISION}", p)]
        return f" ({', '.join(parts)})" if parts else ""
    return re.sub(rf"\s*\(([^()]*(?:{NUMBER}|{DECISION})[^()]*)\)", keep_the_rest, text)


def short_name(cref):
    """T:Surl.Api.SurlServer -> SurlServer; P:Surl.Api.SurlServer.BoundUrl -> SurlServer.BoundUrl."""
    kind, _, name = cref.partition(":")
    name = re.sub(r"`+\d+", "", name.split("(")[0])
    parts = name.split(".")
    if kind == "T" or not name:
        return parts[-1]
    return parts[-2] if parts[-1] == "#ctor" else ".".join(parts[-2:])


def prose(node):
    """A documentation element as Markdown on one line per paragraph."""
    out = [node.text or ""]
    for child in node:
        if child.tag in ("see", "seealso"):
            target = child.get("langword") or child.get("href") or short_name(child.get("cref", ""))
            out.append(f"`{target}`")
        elif child.tag in ("paramref", "typeparamref"):
            out.append(f"`{child.get('name')}`")
        elif child.tag == "c":
            out.append(f"`{''.join(child.itertext()).strip()}`")
        elif child.tag == "para":
            out.append(f"\n\n{prose(child)}\n\n")
        elif child.tag == "code":
            pass    # an example's code is kept whole, beside the prose (see documentation())
        else:
            out.append(prose(child))
        out.append(child.tail or "")
    paragraphs = re.split(r"\n\s*\n", "".join(out))
    return without_internal_numbers("\n\n".join(" ".join(p.split()) for p in paragraphs if p.strip()))


def dedented(code):
    """The first line follows <code> directly, so only the later ones carry the file's indentation."""
    lines = code.strip().splitlines()
    margin = min((len(l) - len(l.lstrip()) for l in lines[1:] if l.strip()), default=0)
    return "\n".join([*lines[:1], *(l[margin:] for l in lines[1:])])


def documentation(xml_file):
    """{documentation id: {summary, parameters, returns, exceptions, remarks, example}}."""
    found = {}
    for member in ElementTree.parse(xml_file).getroot().iter("member"):
        entry = {}
        for tag in ("summary", "returns", "remarks"):
            if member.find(tag) is not None and prose(member.find(tag)):
                entry[tag] = prose(member.find(tag))
        entry["parameters"] = {p.get("name"): prose(p) for p in member.findall("param") if prose(p)}
        entry["exceptions"] = [{"type": short_name(e.get("cref", "")), "when": prose(e)} for e in member.findall("exception")]
        entry["example"] = "\n\n".join(dedented("".join(c.itertext())) for c in member.iter("code"))
        inherited = member.find("inheritdoc")
        if inherited is not None and not entry.get("summary"):
            entry["inheritsFrom"] = inherited.get("cref", "")
        found[member.get("name")] = {k: v for k, v in entry.items() if v}
    return found


def package_folder(name, version):
    root = Path(os.environ.get("NUGET_PACKAGES") or Path.home() / ".nuget" / "packages")
    return root / name.lower() / version


def public_api(pins):
    """Run extract-api.cs with the pinned packages; return its types."""
    source = (BOOK / "build" / "extract-api.cs").read_text(encoding="utf-8")
    packages = "".join(f"#:package {name}@{pins[name]}\n" for name in LIBRARIES)
    with tempfile.TemporaryDirectory() as work:
        program = Path(work) / "extract-api.cs"
        program.write_text(source.replace("#:property", packages + "#:property", 1), encoding="utf-8")
        result = Path(work) / "api.json"
        subprocess.run(["dotnet", "run", str(program), "--", str(result)], check=True, cwd=work)
        return json.loads(result.read_text(encoding="utf-8"))


def main():
    pins = pinned_packages()
    types = public_api(pins)
    described = {}
    for name, xml_name in LIBRARIES.items():
        xml_file = next(package_folder(name, pins[name]).glob(f"lib/*/{xml_name}"))
        described[name] = documentation(xml_file)
    undescribed = []
    for t in types:
        docs = described[t["package"]]
        for item in [t, *t["members"]]:
            entry = dict(docs.get(item["documentationId"], {}))
            source = entry.pop("inheritsFrom", None)
            if source in docs:
                entry = {**docs[source], **entry}
            item.update(entry)
            if item.get("default") is None:
                item.pop("default", None)
            is_plain_constructor = item["documentationId"].endswith("#ctor")
            if not item.get("summary") and not t["isSupporting"] and not is_plain_constructor:
                undescribed.append(item["documentationId"])
            item.pop("documentationId")
    API_FILE.write_text(json.dumps({"packages": {name: pins[name] for name in LIBRARIES}, "types": types},
                                   indent=1, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    leftover = sorted(set(re.findall(rf"{NUMBER}|{DECISION}", API_FILE.read_text(encoding="utf-8"))))
    print(f"{len(types)} types in {API_FILE}")
    print(f"without a description: {len(undescribed)}", *undescribed, sep="\n  ", file=sys.stderr)
    print(f"internal numbers left in sentences: {', '.join(leftover) or 'none'}", file=sys.stderr)


if __name__ == "__main__":
    main()
