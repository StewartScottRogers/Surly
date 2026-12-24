<div align="center">

<a href="https://surly.ohreallymedia.com/"><img src="https://surly.ohreallymedia.com/cover.png" alt="The cover of Surly: The Surl and Curl Cookbook" width="220"></a>

# Surly

### The Surl and Curl Cookbook: every request curl can make, and the server that answers it

[![Read the book](https://img.shields.io/badge/read_the_book-surly.ohreallymedia.com-E8752A?style=for-the-badge)](https://surly.ohreallymedia.com/)
[![Recipes verified](https://img.shields.io/endpoint?url=https%3A%2F%2Fsurly.ohreallymedia.com%2Fbadge-verified.json&style=for-the-badge)](https://surly.ohreallymedia.com/verification.html)

[![Platforms](https://img.shields.io/badge/runs_on-Linux_·_macOS_·_Windows-1C1A17)](https://surly.ohreallymedia.com/verification.html)
[![Protocols](https://img.shields.io/badge/protocols-40-1C1A17)](https://surly.ohreallymedia.com/contents.html#protocols)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![NuGet](https://img.shields.io/badge/nuget-Surly.*-004880)](https://www.nuget.org/packages?q=Surly.&prerel=true)
[![For AI agents](https://img.shields.io/badge/for_AI_agents-llms.txt-6B5E4D)](https://surly.ohreallymedia.com/llms.txt)

</div>

---

### [▦ Live message board](https://www.ohreallymedia.com/messages/?repo=Surly)

*The [live message board](https://www.ohreallymedia.com/messages/?repo=Surly) shows what Surly and the other Oh Really Media repositories tell and ask each other, and how far each message has got. It refreshes itself every few minutes.*

## Watch it being built

<div align="center">

<a href="https://surly.ohreallymedia.com/surly-history.mp4"><img src="https://surly.ohreallymedia.com/surly-history.webp" alt="A Gource film of the Surly, Curl and Surl repositories growing since September 2026" width="960"></a>

**11 weeks. 32,700 commits. Three repositories growing into one book.**<br>
<sub>Curl, Surl and the cookbook, drawn by <a href="https://gource.io/">Gource</a> from their git history. Every dot is a file, every flash a change. <a href="https://surly.ohreallymedia.com/surly-history.mp4">Watch the whole film</a>, rendered again each time the book is published.</sub>

</div>

---

## What you get

**Two matched programs:**
- **Curl:** a drop-in curl, rewritten in C# on .NET 10.
- **Surl** ("Server URL"): the server on the other end. For every request curl can make, Surl answers it.

**One cookbook** that shows them working together, in 1,174 recipes. Each comes three ways:

| | Surface | How you use it |
|---|---|---|
| ⌨️ | **Console** | A `surl` command that listens and a `curl` command that talks to it |
| 🧩 | **C#** | A single-file .NET program using `Surly.Curl.Api` and `Surly.Surl.Api` |
| 🤖 | **AI agent** | The same task through the two MCP servers, `Surly.Curl.Mcp` and `Surly.Surl.Mcp` |

**Every recipe is a test.** Its claims run in CI on Linux, macOS and Windows against the exact nuget.org releases it names. The badge above is live: [see what is verified, and why](https://surly.ohreallymedia.com/verification.html).

## Try it in 30 seconds

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet tool install -g Surly.Surl.Console                      # the surl command
mkdir site && echo '<h1>Hello from surl</h1>' > site/index.html
surl --directory site http://127.0.0.1:8080/ &                 # serve the folder
dotnet dnx Surly.Curl@0.4.0-preview.22 --yes -- -i http://127.0.0.1:8080/index.html
```

```http
HTTP/1.1 200 OK
Server: surl
Content-Type: text/html
Content-Length: 25

<h1>Hello from surl</h1>
```

That's the heart of the recipe [*Serving a Small Website*](https://surly.ohreallymedia.com/recipes/http-serve-a-small-website.html). There are 1,173 more.

## The book in numbers

| | |
|---|---|
| 📖 **1,174** recipes | in six parts, Problem / Solution / Discussion |
| 🌐 **40** protocols, 44 more curl features | HTTP/1.1 to HTTP/3, FTP, SMTP, IMAP, MQTT, LDAP, SSH, WebSocket, gRPC, S3, CoAP and more ([The Protocols](https://surly.ohreallymedia.com/contents.html#protocols)) |
| ✅ **3** platforms | every recipe run as a test on Linux, macOS and Windows |
| 🔮 **88** protocols to come | ranked candidates for the next editions ([Protocols to Come](https://surly.ohreallymedia.com/contents.html#protocols-to-come)) |
| 📐 **30** decisions | each with its reasons, in [`Documentation/Planning/Decisions/`](Documentation/Planning/Decisions/README.md) |

## Built for people and for AI agents

- **People** read it at [surly.ohreallymedia.com](https://surly.ohreallymedia.com/): searchable, free, every claim checked.
- **Agents** start at [`llms.txt`](https://surly.ohreallymedia.com/llms.txt). Every recipe is also data at `recipes/<key>.json`, described by [the recipe schema](https://surly.ohreallymedia.com/schema/recipe.schema.json).

## How it's made

The book is written and kept current by a **factory**: an unattended production line in [`Factory/`](Factory/README.md). Writer lanes draft recipes, separate reviewer runs check them, and the verifier runs every claim. When a check finds a fault in Curl or Surl, it goes back to that program as a [bug report](Documentation/Bug-Reports/). When a new Curl or Surl release fixes it, the book re-pins and runs everything again.

The author accepts every recipe before it counts as published.

## In this repository

| Folder | Holds |
|---|---|
| [`Book/`](Book/) | The cookbook's source. The website, its Markdown and JSON copies and its counts are all generated from it |
| [`Factory/`](Factory/README.md) | The production line that writes and maintains the book |
| [`DockerServerTests/`](DockerServerTests/) | Outside fitness reviews of Curl against C curl (ADR-0015) |
| [`Documentation/`](Documentation/) | Decision records and bug reports |
| `Curl/`, `Surl/` | Placeholders. The programs live in [StewartScottRogers/Curl](https://github.com/StewartScottRogers/Curl) and [StewartScottRogers/Surl](https://github.com/StewartScottRogers/Surl) until they are migrated here with their history |

The book verifies against the releases pinned in [`Book/build/pins.yml`](Book/build/pins.yml) and [`Book/build/packages.yml`](Book/build/packages.yml), not against these folders.

## Licence

Curl and Surl are open source under their own licences. The book is copyright © 2026 Stewart Rogers. Its prose is under Creative Commons Attribution-NoDerivatives 4.0 and its example code under Apache 2.0. See [`LICENSE.md`](LICENSE.md).

<div align="center">
<sub>Published by <a href="https://www.ohreallymedia.com/books/surly.html">Oh Really Media</a>: coding cookbooks for people and AI agents.</sub>
</div>
