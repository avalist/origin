---
revision: 4
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS01
stories:
  "89":
    kind: spike
    story_revision: 1
    depends_on: []
    dependency_revisions: {}
  "93":
    kind: spike
    story_revision: 1
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "64":
    kind: technical
    story_revision: 1
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "65":
    kind: technical
    story_revision: 1
    depends_on: ["64"]
    dependency_revisions: {"64": 4}
  "66":
    kind: technical
    story_revision: 1
    depends_on: ["65"]
    dependency_revisions: {"65": 4}
  "67":
    kind: technical
    story_revision: 1
    depends_on: ["65", "93"]
    dependency_revisions: {"65": 4, "93": 4}
  "68":
    kind: technical
    story_revision: 1
    depends_on: ["67"]
    dependency_revisions: {"67": 4}
---

# R1-FS01 — Engineering foundation

## 1. Objective, scope and non-goals

Deliver a local foundation that builds, tests, migrates and boots: one API, one migration runner, three web shells, and one generated API contract shared by all of them.

| Item | Included outcome |
| --- | --- |
| TSP-01 (#89) | Evidence that the runtime, packages and containers work together, with a support and upgrade plan |
| TSP-05 (#93) | Evidence that the generated client carries RFC 9457 errors and that breaking changes are caught |
| TF-01 (#64) | Monorepo layout, pinned tooling, conventions and repeatable local bootstrap |
| TF-02 (#65) | Module boundaries, vertical slices, command/query separation and architecture tests |
| TF-03 (#66) | PostgreSQL, module schema and DbContext, controlled migrations, Business/CMS separation |
| TF-04 (#67) | Versioned REST, RFC 9457 errors, OpenAPI export and generated TypeScript client |
| TF-05 (#68) | Next.js storefront shell, two React/Vite portal shells and shared UI |

Not included:

- **TF-17 (#80), CI workflows and quality gates.** The project developer owns this. It is in slice R1-FS22 (#129), behind TF-01 and TSP-13 (#101). This slice supplies the local commands that CI will call.
- Sign-in, sessions, MFA, CSRF and audit (R1-FS02). Outbox, Hangfire and the worker process (R1-FS03).
- The Payload application. This slice creates only its empty database and role.
- AWS resources, deployment, real data, product features and commerce stubs.
- Changes to the static demo in `site/`, `tools/build.mjs`, `tools/shops.mjs` and `tools/trust.mjs`.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TSP-01, TSP-05 | TDD 1.3 §13.3; TVAL-01, TVAL-06; BRD-VAL-08 |
| TF-01 | TDD 1.3 §§2, 11; D01, D07, D17, D19 |
| TF-02 | TDD 1.3 §§3.2, 3.3, 11; D01, D13; AP-D01 |
| TF-03 | TDD 1.3 §§3, 4, 9.2; D05; AP-D01 |
| TF-04 | TDD 1.3 §6.1; D08 |
| TF-05 | TDD 1.3 §§5, 11; D06, D07, D08 |
| All | SR-PD04 (synthetic data only); slice plan 2.1 §§3, 5 |

Internal order: TSP-01 → TF-01 and TSP-05; TF-01 → TF-02 → TF-03; TF-02 and TSP-05 → TF-04 → TF-05. The slice has no external work-item prerequisites.

**Structure reference:** `D:\00-works\nexio` at commit `9c6cb2f`. Its layout and code conventions apply except where section 5.7 lists a difference. Copy patterns, not product code: nexio's tenancy, MCP and subscription features have no place here.

### Evidence items

Nexio is accepted as the starting evidence. Its code shows the pinned combination in use; this draft did not run its tests. The two evidence items cover the gaps below. The technical owner classed both as nonblocking for approval of this spec. Each still blocks the chunks that depend on it.

| Spike | Shown by nexio | Still to prove |
| --- | --- | --- |
| TSP-01 (#89) | .NET SDK 11.0.101, EF Core 11.0.1, Npgsql provider 11.0.0, Aspire 17.0.1 and PostgreSQL 17.4 pinned together; Node.js 22 with React 19 and Vite 7 | Next.js version and Node.js compatibility; container builds for the API and storefront; one real PostgreSQL integration run; support and license list; .NET 11 STS end-of-support date and upgrade plan |
| TSP-05 (#93) | OpenAPI 3.1 export at build time, `openapi-typescript` generation and a drift check | RFC 9457 field errors through the generated types; a compatibility check that fails on a breaking change |

## 3. Business rules and acceptance

None. This slice is technical and has no user-facing product behavior.

## 4. Technical completion and evidence criteria

### TSP-01

- **Question:** do the planned versions work together, and can they be supported and upgraded?
- **Timebox:** 2 person-days. **Decision owner:** technical owner; founder approval for a different runtime.
- **Fallback:** if a combination fails, stop and propose an alternative version or runtime. Do not work around it silently.
- **TSP-01-E01** — A matrix lists the exact version, support end date and license for the .NET SDK and runtime, ASP.NET Core, EF Core, Npgsql, Aspire, PostgreSQL, Node.js, Next.js, React, Vite and every other direct dependency in this plan. Each entry cites its official source.
- **TSP-01-E02** — A disposable API and Next.js app build as Linux containers, start and answer a request.
- **TSP-01-E03** — A disposable EF Core project migrates, writes and reads on real PostgreSQL started through Aspire.
- **TSP-01-E04** — An upgrade plan for .NET 11 STS names the target release, the latest safe start date and what must be retested.
- **TSP-01-E05** — The result for each item is pass, fail or not proven, with the command and outcome. The owner's decision is recorded.

### TSP-05

- **Question:** can one generated contract carry field errors to TypeScript and catch breaking changes?
- **Timebox:** 1 person-day. **Decision owner:** technical owner.
- **Fallback:** choose another generator or comparison tool and repeat the same criteria.
- **TSP-05-E01** — A disposable endpoint exports OpenAPI 3.1, and generation run twice produces identical files.
- **TSP-05-E02** — TypeScript code reads `code`, `traceId` and `errors` from the generated types without casts, against a real validation response.
- **TSP-05-E03** — The chosen comparison tool rejects a removed path, a removed response property and a new required request property. It accepts an optional addition.
- **TSP-05-E04** — The tool's version, license and OpenAPI 3.1 support are recorded, along with the owner's decision.

### TF-01

- **TF-01-TC01** — `global.json`, `Directory.Packages.props`, `nuget.config` and the npm lockfile pin every tool and package to versions accepted under TSP-01. No floating .NET versions.
- **TF-01-TC02** — On a clean checkout with the documented prerequisites, the README steps restore, build and start every local application with synthetic configuration only.
- **TF-01-TC03** — `dotnet build --configuration Release` succeeds with warnings treated as errors.
- **TF-01-TC04** — `node tools/build.mjs` writes the same demo output as before the slice. Compare with `OUT` set to a scratch directory.
- **TF-01-TC05** — `node tools/verify.mjs` runs every local check in section 7, returns nonzero if any check fails, and names the failed check.
- **TF-01-TC06** — `AGENTS.md` and `docs/core-rules.md` describe the actual stack, layout and commands.

### TF-02

- **TF-02-TC01** — Hosts compose modules only through `IModule`. The API and migration runner declare the same module list, and a test enforces it.
- **TF-02-TC02** — Architecture tests fail if a module references another module, if BuildingBlocks references a module, or if a module exposes a DbContext or entity publicly.
- **TF-02-TC03** — Commands and queries have separate marker types and handler interfaces. Duplicate handlers fail at startup. Validation runs before the handler.
- **TF-02-TC04** — Domain types have no dependency on ASP.NET Core, EF Core or infrastructure namespaces. A test enforces it.
- **TF-02-TC05** — No commerce, campaign or membership module exists.

### TF-03

- **TF-03-TC01** — Local PostgreSQL has separate `businessdb` and `cmsdb` databases. The business roles cannot connect to `cmsdb`, and the CMS role cannot connect to `businessdb`.
- **TF-03-TC02** — The migration role can change the schema. The API role can read and write rows but cannot run DDL.
- **TF-03-TC03** — Each module owns one schema, one DbContext and its own migration history table.
- **TF-03-TC04** — Migrations run only in MigrationService. The API never migrates at startup. A failed migration gives a nonzero exit code and stops the API from starting.
- **TF-03-TC05** — Two migration runners started together leave one correct, fully migrated schema.
- **TF-03-TC06** — Tests on real PostgreSQL prove a unique constraint, a check constraint and an optimistic concurrency conflict.
- **TF-03-TC07** — An expand migration keeps the previous model version working. Reverting it and applying it again succeeds without losing rows that existed before the expansion.

### TF-04

- **TF-04-TC01** — Business endpoints use `/api/v1`. The path is the same in the API, OpenAPI document and clients, with no proxy rewriting.
- **TF-04-TC02** — Every API failure returns `application/problem+json` in the section 5.4 shape, including validation, malformed JSON, unknown API routes and unhandled exceptions.
- **TF-04-TC03** — Error bodies never contain exception messages, stack traces, SQL, submitted values or query strings. Tests submit marker values and check that they are absent.
- **TF-04-TC04** — The server rejects invalid input even when no client validation ran.
- **TF-04-TC05** — `api:update` regenerates the OpenAPI snapshot and TypeScript types. Running it twice produces no diff.
- **TF-04-TC06** — `api:check` fails on drift between the API, snapshot and generated types.
- **TF-04-TC07** — `api:compat` fails on a removed path, a removed response property or a new required request property, and passes on an optional addition.

### TF-05

- **TF-05-TC01** — The storefront returns meaningful Thai HTML from the server with JavaScript disabled.
- **TF-05-TC02** — The roaster portal and system admin apps build and run as separate React/Vite SPAs.
- **TF-05-TC03** — All three apps call the API through `@origin/api-client`. None defines its own copy of a DTO.
- **TF-05-TC04** — Each shell has loading, error, empty and not-found states. Errors use `role="alert"`, loading uses `role="status"`, and retry works by keyboard.
- **TF-05-TC05** — A form example in tests uses React Hook Form and Zod and links server field errors to their inputs.
- **TF-05-TC06** — TypeScript strict mode, lint, format and unit tests pass for every workspace. Lint blocks imports between features and between apps.
- **TF-05-TC07** — No app contains role or permission decisions. No server-only value appears in a browser bundle.
- **TF-05-TC08** — Shared tokens match `DESIGN.md`: Anuphan with Noto Sans Thai, the ivory and Origin Green base, pill buttons and lightly rounded panels.

## 5. Solution design

All paths in this section are new unless marked existing.

### 5.1 Repository layout

```text
Origin.slnx
Directory.Build.props  Directory.Packages.props  global.json  nuget.config
.editorconfig  .gitattributes  .gitignore  .dockerignore  aspire.config.json  README.md
src/
  Aspire/
    AppHost/              # local orchestration
      postgres/           # role and database init script
    MigrationService/     # run-once migrations
    ServiceDefaults/      # OpenTelemetry, health, resilience
  BuildingBlocks/
    Domain/ Http/ Messaging/ Modules/ Persistence/ Results/
  Modules/
    Identity/
      IdentityModule.cs
      Infrastructure/Persistence/
  Web/
    WebApi/
      Features/GetPlatformStatus/  Health/
  Frontend/               # npm workspaces root, one lockfile
    apps/
      storefront/         # Next.js
      roaster-portal/     # React + Vite
      system-admin/       # React + Vite
    packages/
      api-client/
      ui/
tests/
  ArchitectureTests/
  BuildingBlocks.UnitTests/
  WebApi.IntegrationTests/
    ReferenceModule/      # test-only module
tools/
  verify.mjs              # beside the existing demo scripts
site/ docs/               # existing
```

This is nexio's layout. It replaces the proposed `apps/`, `packages/` and `backend/` layout in TDD §11, which the TDD marks as noncommittal. Nexio has one web app; `apps/` and `packages/` under `src/Frontend` extend its layout to three.

Root namespace: `Origin`, as in `Origin.Modules.Identity` and `Origin.WebApi`. Assembly names match. Projects target `net11.0` with nullable enabled, central package versions, SonarAnalyzer and nexio's `.editorconfig`.

### 5.2 Modules and vertical slices

- Follow nexio's `IModule`, `IEndpoint`, `ICommand`, `IQuery`, `ISender`, `ValidationBehavior`, `Result` and `Error` patterns. Do not add MediatR.
- A slice lives in `Features/<UseCase>/<UseCase>.cs` and holds its request, validator, handler and endpoint. Domain rules live in `Domain/`, adapters in `Infrastructure/`.
- Modules never reference each other. Cross-module contracts are narrow interfaces in BuildingBlocks. This meets TDD §3.3 and nexio's rule.
- Leave out nexio's tenancy, MCP, subscription, CSRF and outbox code. R1-FS02 and R1-FS03 own the parts this product needs.

**Identity** is the only production module. It contains the module class, `IdentityDbContext` and an initial migration that creates the `identity` schema. It has no entities or endpoints until R1-FS02, its first consumer.

**ReferenceModule** is a small test-only module inside the integration test project. It has one entity, a command, a query and two migrations, and it proves validation, constraints, concurrency and rollback. It never ships in a production host.

### 5.3 Data and migrations

| Role | Database | Rights |
| --- | --- | --- |
| `business_migrator` | `businessdb` | Owns module schemas; DDL and DML |
| `business_app` | `businessdb` | DML through default privileges; no DDL |
| `cms_app` | `cmsdb` | Owns the CMS database |

- An init script under `AppHost/postgres` creates the roles and databases, and revokes `CONNECT` from `PUBLIC` on both. AppHost and the integration fixture use the same script. Passwords come from Aspire secret parameters.
- MigrationService connects as `business_migrator`, the API as `business_app`. Connection string names are `businessdb-migrations` and `businessdb`.
- Use snake_case naming and one `__ef_migrations_history` table per module schema, as nexio does.
- MigrationService applies modules in list order and holds one PostgreSQL advisory lock for each module's whole migration run. EF Core's own migration lock is not enough: in C03, two concurrent runners using only that lock tried to add the same column twice. TF-03-TC05 proves the advisory lock.
- Application rollback is preferred when the schema is compatible. Down migrations are proven for the reference module only. This slice makes no production recovery claim.

### 5.4 API and errors

`GET /api/v1/platform/status` is the one production endpoint. It returns `{ "name": "origin", "apiVersion": "v1" }`. It exposes no build, environment or dependency details, and gives the OpenAPI document and clients something real to use. `/health` and `/alive` stay outside the versioned contract.

Error shape:

```json
{
  "type": "urn:origin:error:validation_failed",
  "title": "Request is not valid",
  "status": 400,
  "code": "validation_failed",
  "traceId": "00-…",
  "errors": {
    "email": [{ "code": "email_invalid", "message": "Enter a valid email address" }]
  }
}
```

- `code` is stable and safe for clients to branch on. `errors` appears only for validation failures and uses camelCase field paths. `detail` is optional safe text. `instance` is omitted because paths can carry identifiers.
- Status mapping: validation 400, unauthorized 401, forbidden 403, not found 404, conflict 409, rate limited 429, unexpected 500.
- `ResultHttpExtensions` maps expected failures. `ExceptionHandler` covers unexpected ones. Both use one factory, so the shape cannot drift.
- Full exceptions go to structured logs with the same trace ID. Validation logs carry field names and codes, not values.

Contract flow, adapted from nexio's `scripts/api-contract.mjs`:

1. Build the API with OpenAPI 3.1 document export. No database is needed.
2. Compare with `packages/api-client/openapi/v1.json`.
3. Generate `packages/api-client/src/generated/schema.d.ts` with `openapi-typescript`.
4. For `api:compat`, compare the new document with the snapshot on a given Git base ref. Run `oasdiff breaking` with `--fail-on ERR` and a committed severity file that sets `response-optional-property-removed` to `err`. The default severity would let `errors` or `detail` disappear unnoticed.

Two API conventions keep the contract accurate:

- Set JSON number handling to strict. Otherwise integers generate as `number | string`.
- Give optional request record parameters a `= null` default. Without it, a nullable parameter is exported as required.

`packages/api-client` also exports a small fetch client and a `ProblemDetailsError` type. The client supports abort signals, applies a timeout and never retries mutations.

### 5.5 Frontend

- **Workspaces:** npm workspaces with one lockfile at `src/Frontend`, using Node.js 24.24.0 and its bundled npm. Local development needs Node.js 24 installed.
- **Portals:** nexio's `app/`, `features/` and `shared/` structure with TanStack Query, React Hook Form, Zod, Tailwind CSS 4 and shadcn/ui. Vite proxies `/api` without rewriting.
- **Storefront:** Next.js App Router with server rendering. It calls the API from the server using a private `API_HTTP` value. API data is fetched per request with no caching, as TDD-D06 requires for governed data.
- **Shared UI:** `packages/ui` holds tokens, Button, Input, Label, Card, Alert, Spinner and a field error component. Add further components when a feature needs them. It contains no authorization logic.
- **Shell pages:** each app shows its name, the API status and its error states. Copy is Thai. Placeholders make no product claims.

Local ports: storefront 3000, roaster portal 3001, system admin 3002, API 5018.

### 5.6 Local orchestration

AppHost starts PostgreSQL 17.12, then MigrationService, then the API, then the three web apps. The API waits for migrations to complete. AppHost has no worker, mail or CMS resource yet.

### 5.7 Differences from nexio

| Topic | Nexio | This slice | Reason |
| --- | --- | --- | --- |
| Error body | Custom `ErrorResponse` | RFC 9457 Problem Details | Confirmed decision; TDD-D08 |
| Database roles | One database, one connection | Two databases, separate roles | TDD-D05 |
| API path | Vite rewrites `/api` to `/api/v1` | `/api/v1` everywhere | One visible contract |
| Web apps | One | Three apps, two packages | TDD §3.1 |
| Worker | BackgroundJobs project | Added in R1-FS03 | Slice boundary |
| CI | Workflow in repository | Owned by TF-17 | Confirmed decision |
| Versions | Older pins, including Node.js 22, PostgreSQL 17.4, Vite 7 and ESLint 9 | Section 5.9 | Accepted TSP-01 result |

### 5.8 Security and nonfunctional requirements

- Commit no secrets. Local passwords come from user secrets or generated Aspire parameters.
- Logs exclude query strings, request bodies and connection strings.
- OpenAPI and Swagger UI are available in Development only.
- WCAG 2.2 AA is the working target for the shells. The TDD marks it as proposed, so passing here is not a launch claim.
- This slice sets no performance target.

### 5.9 Accepted versions

These versions passed TSP-01 or TSP-05 and are the pins for TF-01-TC01. Other packages start from the versions checked in the TSP-01 result.

| Component | Version |
| --- | --- |
| .NET SDK / runtime | 11.0.101 / 11.0.1 |
| EF Core / Npgsql EF provider | 11.0.1 / 11.0.0 |
| Aspire | 17.0.2 |
| YamlDotNet | 18.1.2, a transitive security pin for GHSA-r5w3-c3gf-w53h |
| PostgreSQL | 17.12 |
| Node.js | 24.24.0 |
| Next.js / React | 16.5.3 / 19.3.1 |
| Vite / ESLint | 8.4.6 / 10.17.0 |
| `openapi-typescript` / `@oasdiff/oasdiff` | 7.13.0 / 1.46.0, accepted under TSP-05 |
| Microsoft.AspNetCore.OpenApi / Microsoft.Extensions.ApiDescription.Server | 11.0.1 / 11.0.1 |
| TypeScript | 5.9.3, because `openapi-typescript` 7.13.0 requires version 5 |

**.NET upgrade plan:** .NET 11 support ends on 2028-11-14. Move to .NET 12 LTS, expected in November 2027. Start by 2028-05-01 and finish by 2028-08-31. Retest containers, migrations and database roles, the API contract, authentication and Aspire orchestration.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run, in the order shown. E02 may also run after C01 or C02. C03 and C04 do not depend on each other.

Evidence chunks use disposable code outside the repository. Results are reported in the session, then posted to #89 or #93 after the owner agrees to publish them. If a result changes a criterion, contract or design here, stop and revise this spec first.

| Chunk | Scope and paths | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- |
| E01 | Disposable version, container and database checks | — | TSP-01-E01 to E05 | Container builds and requests; Aspire PostgreSQL run; official support pages | The owner accepts the matrix, versions and upgrade plan |
| E02 | Disposable contract, client and comparison checks | E01 | TSP-05-E01 to E04 | Generate twice; compile the client; run four comparison samples | The owner accepts the generator and comparison tool |
| C01 | Root build files, `.gitignore`, solution, `BuildingBlocks` (Domain, Results), `BuildingBlocks.UnitTests`, README start | E01 | TF-01-TC01, TC03, TC04 | Release build; unit tests; demo output comparison | The empty foundation builds without warnings and the demo is unchanged |
| C02 | `BuildingBlocks` (Messaging, Modules), `WebApi`, `ServiceDefaults`, Identity module class, `ArchitectureTests` | C01 | TF-02-TC02 to TC05 | Architecture and messaging tests, including a deliberate violation for each rule | The API boots without a database and each boundary rule is shown to fail when broken |
| C03 | `AppHost`, `postgres` init script, `MigrationService`, `BuildingBlocks/Persistence`, `IdentityDbContext`, integration fixture, ReferenceModule | C02 | TF-02-TC01; TF-03-TC01 to TC07 | Integration tests on real PostgreSQL | Migrations, roles, constraints, concurrent runners and rollback all pass |
| C04 | `BuildingBlocks/Http`, `GetPlatformStatus`, OpenAPI export, `src/Frontend` workspace root, `packages/api-client` | C02, E02 | TF-04-TC01 to TC07 | Error contract tests; `api:check`; `api:compat` with breaking and additive samples | One reproducible contract exists and bad changes are rejected |
| C05 | `packages/ui`, `apps/roaster-portal`, `apps/system-admin` | C04 | TF-05-TC02 to TC08 for both portals | Typecheck, lint, Vitest, builds | Both portals show API success and failure states accessibly |
| C06 | `apps/storefront` | C05 | TF-05-TC01; TC03, TC04, TC06 to TC08 for the storefront | Typecheck, lint, tests, build; request the page without JavaScript | Thai server-rendered HTML works with the API up and down |
| C07 | AppHost web wiring, `tools/verify.mjs`, Playwright smoke tests, README, `AGENTS.md`, `docs/core-rules.md` | C03, C06 | TF-01-TC02, TC05, TC06; recheck all | Full section 7 run from a clean checkout | Every criterion passes together and results are reported |

Owner decision points: after E01 and after E02. Integration checkpoints: after C03 (API and database), after C04 (contract) and after C07 (everything).

## 7. Verification

| Check | Command | Covers |
| --- | --- | --- |
| Evidence review | Owner reviews the E01 and E02 results | TSP-01, TSP-05 |
| .NET build and tests | `dotnet test --configuration Release` | TF-01, TF-02, TF-03, TF-04 |
| API contract | `npm run api:check` and `npm run api:compat` in `src/Frontend` | TF-04 |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` and `build` in `src/Frontend` | TF-05 |
| Browser smoke | `npm run test:e2e` in `src/Frontend` with AppHost running | TF-01-TC02, TF-05 |
| Demo | `node tools/build.mjs` with `OUT` set to a scratch directory | TF-01-TC04 |
| Registry | `python docs/scripts/spec_index.py validate --all` | Spec metadata |
| Everything | `node tools/verify.mjs` | TF-01-TC05 |

E01, integration tests and AppHost need Docker running in Linux container mode. TF-17 can call these commands unchanged. Dependency, license and secret scanning stay with TF-17.

## 8. Decisions, approvals and risks

### Confirmed on 2026-12-27

1. Use nexio as the starting evidence for TSP-01 and TSP-05. Prove the gaps in section 2 as the first chunks of this slice, as nonblocking evidence items.
2. TF-17 is outside this slice, in R1-FS22. The project developer builds CI/CD.
3. Use RFC 9457 errors. Use nexio's Aspire-based PostgreSQL tests. TDD 1.3 now allows them.
4. Accept BRD 1.3, TDD 1.3 and slice plan 2.1 as the baseline for this slice only. L0 is authorized: local work with synthetic data, no cloud spend, no real data and no launch approval.
5. Use `Origin.*` for the solution and namespaces. Technical identifiers follow it: npm scope `@origin` and error URNs `urn:origin:error:*`. The product name shown to users stays Coffee Collective.
6. Ship an Identity shell as the only production module, with proofs in a test-only module.
7. Use the Coffee Collective tokens from `DESIGN.md` for all three apps, including the two portals.

### Confirmed after E01 on 2026-12-27

8. Use the versions in section 5.9 and its .NET upgrade plan. This accepts the TSP-01 result and completes E01.

### Confirmed after E02 on 2026-12-27

9. Use `openapi-typescript` 7.13.0 and `@oasdiff/oasdiff` 1.46.0 with the severity override in section 5.4. This accepts the TSP-05 result and completes E02.

### Confirmed after C03 on 2026-12-27

10. Protect concurrent migration runners with the advisory lock in section 5.3 instead of relying on EF Core's lock.

### Approval

The technical owner approved revision 1, including its criteria, design and chunk plan, on 2026-12-27. This approval does not accept any evidence result. E01 and E02 each need their own decision.

Revision 2 records the technical owner's decision on E01, made on 2026-12-27. It changes versions only. Scope, criteria and the chunk plan are unchanged.

Revision 3 records the technical owner's decision on E02, made on 2026-12-27. It adds the contract tools, the severity override and two API conventions. Scope, criteria and the chunk plan are unchanged.

Revision 4 records the technical owner's decision on migration locking, made on 2026-12-27. It changes the locking design in section 5.3 only. Scope, criteria and the chunk plan are unchanged.

### Risks

- Until R1-FS22 is delivered, `node tools/verify.mjs` is the only quality gate.
- .NET 11 is a short-term support release. Missing the upgrade dates in section 5.9 would leave the platform unsupported. .NET 12 was not released when this plan was accepted.
- Three plugins used by the Next.js ESLint preset declare support only up to ESLint 9. Linting passed on ESLint 10 in E01, with peer warnings on install.
- Aspire supports only its latest release, so its pin needs regular updates.
- Two databases on one server share resources and failures. TVAL-12 stays open for managed sizing and isolation.
- TVAL-03, TVAL-05, TVAL-18 and BRD-VAL-06 stay open. The shells do not close them.
