# Surly: The Surl and Curl Cookbook

*Released, updated 2027-01-02. Stewart Rogers. Oh Really Media.*

**Network documentation that proves its claims.** 1,264 executable recipes · 0 of them verified.

Every recipe is a test that runs: a surl that listens, a curl that talks to it, and the observed result printed beside each claim. The claims are checked against the current builds of the open-source programs they describe, and the same recipes are read by people, run as test cases and looked up by AI agents.

## One recipe, three readers

The same recipe is documentation, a test and an AI's source.

- **People:** a problem → the recipe → why it works.
- **AI agents:** a key, protocol, option or exit code → llms.txt, then index-small.json or index.json → one recipe, as Markdown.
- **Tests:** the recipe's specification → a `surl` and a `curl`, run → the observed result, printed beside each claim.

## A book and a corpus

The book is recipes to read, simple to hard. The corpus is the same 1,264 recipes as executable protocol cases: point `SURLY_CURL` or `SURLY_SURL` at another build and run `verify.py`, and every case passes or shows where that build differs. It serves developers, protocol implementers, testers, AI agents, educators and tool authors.

## What it is

Every recipe puts a `surl` that listens face to face with a `curl` that talks to it, as two commands, as a C# program, or as an AI agent driving both. [Surl](https://github.com/StewartScottRogers/Surl) is the server-side mate of curl, built to answer every scheme curl can request; [Curl](https://github.com/StewartScottRogers/Curl) is a drop-in replacement for the curl command-line tool. Both are open source, both written in C# on .NET 10 as a matched pair, so each recipe shows a protocol conversation from both ends.

- **Recipes that run.** A recipe is an executable specification. Every claim the text makes is a test case run against the two programs, and the book prints the result beside the claim.
- **Simple to hard.** Ordered by difficulty, not by protocol. Open at any page; each recipe stands alone.

## How it is made

Surl, Curl, their NuGet packages, this book and its website are created, maintained and extended in dark factories: unattended production lines operated by Claude agents, with Stewart Rogers setting the direction.

Written and checked with AI agents following a published method: every recipe passes three checks (shape, truth, review), and the author decides what is published. Every decision and its reasons are in the repository.

## The author

**Stewart Rogers**, Principal Software Engineer, thirty years on the Microsoft stack. Author of Curl and Surl, both built with the AI-assisted process he designed. https://github.com/StewartScottRogers

Landing page: https://surly.ohreallymedia.com/ · Source: https://github.com/StewartScottRogers/Surly

Copyright (c) 2026 Stewart Rogers. Text CC BY-ND 4.0; example code Apache 2.0.
