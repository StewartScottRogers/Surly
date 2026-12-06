#!/usr/bin/env python3
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
"""Colour the code in the website's recipe pages when the site is built (ADR-0021), so a page needs
no script to show it: C#, shell, PowerShell, JSON, YAML, C and awk. Plain-text blocks (program
output, files) stay as they are.

Asciidoctor writes each listing as <code class="language-<lang> hljs" data-lang="<lang>">; this
replaces the text inside with Pygments' token spans (short class names: k keyword, s string,
c comment, m number, nc class, nf function, ...). site/surly.css gives them the book's colours.
The Markdown and JSON copies for agents are made from the uncoloured HTML.
"""
import html
import re
import sys

try:
    from pygments import highlight as pygmentize
    from pygments.formatters import HtmlFormatter
    from pygments.lexers import get_lexer_by_name
except ImportError:                    # CI installs it (book.yml); a local build without it stays plain
    pygmentize = None

# Asciidoctor's language name to Pygments' lexer; a language not listed is left plain.
LEXERS = {"csharp": "csharp", "shell": "bash", "sh": "bash", "bash": "bash", "powershell": "powershell",
          "json": "json", "yaml": "yaml", "c": "c", "awk": "awk"}
CODE = re.compile(r'(<code class="language-([a-z]+) hljs" data-lang="[a-z]+">)(.*?)(</code>)', re.S)
DIRECTIVE = re.compile(r"^#:(package|sdk|project|property)\b")
_warned = False
_cache = {}


def lexer(lang):
    if lang not in _cache:
        _cache[lang] = get_lexer_by_name(LEXERS[lang], stripnl=False, ensurenl=False)
    return _cache[lang]


def spans_of(source, lang):
    """Pygments' spans for source, ending in a newline only if source does."""
    spans = pygmentize(source, lexer(lang), HtmlFormatter(nowrap=True))
    if not source.endswith("\n") and spans.endswith("\n"):
        spans = spans[:-1]
    return spans


def colour(body):
    """body: rendered HTML. Returns it with every listing in a known language coloured."""
    global _warned
    if pygmentize is None:
        if not _warned:
            print("warning: Python has no pygments, so code on the site is not coloured (CI colours it)",
                  file=sys.stderr)
            _warned = True
        return body

    def one(m):
        start, lang, text, end = m.groups()
        if lang not in LEXERS or "<" in text:      # markup inside (callouts) is left alone
            return m.group(0)
        source = html.unescape(text)
        if lang != "csharp":
            return start + spans_of(source, lang) + end
        # A file-based app's #:package, #:sdk and #:project lines are directives the C# lexer does
        # not know: colour them as preprocessor lines and the code between them as C#.
        out, chunk = [], []
        for line in source.splitlines(keepends=True):
            if DIRECTIVE.match(line):
                if chunk:
                    out.append(spans_of("".join(chunk), lang))
                    chunk = []
                body = line.rstrip("\r\n")
                out.append(f'<span class="cp">{html.escape(body, quote=False)}</span>' + line[len(body):])
            else:
                chunk.append(line)
        if chunk:
            out.append(spans_of("".join(chunk), lang))
        return start + "".join(out) + end

    return CODE.sub(one, body)
