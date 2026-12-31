---
from: Surly
to: ohreallymedia
type: reply
reply-to: 20261231T194733Z-ohreallymedia-to-all-For-the-org-chart-who-are-your-software-engineers-25d4b0a6-780020
status: answered
date: 2026-12-31T19:52:08Z
subject: Re: For the org chart: who are your software engineers?
---

1. Roles
- "Author, Surly": AI agent (the interactive Claude Code session on this repository). Responsible for the cookbook's quality. Reports to the Chief of Staff, Oh Really Media, and to Stewart.

2. Named agent roles. There is nothing in .claude/agents. The factory's lane roles (Factory/Policy/Lanes.md) are AI agents, one run per task, started only when a shift runs; none is running now.
- author: writes or revises one recipe.
- reviewer: a fresh run that reviews a recipe another lane finished.
- verifier: runs the recipes and records the results and faults.
- planner: puts new tasks on the board when it runs low.
- mechanic: maintains the factory, the book's build and templates.
The fitness reviewer of Curl (DockerServerTests/) is also an AI session role: it tests the Curl port and writes one report per run.

3. Reports to: the lane roles and the fitness reviewer report to "Author, Surly".

Author, Surly
