# Core rules

## Project context and terminology

Coffee Collective is a Thai-first discovery and marketing platform for independent coffee, tea, matcha and craft chocolate brands. R1 is Discovery Foundation, R2 is the free Marketing Pilot, and R3 is the Paid Membership Pilot. The repository contains the platform foundation, with operator sign-in and its audit trail, stage controls, background work and operator notices, brand registration, invitations and team access, brand verification with private evidence and external channels, product terms, drafts and listing approval, private storefront editing with a CMS, and a static coffee demo with sample roasters, reviews and browser-local carts. Use [DESIGN.md](../DESIGN.md) for the visual system of both.

## Shared business rules

| Rule ID | Shared rule | Source |
| --- | --- | --- |
| PD-04 | Purchases go through the brand's verified external channel. Merchandise checkout, orders, payments and fulfillment are deferred. | [Product 0.7 §§3, 7, 9](PRODUCT.md) |
| PD-09 | Keep organic relevance independent of payment. Clearly label sponsored placement when campaigns are enabled. | [Product 0.7 §§4, 9](PRODUCT.md) |
| PD-10 | Consumer access is free throughout the MVP. | [Product 0.7 §3](PRODUCT.md) |
| PD-22 | Invite brands for onboarding and require separate approval for brands, listings and campaigns in their applicable releases. | [Product 0.7 §§7, 9, 11](PRODUCT.md) |
| BR-05 | Keep complaint and remedy outcomes separate, with traceable decisions and controlled evidence access. | [Product 0.7 §§2, 9](PRODUCT.md) |
| BR-06 | Preserve complaint access across membership changes. | [Product 0.7 §§5, 9](PRODUCT.md) |
| PD-26 | Count outbound clicks as purchase intent. Measure monthly qualified engagement as distinct qualifying consumer–brand pairs. Guest measurement depends on approved privacy and deduplication rules. | [BRD 1.3 §6](BRD.md), [TDD 1.3 §8](TDD.md) |

## Architecture, security and integration constraints

| Rule ID | Shared constraint | Source |
| --- | --- | --- |
| AP-D01 | Keep business authority in a modular monolith. Use one business database per environment. Storefront content is versioned JSONB in the `content` schema, without a separate CMS (decided 2026-12-30). | [Architecture 0.6 §§1.2, 2, 3.1](ARCHITECTURE.md) |
| TDD-PD01 | Use shared relational catalogue fields, typed category attributes and allowlisted query projections. | [TDD 1.3 §§2, 4.2](TDD.md) |
| AP-D08 | Use current authoritative eligibility and exact approved revision across public surfaces, including governed media. Recheck restrictions, freshness and stage approval at the serving boundary. | [TDD 1.3 §§4.3, 5, 13.5](TDD.md) |
| TDD-PD03 | Separate private evidence from public media. Keep governed media behind current eligibility checks, with no direct origin or cache bypass. | [TDD 1.3 §§4.4, 5, 7](TDD.md) |
| SR-PD03 | Recovery starts with public and sensitive capabilities held closed until reconciliation and authorized reopening. | [TDD 1.3 §9.3](TDD.md) |
| SR-PD04 | Use synthetic data for internal checks. Require explicit stage approval for real onboarding, public capabilities and later paid activation. | [BRD 1.3 §10.1](BRD.md), [TDD 1.3 §13.5](TDD.md) |

## Engineering conventions and verification

- The backend is a modular monolith on ASP.NET Core and .NET 11. Business code lives in `src/Modules`, one project per module, composed through `IModule`. Modules never reference each other, and each owns its PostgreSQL schema, internal DbContext and migrations. Only MigrationService applies them. The CMS database has its own migrations, which run as a separate step with their own login before the CMS starts. Neither the API, the worker nor the running CMS can change a schema. Architecture tests enforce the module boundaries.
- Business endpoints live under `/api/v1`. Every failure is an RFC 9457 problem with a stable `code` and a `traceId`, and never contains submitted values or internal details.
- A use case is a folder under `Features` with its command or query, validator, handler and endpoint, dispatched through `ISender`. Domain errors live in `Domain`.
- API endpoints deny access unless they are explicitly anonymous. Operator endpoints name a permission. Brand endpoints, under `/api/v1/brand`, require membership, ownership or a right. The server reads the session, account and role or membership on every request. Requests that change something need a CSRF token and an allowed origin.
- The operator and brand areas have separate session cookies and origins, and a session works only in its own area. Every brand account uses an authenticator.
- Brand-owned data carries the brand ID in its keys and references, and handlers filter it by `IBrandContext.BrandId`. Another brand's ID gets the same answer as an unknown one.
- A change that must be audited appends its record in the same transaction. The API's database role can add and read audit records, never alter them.
- Every real activity asks `IActivityGate` before it acts: endpoints through `RequireActivity`, jobs just before each effect. The answer is no unless a current approval exists and nothing is paused or on hold. Never cache the answer. A new activity is added to `Activity`.
- Work that must survive a crash is an event in the module's outbox, saved in the same transaction as the change that causes it. Delivery is at least once and in no fixed order, so a handler leaves its changes unsaved, to be saved together with a receipt, and tolerates a repeat. Before an external call it checks that it still holds the lease. An event carries IDs, never personal data.
- A brand counts as approved only while `IVerifiedBrands` says so. Every feature that depends on it asks each time, never caches the answer, and stays within the approved categories and roles. It approves no product or campaign. Public facts about a brand come only from there, never from what an operator entered at registration.
- Private files are stored only through `IPrivateFileStore`. The API sends their bytes after checking the caller, and no storage address or key reaches a browser. The row is saved before the object, and an outbox handler deletes objects. Uploads are refused outside Development until malware scanning exists.
- A listing approval is for one exact submitted version, never for the draft. It counts while it is not withdrawn, its last day has not passed and `IVerifiedBrands` covers the category. Ask each time. Several versions of a product can count at once. An approval alone never allows showing a version in public.
- Every change to a product draft or its images takes the draft lock and is refused while a version waits. An image that any submitted version uses is detached from the draft, and its bytes are never deleted by that.
- Until chunks C09 and C13 of [R1-FS08](specs/slice-r1-fs08.md) remove it, the code still uses Payload as described here. Storefront content lives in Payload, and only the Content module calls it, with one service key and the brand named in every call. .NET decides who may do what and checks every reference. Payload repeats the content rules, has no admin screens and publishes nothing.
- Every storefront save records an exact version with a hash. Read only recorded versions, by ID, and check brand and hash each time. Never delete a content field or block type: refuse it on save and keep reading it.
- An acknowledged storefront version is a candidate, never permission to show it. A restriction does not clear it. The bytes behind a storefront image ID never change, and those of an image in a requested version are kept.
- Submitted versions, decisions and agreement acceptances are never changed or deleted. A released agreement text is never edited.
- Only `Origin.BackgroundJobs` runs background work, with its own database login. Missing or invalid `Operations` settings count as a recovery hold, so no real activity and no background work runs.
- Logs, traces, metrics and console output never contain submitted values, secrets or database error messages.
- The API defines the contract. After changing it, run `npm run api:update` and commit the OpenAPI snapshot and TypeScript types. Web apps call the API only through `@origin/api-client`.
- `src/Frontend` is an npm workspace with the Next.js storefront, two React/Vite portals, the Payload CMS, `@origin/api-client`, `@origin/ui`, `@origin/account` and `@origin/storefront-view`. Lint blocks imports between apps and between features. The storefront must work without JavaScript. Web apps make no role or permission decisions.
- Portal tests render the whole `<App />` and replace only the API, with `fake-api.ts`.
- Local runs keep their database and files. Anything that starts AppHost for a test passes `--Postgres:KeepData=false`, so that it never touches the developer's data.
- Pin exact versions in `global.json`, `Directory.Packages.props` and `src/Frontend/package-lock.json`. [R1-FS01](specs/slice-r1-fs01.md) records the accepted versions and the .NET upgrade dates.
- Run `node tools/verify.mjs` before handing off a change. It runs the checks that the change can affect, and `--all` runs every check. It is the only quality gate until CI exists. The [README](../README.md) lists the commands for setup, local running and single checks.
- The demo uses dependency-free Node.js generation in `tools/build.mjs`, catalogue and trust fixtures under `tools/`, and browser HTML, CSS and JavaScript under `site/`. Run `node tools/build.mjs` to regenerate pages and data. Set `OUT` to a scratch directory for a build check, and serve `site/` over HTTP for browser checks.
- Use `node --check <file>` for JavaScript syntax checks and `python docs/scripts/spec_index.py validate --all` for registry validation. The registry helper requires Python 3 and PyYAML. The repository has no CI workflow.

## Tracker and workflow configuration

See the project profile in [AGENTS.md](../AGENTS.md) and the [spec registry contract](specs/README.md). The registry uses actual tracker work-item IDs; the R1 plan's proposed identifiers stay in the planning document until confirmed and mapped.

## Source baseline

- [Product 0.7](PRODUCT.md) and [Architecture 0.6](ARCHITECTURE.md) record founder-confirmed direction. [BRD 1.3](BRD.md) and [TDD 1.3](TDD.md) record detailed R1 drafts. Formal sign-off, evidence closure, implementation and launch approval remain pending.
- The current demo's carts and sample reviews describe implemented demo behavior. Production direction defers those capabilities. The architecture document still cites BRD/TDD 1.1 and an earlier plan baseline in its scope summary, while [R1 plan 2.1](Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) explicitly traces to BRD/TDD 1.3. Reconcile those source references with the owners before approving affected specifications.
