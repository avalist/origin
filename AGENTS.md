# Coffee Collective project instructions

## Project profile

- Project mode and sources — brownfield. The repository holds the platform foundation from slice R1-FS01 and the existing static demo. Business features are still being planned. The founder confirmed directions in Product 0.7, Architecture 0.6, BRD 1.3 and TDD 1.3. The documents and R1 slice plan 2.1 remain drafts pending formal sign-off. See [core rules](docs/core-rules.md) for the source baseline.
- Tracker — GitHub Issues in `avalist/origin`. Read access verified with GitHub CLI. Use actual issue numbers as registry keys and `github:#NUMBER` as the source reference. The registry in `docs/specs/_index.yaml` holds the mappings.
- GitHub slice projection — enabled for Release 1 and the Release 2 campaign slices in `avalist/origin`. Use native parent and sub-issue relationships. No GitHub Project field is configured for this workflow.
- Git target and workflow — `main`. Branch, review and merge rules are pending.
- Stack and architecture — an ASP.NET Core modular monolith on .NET 11 with EF Core and PostgreSQL 17, a Next.js storefront, two React/Vite portals, a background worker, and Aspire for local orchestration. Storefront content is kept as JSONB by the Content module, without a CMS. AWS is planned and does not exist yet. The static demo uses dependency-free Node.js. See [README](README.md) for the layout and [architecture](docs/ARCHITECTURE.md) for the target.
- Verification — `node tools/verify.mjs` runs the local checks that the change can affect and names failures. `--all` runs every check. Run single checks with the commands in [README](README.md). Needs .NET SDK 11.0.101, Node.js 24.24.0, Docker, Python 3.13 and PyYAML 6.0.3. CI is pending and owned by the project developer.
- Business decision owner — Founder, as recorded in the BRD.
- Technical decision owner — project developer.
- Publication authority — project developer.
- Merge authority — pending confirmation.
- Documentation language — English for project documentation. Product UI is Thai-first.
- Devkit source — locally installed `cp-setup` bundle. Registry schema v1.

## Available skills and handoffs

- `cp-setup` maintains project context. `cp-pm` handles product and commercial decisions, `cp-product-design` develops business requirements, and `cp-architecture-design` develops technical design. `cp-system-review` checks cross-document consistency and routes decisions back to the owners.
- `cp-to-stories` hands confirmed business stories to `cp-plan-stories`, which groups work and records prerequisites. `cp-to-spec` refines the selected work, `cp-implement-spec` executes the approved chunks, `cp-review` reviews the change, and `cp-pr` prepares the GitHub handoff.
- Optional developer skills — `cp-dotnet-dev` and `cp-react-dev` are available for relevant future platform work. The portals use Tailwind CSS, `@origin/ui` and TanStack Query, so follow the repository over the `cp-react-dev` defaults of Ant Design and Redux. The static demo needs only its existing Node.js workflow.

## Test rules

Tests verify behavior through public interfaces, not implementation details. Code can change entirely; tests shouldn't. A good test reads like a specification: "user can checkout with valid cart" tells you exactly what capability exists, and it survives refactors because it doesn't care about internal structure.

- Do not test the language or a framework, such as getters and setters, or that JSON converts a value.
- Do not test private or internal functions. Reach them through the public interface. The exceptions are the domain types and request validators of a module: test their rules in `tests/Modules.UnitTests`, without a database or mocks. Handlers, queries, locks, constraints, transactions and permissions are tested against PostgreSQL in `tests/WebApi.IntegrationTests`, not with a mocked or in-memory database.
- For each behavior, write the happy path and only 1–2 edge or error cases that can really happen. Coverage is not a goal.

### Seams: where tests go

A seam is the public boundary you test at: the interface where you observe behavior without reaching inside. Tests live at seams, never against internals.

- Test only at pre-agreed seams. Before writing any test, write down the seams under test and confirm them with the user. No test is written at an unconfirmed seam. You can't test everything, so agreeing the seams up front is how testing effort lands on the critical paths and complex logic instead of every edge case.
- Ask: "What's the public interface, and which seams should we test?" Give each proposed seam a one-line note on what it catches and what it misses.
- When the shape of that interface is itself in question (how deep the module is, where the seam belongs, what the interface should expose), call the Skill tool with "codebase-design" for the vocabulary. It is the shared source of the module, interface, depth, seam, adapter, leverage and locality terms, and it is a reference to consult, not a session to run.

## Code search

- Start with SocratiCode when you know the behavior but need to find the code or trace its dependencies. Use `rg` for exact text, exhaustive reference searches and current working-tree edits. See the [code search guide](docs/code-search.md) for query limits, source verification and fallback.

## Verification during development

- For read-only investigations, start with source, callers and existing tests. Run a focused check when the answer depends on runtime behavior or the user asks for execution.
- For a bug fix, start with the test that reproduces the issue, then run the affected test class or project to check for regressions. For other changes, select checks based on the behavior and callers affected by the diff. Use the focused commands in [README](README.md).
- Match the integration test run to the stage of work, with the commands in [README](README.md):
  1. While writing code, run only the module being changed.
  2. At the end of each chunk, run the integration tests without the `Smoke` and `Crash` categories. Include `Crash` when the chunk changes transactions, the outbox, leases or the worker, and `Smoke` when it changes AppHost or migrations.
  3. Before opening a PR, run `node tools/verify.mjs`. It selects the checks and tests from the files changed since `main`.
- When changing database transaction behavior, outbox leases or worker crash recovery, run the relevant integration tests against PostgreSQL. For example, to check worker crash recovery, run `dotnet test --project tests/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --configuration Release -- --filter-class '*WorkerCrashTests'`.
- Integration test classes run in parallel, each test with a database to itself. Respawn removes only rows afterwards, so a test must not change the schema or permissions that another test uses. Follow the collection table in [README](README.md) when a class shares anything else, and never share data between tests.
- Run `node tools/verify.mjs --all` when the user requests full verification. Without `--all` it already runs everything for a change that can affect everything. During iteration, rerun the checks affected by the latest edit. Report the checks run and any relevant checks still pending.

<!-- BEGIN COVERPRO SDLC -->

# Human-governed SDLC
Human owns decisions; AI analyzes, implements, tests and reports. Follow the confirmed project profile, existing architecture, tracker, Git workflow and decision owners. Core skills are stack-neutral; developer skills are optional. Do not impose a new architecture or require BRD/TDD where approved equivalent sources exist.

For dependent work, cp-to-stories owns business stories; cp-plan-stories plans business stories, technical foundations and feasibility spikes together, confirms Slice IDs/membership and direct prerequisites, and recommends the next Slice ID or standalone item. Run planning after story publication and before cp-to-spec; replan only affected work. Keep one registry graph, per-item acceptance/evidence and delivery; all slices must be bounded and cohesive. Standalone checked-independent stories and bounded fixes need no feature planning pass. For opted-in GitHub projects cp-plan-stories syncs approved planned_slice membership into native marked parent/sub-issues, keeping parent numbers outside the registry/graph; reconcile drift before next spec approval. No second registry.

Use cp-to-spec by Slice ID, work-item ID or verified GitHub slice-parent selector (resolve to Slice ID, read-only) for one unified spec and one approved ordered chunk plan. An item assigned to a planned or approved slice routes to that slice; for legacy shared specs use any member ID. Technical-only work uses technical/evidence criteria, not fake business scenarios. Share design once and retain per-item acceptance. A material blocking design spike must be independently resolved with actual evidence and an owner decision before consumer spec approval. Use cp-implement-spec by the same ID to execute one approved chunk at a time; do not design the plan again. For a small bounded standalone story not assigned to a planned slice, the developer may approve the issue itself as the working specification (no ready spec required); never apply this exception to foundations/spikes or bypass a planned slice. Escalate material behavior, public contract, schema or security changes to cp-to-spec.

Use docs/specs/README.md registry and revision rules. Read core rules and current item/spec; query metadata before opening related documents. Search symbols before reading files; read relevant methods, tests and direct dependencies only. Reuse unchanged skill, spec and rule context. Limit/filter shell/MCP results; prefer paths, symbols, lines and matches, diff --stat and scoped diffs. Preserve full verification logs outside context; report exit status, totals and relevant failures.

From project root use `python docs/scripts/spec_index.py context ID --profile refine` (or implement), `context --slice ID --profile refine`, `validate --issue ID` / `validate --slice ID` / `validate --all`, `impact ID` / `impact --slice ID` / `impact --rule RULE` / `impact --contract CONTRACT`, `ready ID` / `ready --slice ID`. If unavailable inspect only relevant entries manually and disclose limitations. Preserve concurrent edits. Tracker owns delivery, index owns spec readiness, target branch proves availability, and the technical owner confirms spike evidence/decision. Waves and ready are metadata aids, not approvals or proof of delivery.

Report implementation and review results in session or existing PR/CI. No custom evidence files or automated review approval gate. Human confirms publication and merge. Specs are temporary implementation contracts; optional standalone retirement after confirmed merge follows the registry contract, retaining revision metadata and recoverable Git history. Current approved rules, code and tests govern current work, not historical specs.

<!-- END COVERPRO SDLC -->
