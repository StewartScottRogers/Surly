#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Which curl a recipe's commands need: "any" or "surly" (ADR-0031).

  python3 build/curl_needed.py           rewrite build/curl-additions.yml from the pinned curl
                                         (SURLY_CURL, else curl on PATH); run it at every re-pin
  python3 build/curl_needed.py --list    every recipe marked any, one key per line

curl-additions.yml holds what the pinned curl has beyond upstream curl, read from the program itself:
the schemes and options `curl --extended-help` lists, the options `curl --help all` marks
"(Curl only)", and the upstream schemes on the Protocols line of `curl --version`. The options of
references/protocols.yml's curl features are added when a recipe is classified.
"""
import os, re, shlex, shutil, subprocess, sys

import yaml

from recipes import BOOK, pinned_packages, recipes

ADDITIONS = BOOK / "build" / "curl-additions.yml"
# Proxy URL schemes upstream curl takes with -x; `curl --version` does not list them.
PROXY_SCHEMES = {"socks4", "socks4a", "socks5", "socks5h"}
SCHEME = re.compile(r"^(?:--[\w.-]+=)?([A-Za-z][A-Za-z0-9+.-]*)://")
OPERATORS = set("|&;()<>")


def read_from(curl):
    """The additions of the curl at this path, as curl-additions.yml holds them."""
    def output(*args):
        return subprocess.run([curl, *args], capture_output=True, encoding="utf-8", errors="replace", check=True).stdout

    extended, version = output("--extended-help"), output("--version")
    schemes, options = set(), {"--extended-help"}
    for line in extended.splitlines():
        found = re.search(r"Schemes: (.*?)\. Options: (.*)\.$", line)
        if found:
            schemes |= {s.strip() for s in found.group(1).split(",")} - {"none"}
            options |= set(re.findall(r"--[A-Za-z][\w-]*", found.group(2)))
    for line in output("--help", "all").splitlines():
        if "(Curl only)" in line:
            options |= set(re.findall(r"(?<![\w-])--[A-Za-z][\w-]*", line))
    upstream = re.search(r"^Protocols:\s*(.*)$", version, re.M).group(1).split()
    if not schemes or not upstream:
        sys.exit(f"{curl}: no additions or no Protocols line; is it this project's curl?")
    return {"schemes": sorted(schemes), "options": sorted(options), "upstream-schemes": sorted(upstream)}


def additions():
    """curl-additions.yml, refused when it was not made from the pinned Surly.Curl."""
    data = yaml.safe_load(ADDITIONS.read_text(encoding="utf-8"))
    pinned = pinned_packages().get("Surly.Curl")
    if data["version"] != pinned:
        sys.exit(f"{ADDITIONS.name} was made from Surly.Curl {data['version']}, but {pinned} is pinned: source "
                 ".rel/pN/env.sh and run python3 Book/build/curl_needed.py")
    features = yaml.safe_load((BOOK / "references" / "protocols.yml").read_text(encoding="utf-8"))["protocols"]
    return {"schemes": set(data["schemes"]),
            "options": set(data["options"]) | {o for p in features for o in p.get("options") or []},
            "upstream-schemes": set(data["upstream-schemes"]) | PROXY_SCHEMES}


def words_of(command):
    """A shell line's words, with each operator a word of its own."""
    lexer = shlex.shlex(command.replace("\\\n", " ").replace("\n", " ; "), posix=True, punctuation_chars=True)
    lexer.whitespace_split = True
    try:
        return list(lexer)
    except ValueError:  # an unclosed quote: read it unquoted rather than not at all
        return command.split()


def curl_arguments(command):
    """The arguments of every curl command in a shell line, including one inside "$(...)"."""
    found, inside_curl = [], False
    for word in words_of(command):
        if word and set(word) <= OPERATORS:
            inside_curl = False
        elif "$(curl " in word:
            found += curl_arguments(word[word.index("$(curl ") + 2:].rstrip(")"))
        elif word == "curl":
            inside_curl = True
        elif inside_curl:
            found.append(word)
    return found


def config_arguments(arguments, fixtures):
    """The words of each -K config file the recipe writes itself, as if they were on the command line."""
    found = []
    for flag, path in zip(arguments, arguments[1:]):
        if flag in ("-K", "--config") and path in fixtures:
            for line in str(fixtures[path]).splitlines():
                setting = re.match(r"^\s*(?:--)?([A-Za-z][\w.-]*)\s*(?:[=:\s]\s*(.*))?$", line)
                if setting:
                    found += [f"--{setting.group(1)}", (setting.group(2) or "").strip().strip('"')]
    return found


def reasons(spec, known):
    """Why the recipe needs this project's curl; an empty list means an ordinary curl has all it uses."""
    if spec.get("surface", "console") != "console":
        return [f"a {spec['surface']} recipe: it uses Surly's own libraries, not a curl command"]
    if any("program" in c for c in spec["cases"]):
        return ["a C# program: it uses Surly's own libraries, not a curl command"]
    fixtures = dict(spec.get("fixtures") or {})
    for c in spec["cases"]:
        fixtures.update(c.get("fixtures") or {})
    commands = list(spec.get("setup") or []) + list(spec.get("seed") or []) + [c["run"] for c in spec["cases"]]
    found = set()
    for command in commands:
        arguments = curl_arguments(command)
        for argument in arguments + config_arguments(arguments, fixtures):
            if scheme := SCHEME.match(argument):
                name = scheme.group(1).lower()
                if name not in known["upstream-schemes"]:
                    found.add(f"{name}://")
            if argument.startswith("--"):
                option = argument.split("=", 1)[0]
                plain = re.sub(r"^--(?:expand-|no-)", "--", option)
                if option in known["options"] or plain in known["options"]:
                    found.add(option)
    return sorted(found)


def curl_needed(spec, known):
    return "surly" if reasons(spec, known) else "any"


def main():
    if "--list" in sys.argv[1:]:
        known = additions()
        for *_, spec in recipes():
            if curl_needed(spec, known) == "any":
                print(spec["key"])
        return
    curl = os.environ.get("SURLY_CURL") or shutil.which("curl")
    if not curl:
        sys.exit("curl not found: source .rel/pN/env.sh")
    data = {"version": pinned_packages()["Surly.Curl"], **read_from(curl)}
    ADDITIONS.write_text(
        "# Copyright (c) 2026 Stewart Rogers. Apache License 2.0.\n"
        "# Written by build/curl_needed.py from the pinned curl (ADR-0031). Never edit by hand.\n"
        + yaml.safe_dump(data, sort_keys=False), encoding="utf-8", newline="\n")
    print(f"{ADDITIONS.name}: Surly.Curl {data['version']}, {len(data['schemes'])} schemes, "
          f"{len(data['options'])} options")


if __name__ == "__main__":
    main()
