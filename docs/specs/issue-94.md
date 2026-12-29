---
issue: "94"
kind: spike
revision: 1
story_revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
depends_on: ["89"]
dependency_revisions: {"89": 4}
---

# TSP-06 — Thai and English catalogue queries on PostgreSQL

## 1. Decision and scope

Can PostgreSQL 17.12 represent four evolving category schemas and return correct, relevant results within the database latency budget? Spend at most **two person-days** on synthetic data in a disposable environment. The project developer approved the benchmark baseline, sample dictionary and chunk plan on 2026-12-29. This approval authorizes the specification only. No spike result has been accepted.

Exclude production migrations, APIs, UI, infrastructure, new search services, real seller data and final taxonomy, claims, pricing or availability policy. TSP-18 owns production sizing. The 200 ms database budget leaves headroom within the proposed 500 ms read API target. Neither is a measured service guarantee.

## 2. Traceability and prerequisites

- [github:#94](https://github.com/avalist/origin/issues/94), source revision 1. [R1 plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) §§3, 6, [BRD 1.3](../BRD.md) FEAT-03/04 and BRD-VAL-03, [TDD 1.3](../TDD.md) §§4.2, 13.3, TVAL-07/21. Use these detailed versions for the spike where Architecture 0.6 cites earlier drafts.
- [Core rules](../core-rules.md) TDD-PD01, AP-D08 and SR-PD04. Before E01 verify [#89](https://github.com/avalist/origin/issues/89) evidence and the delivered runtime on main against [R1-FS01 revision 4](slice-r1-fs01.md). Use the current AppHost PostgreSQL patch.
- Direct consumer [#16](https://github.com/avalist/origin/issues/16) in R1-FS06 remains blocked pending recorded evidence and an explicit technical decision. Carry findings into discovery refinement. This trial cannot close all of TVAL-21.

## 3. Evidence and decision rules

| ID | Required observation |
| --- | --- |
| TSP-06-E01 | Freeze a reproducible seed, category distribution, dictionary, 10,000 synthetic products, approximately 30,000 variants and 60 distinct query cases. Record expected IDs, ordering constraints, exclusions and counts independently of the candidate SQL. Obtain Founder confirmation of the actual Thai/English corpus, ranking expectations and load threshold before scoring. |
| TSP-06-E02 | All four typed contracts accept valid examples and reject invalid keys, types, category combinations, retired selections and invalid primary tastes. Show that a prior version remains readable, an additive change works and a changed meaning requires explicit mapping or exclusion. Verify projected values against the expected approved version. |
| TSP-06-E03 | At least 90% of positive queries return an expected ID in the first five distinct products. All exact-match cases meet their frozen expectations. All negative, filter, facet, sort, related, schema and eligibility checks pass. Report numerator, denominator and misses by language and category. |
| TSP-06-E04 | At 20 concurrent readers, measured database query p95 is at most 200 ms for each of search, filtered results, facet counts and related products. Record sample counts, timings, errors and representative query plans. A failed or timed-out query cannot be discarded to claim a pass. |
| TSP-06-E05 | Present the reproducible workload, results against E01–E04, limitations, index costs, proposed schema and query choices, and any remaining policy questions. Record the project developer's accept, revise or reject decision and the Founder confirmation in session or an existing PR. |

Missing evidence or confirmation means inconclusive. For a miss, try normalization or targeted index changes within the remaining time and rerun the same cases. Preserve before and after results. Stop at the timebox. Escalate persistent misses for a revised design or separate engine evaluation. Never relax expectations after seeing results or assume permission to add an engine.

## 4. Trial design

Use a disposable .NET 11 scratch project and SQL outside the checkout, following the repository's package pins. Run a fresh PostgreSQL 17.12 container with a private disposable volume. Never connect to the developer database. If using AppHost pass `--Postgres:KeepData=false`. Remove only trial resources afterwards. Keep credentials out of output. No permanent harness or separate evidence file.

### 4.1 Corpus and dictionary

Use relational IDs, brand, title, description, category, revision, eligibility, taste groups, primary taste, tags and variant identity, price and availability. Store category attributes as versioned JSONB validated by closed .NET types. Preserve display text separately. Use these trial fields.

| Category | Attributes |
| --- | --- |
| Coffee | Origin, process, roast level, format, grind |
| Tea | Tea type, origin, processing, format |
| Matcha | Origin, intended use, format |
| Craft Chocolate | Cacao origin, cacao percentage, chocolate type |

In E01 specify sample types, required fields, allowed values, units, positive prices and weights where applicable, and percentage bounds. Use สดชื่น, หอมหวาน, นุ่มนวล and เข้มข้น with one primary among selected groups where applicable. Notes create no facets. Include uneven frequencies, multiple variants and overlapping names across brands.

Cover Thai, English, mixed scripts, synonyms, spelling variations, exact names and no-match inputs across all categories. Include broad and selective cases. Freeze tie-breaks and expected relevance, price and newest ordering before running. Trial OR within a facet and AND across facets. Require the same eligible variant to satisfy combined price and availability filters. Count distinct products. Test category and taste/tag similarity for related products, excluding self and duplicates. Treat these as fixture semantics pending business policy.

### 4.2 Correctness and measurement

Build allowlisted, indexed relational projections from validated data. Compare normalized PostgreSQL text matching with targeted `pg_trgm` indexes. Record normalization, collation, index definitions and sizes. Exercise current approved revision checks with synthetic draft edits, replaced versions, stale projections, suspended and expired records. No excluded data may influence results, ordering, counts or related items. Change eligibility after projection and repeat.

Record machine and container limits, versions, seed, connection settings and workload mix. Analyze populated tables, warm each query family once through the case set, then replay a fixed shuffled mix with 20 active readers and at least 100 timed executions per family. Time command execution through result consumption on open connections, excluding setup and pool acquisition. Report nearest-rank p95 per family, separately from warm-up. Capture `EXPLAIN (ANALYZE, BUFFERS)` outside timed runs for broad, selective and slow cases. Report any limits on generalizing local results.

## 5. Ordered implementation chunk plan

All chunks cover #94 only. Evidence IDs below use the TSP-06 prefix. Budgets exclude time waiting for owner responses.

| Chunk and budget | Scope | Read first | Direct prerequisite | Evidence | Focused check and completion |
| --- | --- | --- | --- | --- | --- |
| E01 · 0.5 pd | Scratch fixtures and expected results | §§2–4.1, BRD FEAT-03/04, R1-FS01 TSP-01 | #89 | E01 | Recreate counts from seed, review cases and obtain Founder confirmation. |
| E02 · 0.5 pd | Scratch typed contracts, tables and projections | §§3–4.1, TDD §4.2, src/Aspire/AppHost/AppHost.cs | E01 | E02 | Run valid, invalid and schema evolution examples against PostgreSQL. Compare projected and expected facts. |
| E03 · 0.75 pd | Scratch queries, indexes and load driver | §§3–4.2, frozen E01 cases and E02 mappings | E02 | E03–E04 | Run correctness and concurrent replay together against the populated database. Report misses, latency and plans. |
| E04 · 0.25 pd | Results and owner decision in session or existing PR | §§2–3 and E01–E03 results | E03 | E05 | Reconcile every criterion, report fallback if needed, confirm cleanup and record the decision or outstanding blocker. |

Before writing any trial tests, confirm seams under AGENTS.md. Proposed boundaries are the typed category input (validation and version compatibility, excludes SQL) and PostgreSQL query results (correctness and latency, excludes HTTP and UI). No shipping code changes are planned. Validate with `python docs/scripts/spec_index.py validate --issue 94`. Run `node tools/verify.mjs` before a repository PR. Neither check substitutes for measured evidence.
