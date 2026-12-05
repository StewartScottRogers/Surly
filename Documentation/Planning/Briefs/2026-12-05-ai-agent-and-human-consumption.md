# Surly: AI Agent and Human Consumption Action Brief

**Purpose:** Actionable design input for the Surly Dark Factory  
**Authority:** Non-normative design review input  
**Disposition:** Review, challenge, accept/reject, design, test, and implement through the project's normal architectural process

## Mission

Review Surly as both:

1. a human-oriented cookbook for understanding and using curl; and
2. a machine-oriented operational knowledge base that AI agents can discover, execute, validate, and use for recovery.

Do not treat this document as a specification that must be implemented verbatim. Treat it as an independent architectural review. Inspect the current repository, recipe model, ADRs, Factory implementation, generation pipeline, tests, validation rules, and publishing process before proposing changes.

A proposal that duplicates existing behavior, creates a second source of truth, weakens executable verification, or conflicts with an existing architectural decision should be challenged or rejected.

## Current Surly Model Observed

The published Surly site presents the project as an executable cookbook in which a Surl listener and Curl client are paired and claims are checked by tests. Recipes can be approached as console commands, C# programs, or agent-driven interactions. The site also describes an index organized by recipe key, problem, protocol, option, and exit code, with the intent that an AI can locate the relevant recipe rather than consume the whole book.

This is the key architectural opportunity: Surly need not merely be documentation that an AI can read. Its tested recipes can become machine-navigable operational knowledge for Curl while remaining a human-readable cookbook.

## Architectural Principle

Consider this proposition during the review:

> Surly is executable Curl knowledge that is also readable as a book.

The human and machine representations should remain projections of the same canonical, tested recipe knowledge. Machine-oriented improvements should not introduce independent copies of recipe truth.

## Three Consumption Modes

Evaluate Surly against three distinct modes rather than only two audiences.

### 1. Human learning

A person asks: "How do I do this with curl?"

The recipe should quickly communicate:

- the problem;
- the simplest useful solution;
- the observed result;
- why the command works;
- deeper protocol or option behavior when desired;
- related recipes for further exploration.

Use progressive disclosure so that verification detail does not obscure the immediate solution.

### 2. AI knowledge retrieval

An agent asks: "Which Curl operation correctly accomplishes this intent?"

Preferred behavior:

```text
user intent
    |
    v
capability / problem
    |
    v
protocol / option / condition
    |
    v
specific recipe
```

The agent should retrieve the smallest authoritative unit needed instead of loading the entire book.

### 3. AI execution and evaluation

An agent asks: "Perform this operation and determine whether it behaved correctly."

Surly's paired client/server model can potentially support:

```text
intent
  |
  v
select recipe
  |
  v
check prerequisites and effects
  |
  v
execute Curl against Surl
  |
  v
observe client + server evidence
  |
  v
compare with tested expectations
  |
  +--> success
  |
  +--> diagnose / recover
```

This third mode should be evaluated as a first-class capability, not assumed from ordinary documentation retrieval.

# Proposals to Review

## Proposal 1: Treat a recipe as an AI-discoverable skill

Evaluate whether the canonical recipe model contains enough structured semantics for an agent to determine:

- stable recipe identity;
- intent/problem addressed;
- protocol;
- inputs;
- relevant Curl options;
- prerequisites;
- command or operation;
- expected outcome;
- observed/tested outcome;
- exit behavior;
- failure modes;
- verification state;
- related recipes.

Do not introduce a separate hand-maintained skill definition if the information can be generated from the existing canonical recipe representation.

Conceptually, an agent should be able to understand a recipe as:

```yaml
id: http.choose-version
intent:
  - choose an HTTP version
protocol: HTTP
inputs:
  - url
options:
  - --http1.1
  - --http2
expected: ...
verification: ...
related: ...
```

The exact schema is for the Factory/design process to determine.

## Proposal 2: Generate a compact machine-readable catalog

Evaluate generating a stable catalog such as:

```text
/index.json
```

or another appropriately named artifact.

Its job is discovery, not duplication of the book. It should allow an agent to select candidate recipes using compact metadata such as identifiers, problems/intents, protocols, options, exit codes, difficulty or other existing taxonomy, and recipe locations.

The catalog should be generated from canonical Surly data.

## Proposal 3: Generate machine-readable individual recipes

Evaluate producing a structured representation next to each human-readable recipe, for example:

```text
/recipes/{recipe-id}.html
/recipes/{recipe-id}.json
```

This is illustrative rather than prescriptive.

The human and machine renderings should be generated from the same recipe source and verification evidence so they cannot drift independently.

## Proposal 4: Expose verification as structured data

An agent should not need to infer verification status from prose.

Evaluate exposing whatever verification information the build actually knows, potentially including:

- verification state;
- program/build/release identities where available;
- platform where available;
- verification date where available;
- evidence/result identifiers where appropriate.

Do not synthesize metadata the build does not actually establish.

## Proposal 5: Classify side effects

Autonomous execution needs to distinguish observation from mutation.

Determine whether recipes can be classified using vocabulary appropriate to Surly, for example:

```text
read-only
creates-resource
modifies-resource
deletes-resource
sends-message
uploads-data
authentication-required
external-network
local-only
```

The vocabulary above is only a design starting point.

Side-effect metadata should be derivable, validated, or explicitly authored in the canonical recipe data, not guessed by an agent from command text.

## Proposal 6: Describe execution prerequisites and retry semantics

Evaluate structured metadata that lets an execution agent determine what must be true before running a recipe, potentially including:

- network requirements;
- credentials;
- required local files;
- server/service prerequisites;
- destructive or persistent effects;
- whether an operation is safe to retry.

A particularly useful question is whether the Factory can *prove or explicitly declare* retry safety instead of leaving an agent to infer it.

## Proposal 7: Add an intent/capability discovery layer

The existing recipe taxonomy should be examined to determine whether an agent can reliably move from natural intent to a small set of recipes.

Useful top-level capabilities may include concepts such as:

- retrieve data;
- submit data;
- upload/download;
- authenticate;
- inspect headers;
- diagnose TLS;
- use a proxy;
- transfer through a protocol;
- diagnose an error;
- test a client;
- test a server.

Do not impose this taxonomy if the existing problem/index model already solves the issue more cleanly. Prefer extending existing canonical taxonomies over creating an overlapping one.

## Proposal 8: Make exit-code navigation support diagnosis and recovery

Surly already treats exit codes as a discovery dimension. Review whether this can support a closed-loop agent workflow:

```text
execute Curl
    |
    v
nonzero exit
    |
    v
look up exit behavior
    |
    v
retrieve diagnostic recipe(s)
    |
    v
identify permitted recovery
    |
    v
retry only when justified
```

Consider stable machine routes or catalog queries for exit codes, options, protocols, and problems if those fit the current publication architecture.

## Proposal 9: Treat Surl + Curl as an execution/evaluation environment

The matched server/client architecture is potentially more valuable to agents than ordinary Curl documentation because it can expose both sides of a known protocol interaction.

Evaluate whether a recipe can formally support this loop:

```text
agent selects recipe
       |
       v
starts/configures Surl
       |
       v
runs Curl
       |
       v
collects observations
       |
       v
compares observations with recipe assertions
       |
       v
PASS / FAIL + evidence
```

If the current test infrastructure already does this, expose/reuse that capability rather than reproducing it for agents.

## Proposal 10: Add a concise AI entry point

Evaluate a small published AI-oriented routing page such as `/ai` whose purpose is to explain how an agent should consume Surly.

The guidance might conceptually establish:

1. Search the recipe catalog by problem/intent first.
2. Prefer exact protocol/option/error matches.
3. Retrieve only the selected recipe and required dependencies.
4. Check prerequisites and side effects before execution.
5. Prefer verified behavior.
6. Execute only when authorized by the caller/environment.
7. Compare observed behavior to the recipe's tested expectations.
8. Use exit information for diagnosis rather than improvising.
9. Do not invent unsupported Curl options or behavior.
10. Cite/identify the specific Surly recipe used.

The final instructions must reflect actual Surly behavior and safety constraints established by the project.

## Proposal 11: Consider llms.txt as routing, not content duplication

Evaluate publishing an `llms.txt` if it improves discovery by AI systems.

If adopted, keep it small and authoritative. It should direct agents toward the canonical AI entry point, catalog, contents, and recipe resources rather than reproducing the book.

## Proposal 12: Establish the preferred machine retrieval pattern

For agents, prefer:

```text
catalog -> recipe -> required dependencies/evidence
```

over:

```text
entire book -> context window -> inference
```

The whole-book representation can remain valuable to humans, search engines, archival use, or bulk processing, but machine guidance should identify the most precise retrieval path.

## Proposal 13: Eliminate conflicting public status signals

Review all public project descriptions, generated pages, repository README material, metadata, and other authoritative-looking entry points for contradictions about project status or capabilities.

For agents, contradictory authoritative sources create unnecessary ambiguity. Establish which artifact is canonical for current status and, preferably, generate or validate other status presentations from it.

# Human Recipe Presentation Review

For the human-facing rendering, evaluate whether recipes can consistently provide progressive disclosure in roughly this order:

1. **Problem**: what the reader is trying to accomplish.
2. **Solution**: the shortest useful Curl invocation or operation.
3. **Result**: what was observed.
4. **Explanation**: why it works and what the important switches mean.
5. **Server view**: what Surl received or did, when relevant.
6. **Protocol detail**: deeper behavior for readers who need it.
7. **Failures/exit behavior**: practical diagnostics.
8. **Programmatic usage**: C# where relevant.
9. **Agent usage**: MCP/agent invocation where relevant.
10. **Verification**: tested claims and evidence.
11. **Related recipes**: next/alternative operations.

Preserve the project's existing cookbook model where it is stronger than this suggestion.

# Source-of-Truth Rule

A central acceptance criterion for every proposal is:

> New human-facing and AI-facing artifacts should be generated projections of the same canonical recipe/test knowledge wherever possible.

Avoid architectures such as:

```text
human documentation source
AI documentation source
machine catalog source
verification source
```

that require independent synchronization.

Prefer:

```text
                canonical recipe/test model
                         |
       +-----------------+-----------------+
       |                 |                 |
       v                 v                 v
     HTML              JSON              tests
   for humans        for agents        verification
       |
       +-------- indexes / routing --------+
```

# Required Dark Factory Review

Before making changes, inspect the repository and classify every proposal in this document as:

## A. Already implemented

Identify the existing implementation, canonical data, tests, ADRs, and publication artifacts.

## B. Partially implemented

Identify precisely what exists and what gap remains.

## C. Recommended addition

Explain why it strengthens Surly without compromising the executable-specification model.

## D. Reject

Reject ideas that create duplication, unnecessary complexity, weaker guarantees, misleading semantics, or conflict with deliberate architecture. Explain the reason.

## E. Architectural conflict

Identify relevant existing ADRs or invariants and determine whether the proposal should be abandoned or requires a new/superseding decision.

# Required Deliverables

After the review, produce:

1. **Current-state assessment** mapped to all proposals above.
2. **Gap analysis** separating human usability, AI retrieval, and AI execution/evaluation.
3. **Decision matrix**: existing / partial / accept / reject / ADR required.
4. **Proposed ADRs** for changes that affect project architecture.
5. **Canonical data-model changes**, if any.
6. **Generated artifact plan**, including proposed routes/formats only after validating them against the existing publishing system.
7. **Validation plan** proving machine artifacts and human artifacts cannot silently diverge.
8. **Tests** for discovery, rendering, metadata, verification status, and agent execution semantics where applicable.
9. **Migration plan** if existing recipes require new metadata.
10. **Prioritized implementation sequence** with dependencies.
11. **Documentation updates** needed to prevent contradictory public descriptions.

# Decision Rules

The Factory should apply these rules during the review:

- Do not agree with this document merely because it is detailed.
- Prefer existing Surly mechanisms when they already solve the requirement.
- Do not introduce duplicate sources of truth.
- Do not manually edit generated publication artifacts.
- Do not weaken executable verification to make content easier for LLMs.
- Do not let agents infer safety-critical execution properties when the Factory can explicitly model or verify them.
- Keep discovery artifacts small enough that an agent can find a recipe without ingesting the book.
- Keep individual recipes independently usable.
- Ensure structured machine output reflects facts actually established by Surly's source and tests.
- When an idea changes architecture, route it through the project's ADR process.
- Require tests for every generated contract intended for machine consumption.

# Priority Hypothesis

Challenge this ordering during repository analysis, but use it as an initial hypothesis:

### Priority 0: Consistency

Resolve contradictory authoritative-looking project/status information and identify canonical sources.

### Priority 1: Machine discovery contract

Determine whether the existing index is sufficient; if not, establish a generated compact catalog and stable recipe identity.

### Priority 2: Structured recipe contract

Expose canonical recipe semantics and verification evidence in machine-readable form without introducing duplication.

### Priority 3: Execution safety metadata

Model prerequisites, side effects, authentication requirements, and retry semantics where they can be explicitly supported.

### Priority 4: Agent routing

Provide a concise AI entry point and, if useful, `llms.txt` that routes agents to the machine interfaces.

### Priority 5: Closed-loop execution

Formalize/reuse the Surl + Curl test system so authorized agents can execute a recipe and compare observations to known expectations.

### Priority 6: Recovery

Use exit-code/problem mappings to support bounded diagnosis and recovery rather than model improvisation.

# Definition of Success

The review succeeds if Surly can eventually support a flow equivalent to:

```text
Human or agent states a Curl problem
              |
              v
Surly deterministically identifies relevant recipe(s)
              |
              v
Consumer sees prerequisites, behavior and effects
              |
              v
Human reads solution OR authorized agent executes it
              |
              v
Observed behavior is compared with tested Surly knowledge
              |
              v
Success is established, or failure is routed to specific diagnostics
```

For a human, Surly should remain understandable without knowing its machine architecture.

For an AI agent, Surly should minimize guessing: discover narrowly, retrieve authoritative structured knowledge, understand execution constraints, act only when appropriate, observe the result, and compare it with verified expectations.

# Final Instruction to the Dark Factory

**Do not immediately implement this document.**

First perform the architectural review against the actual repository and existing decisions. Return the required assessment and decision matrix. Then implement only the accepted changes through the project's established architecture, tests, and generation process.

The objective is not to make Surly "AI friendly" by adding another layer of documentation. The objective is to determine whether Surly's existing executable recipe model can expose a precise machine contract while preserving, and ideally strengthening, its usefulness as a cookbook for humans.
