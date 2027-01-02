# Coffee Collective — Technical Design Document

**Revision:** 1.3 | **Status:** Draft for Founder Review | **Date:** 2026-12-27  
**Release:** R1 — Discovery Foundation  
**Owner:** Founder / Technical Owner (confirmation pending)  
**Mode:** cp-architecture-design — Detailed, incremental refinement from TDD 1.2 (previously rebased from 1.1)  
**Approval:** Confirmed product, architecture and detailed discovery directions; no formal BRD/TDD sign-off, budget, implementation or launch authorization.

## 1. Purpose, scope and source control

Define R1 shared technical contracts: ownership, access, persistence, consistency, deployment, recovery and verification. No slice endpoints/physical DDL, implementation chunks, stories or code. PRODUCT 0.7 establishes direction; ARCHITECTURE 0.6 establishes architecture across R1–R3; BRD 1.3 is paired R1 business scope authority (retains BRD 1.2 canonical metric). This revision refines the TDD 1.2 technical baseline without rewriting upstream documents. Source fingerprints and revision inventory in §16. Previous SR-TD01 0.5 pin remains historical for 1.1; newer revisions inspected and reconciled for this draft only. No approved commercial proposal exists (cp-pm previously skipped, not budget approval).

**Final technical discovery:** TDD-D01–20, SR-TD01–06, PD-01–28, AP-D01–10, BRD-PD01–10, TDD-PD01–05 and SR-PD01–06 cover material architectural direction. No additional directional blocker prevents drafting. Unresolved exact attribute/legal/edit policy, guest identity legality, CMS version and tenant proof, all-surface media suppression, Thai search, event validity, stack/hosting/license/cost, restore and operational coverage remain blocking at affected specs, expenditure or launch. Do not infer proof or choose commercial policies silently.

| Release | Technical boundary |
|---|---|
| R1 Discovery Foundation | FEAT-01/02/03/04/08/11/14/16 basic/17. Identity, Seller, Catalogue, Content Integration, Discovery, Engagement (historical Personal), Dispute, Reporting, Notification/Audit and read-only queue. ~12 invited brands across Coffee, Tea, Matcha, Craft Chocolate, free outcome-based pilot subject to approved budget/terms; Private Preview then gated Public Beta. |
| R2 Marketing Pilot | Future Campaign and Membership modules, free manual entitlement, reserved inventory, approval/rotation, sponsored label and campaign reporting; no R1 runtime dependency; L3-M. |
| R3 Paid Membership Pilot | Future own-service manual billing/entitlement, optional packages, renewal/cancel/expiry and service remedy, L4 + applicable L1/L2/L3-M; not dependent on commerce. |
| R4/R5 | Automation, personalization, audience expansion candidates only. |
| Deferred commerce | No assigned release; FEAT-05/06/07, direct payment, bank/slip, checkout, stock quantities, delivery, PSP, payout, order quotas and merchandise reconciliation absent. L3-C/Payment if revived. Consumer member pricing FEAT-10 deferred; FEAT-12 personalization and FEAT-13 partner/advanced benefits later candidates. |
| Superseded | FEAT-15: company-funded seller-default compensation, reserve, seller or platform exposure cap/admission engine, automatic financial stop. Preserve seller obligations, independent platform liability and manual incident pause. |

No campaign/entitlement/billing schema stubs, jobs, endpoints, paid CTA, auction or synthetic marketing fulfillment in deployed R1. **Changed 2027-01-01:** the Campaign module may be built now and deployed switched off ([Release 2 handoff](plans/release-2.md)). This also applies to §4.1 and to the deployment rules below. Entitlement, billing and commerce stay out. R1 visibility relies on pilot eligibility, brand/listing approval, evidence validity and enforcement, not membership grant. Guest browsing and external purchase are free; no transaction integration or inferred sales. No microservices, Kubernetes, external broker/cache/search cluster, warehouse, community, reviews, AI recommendations or automated ad services. Maintain release capability controls server-side.

## 2. Architecture decisions and constraints

### 2.1 Historical TDD-D01–20 retained
The original table below is evidence of confirmed direction, not proof of library support. Current overlay §2.2 and architecture supersessions govern modified capabilities.

| ID | Confirmed direction | Rationale / trade-off | Trace (ADR / BRD) |
|---|---|---|---|
| TDD-D01 | Modular Monolith + Vertical Slice + CQRS command/query separation; selective DDD | One business deployment boundary; complex governance invariants isolated; avoid generic frameworks and service overhead | ADR-09; FEAT-01/03/08/14 |
| TDD-D02 | ASP.NET Core Identity authority; secure HttpOnly cookies; same-origin API/BFF | Central access control without browser bearer-token storage; session and CSRF discipline | ADR-07/09; BRD-D02/06/07/16 |
| TDD-D03 | Shared database/shared tenant schema; SellerId, server authorization, DB constraints | Low per-seller overhead, mandatory cross-tenant tests | ADR-10/13; BR-R1-02 |
| TDD-D04 | .NET owns business data/authorization; ~~Payload owns content/theme/blocks~~ Changed 2026-12-30: the Content module owns content/theme/blocks ([Architecture §3.1](ARCHITECTURE.md)); seller edits through Portal; ~~restricted CMS Admin~~ | Avoid competing business masters; integration and delegated-access complexity | ADR-02/03; BRD-D03/08/15 |
| TDD-D05 | One managed PostgreSQL instance initially per environment, ~~separate Business DB and CMS DB~~ Changed 2026-12-30: one Business DB; module schema/DbContext | Ownership and cost simplicity; shared failure/resource domain | ADR-10; BRD-VAL-08 |
| TDD-D06 | Next.js hybrid rendering; SSR governed/mutable data; static/ISR safe content only | SEO and timely governance; less CDN caching for catalogue | ADR-08; BR-R1-01/03/06 |
| TDD-D07 | TypeScript, TanStack Query, React Hook Form, Zod, shadcn/ui; local state default | Shared typed conventions; no global store by default | ADR-07/08; BRD-D08/12/23 |
| TDD-D08 | REST, OpenAPI, generated TS client, RFC 9457 Problem Details, API versioning | Contract consistency and compatibility; generation/check in CI | ADR-06/09; cross-feature |
| TDD-D09 | .NET controls business publication; ~~Payload draft/published versions~~ Changed 2026-12-30: immutable content versions as JSONB; version reference, Outbox, retry/reconcile | Eventual integration consistency; no distributed transaction | ADR-02/13; BRD-D03/08 |
| TDD-D10 | Selective cache, authoritative visibility, event invalidation, fail-closed when cannot verify | Prevent stale public exposure; restricted availability when authority fails | ADR-08/13/16; BR-R1-01/03 |
| TDD-D11 | PostgreSQL indexed filters, pg_trgm, normalized search; Thai spike; search interface | No extra search deployment until measured need | ADR-11; BRD-D04/10/11/12 |
| TDD-D12 | ~~Hangfire + PostgreSQL storage, separate worker, restricted dashboard~~ Changed 2026-12-28: our own PostgreSQL outbox dispatcher in a separate worker, with no dashboard. Operators list and replay failed work in the admin portal | Durable work/retry without message broker or a third-party job library | ADR-11; BRD-D23; [R1-FS03 §§5.2, 5.3, 8](specs/slice-r1-fs03.md) |
| TDD-D13 | In-process module contracts; PostgreSQL transactional outbox, idempotent handlers | Keep local invariants synchronous; durable side effects, at-least-once | ADR-09/11; BRD-D17/18/23 |
| TDD-D14 | ~~First-party usage events in PostgreSQL; scheduled aggregation and server-side business facts~~ Changed 2026-12-31: totals and monthly consumer–brand pairs in PostgreSQL, without stored events (§8). Reporting module ownership | Aggregate-only seller data; explainable counters; no warehouse | ADR-17; BRD-D21/22/25 |
| TDD-D15 | Notification module, durable jobs, email adapter, versioned templates; portal polling/refetch | Reliable important notices without websocket service | ADR-09/11; BRD-D23 |
| TDD-D16 | AWS Managed Services: ECS Fargate, RDS, S3, CloudFront | Managed infrastructure and familiar ecosystem; fixed cost/network/ops must be validated | ADR-04; BRD-VAL-08 |
| TDD-D17 | Local + Staging + Production; GitHub Actions, Docker images, path-based CI, manual prod approval | Isolated testing and controlled promotion; multiple deployment costs | ADR-06; BRD-D24 |
| TDD-D18 | Mandatory MFA for Operator, Roaster Owner and staff with sensitive capabilities (SR-TD05); host-only sessions, CSRF, rate limits, private evidence, secrets, audit | Reduce takeover, cross-tenant exposure and abuse; recovery procedures required | ADR-13/14; BRD-D07/16–19/22 |
| TDD-D19 | Risk-based xUnit, Testcontainers or Aspire-hosted PostgreSQL, Vitest, Playwright, architecture tests, contract checks, mandatory CI gates | Prioritize actual correctness and security, not coverage numbers alone | BRD §§6–7/11; ADR-09 |
| TDD-D20 | OpenTelemetry, structured logs, managed monitoring, automated backup/PITR, restore drill; preliminary RPO 1h/RTO 4h | Measure recoverability; targets not guaranteed | BRD §7; ARCHITECTURE §§9/11/12 |

### 2.2 Newly confirmed technical rebaseline decisions

| ID | Confirmed direction | R1 implementation boundary / trace |
|---|---|---|
| TDD-PD01 | Common Relational Fields + Typed JSONB Attributes | Catalogue versioned category schemas with typed .NET contracts + whitelisted indexed relational projections. AP-D02; BRD-PD01/06; BR-R1-11; TSP-06/TVAL-21 |
| TDD-PD02 | Immutable Published Listing Version + Mutable Draft (§4.3, changed 2026-12-31) | Exact published revision, reviewed only in the cases of §4.3, separate safe commercial facts, publication ack and independent validity/enforcement. AP-D08; BRD-PD02/07; BR-R1-12; TSP-02/04/08 |
| TDD-PD03 | Authoritative Media Delivery + cache only safe assets | Private origin/governed asset delivery checked for current eligibility, no CDN bypass; canonical/meta/redirect/sitemap/feed checks. AP-D03/08; BR-R1-15; TSP-04/15, CSP-SEO |
| TDD-PD04 | Query-time Feed (changed 2027-01-02: without Published Activity Records, §5.5) | Engagement reads followed brand facts and current eligible resources; no fan-out or feed service. BRD-PD04/09; BR-R1-16; TSP-08/18 |
| TDD-PD05 | Authenticated Pairs + Privacy-approved Guest Measurement | Reporting owns monthly distinct valid consumer–brand pairs, guests only under lawful identity/dedup policy; separate valid raw counts. AP-D07; BRD-PD05/10; BR-R1-17/18; TSP-09 |

All five are confirmed design choices, not approval of particular category schema, duration, consent, provider, workload or media latency. New shared contracts below are proposed details, except where required by upstream confirmed rules. No stack change: .NET 11 STS, ASP.NET Core Identity, EF/Npgsql, modular monolith/vertical slices, selective DDD, Next hybrid, React/Vite/TypeScript/shadcn, managed PostgreSQL, AWS, GitHub Actions. Hangfire was removed on 2026-12-28 (TDD-D12), and Payload on 2026-12-30 ([Architecture §3.1](ARCHITECTURE.md)). Where the text below still says CMS or Payload, read "the Content module" for R1. Exact versions/licenses/security support pending TSP-01/02/07. No external official docs or provider integration proof claimed in this rebaseline.

### 2.3 Strategic Pivot System Review decisions
| ID | Founder-confirmed review direction | Current trace |
|---|---|---|
| SR-PD01 | Approved Revision + Version-bound Commercial Facts | SR-PV01; FEAT-03; BR-R1-12; TDD §4.3 |
| SR-PD02 | Freshness of the whole brand by sign-in activity (changed 2026-12-31) | SR-PV02; FEAT-03; BR-R1-13; TDD §4.3 |
| SR-PD03 | Fail-closed Recovery + Reconciliation + Operator Approval | SR-PV03; FEAT-14; BR-R1-08/10/19; TDD §9.3 |
| SR-PD04 | Explicit Capability Matrix + Stage Approval Records | SR-PV04; BR-R1-10; BRD §10.1 / TDD §13.5 |
| SR-PD05 | BRD 1.2 canonical R1 metric + Current Eligibility for Feed | SR-PV05/06; FEAT-11/16/17; BR-R1-16/17/18; TDD §5.5/8.1 |
| SR-PD06 | Resolve remaining validation/feasibility by slice dependency; retain launch blockers | SR-PV07/08; BRD-VAL-03/06/07/08; TSP-06/04/15/18; CSP-SEO |

Confirmed directions only. No additional conditions from Founder. No new legal determination, commercial term, numerical threshold, validation evidence or authorization to implement/provision/launch.

### 2.4 Concept ADR and AP trace

| ID | Original decision | Original status / rationale / trace (historical) | Active disposition |
| --- | --- | --- | --- |
| ADR-01 | ASP.NET Core / .NET 11 STS | Confirmed direction; Validate patches, hosting, dependencies and upgrade plan | Retain AP-D01; TDD-D01/05/18 compatibility and upgrade pending |
| ADR-02 | Payload CMS | Confirmed direction; Code-first content blocks, Next.js integration; tenant isolation and licensing require validation | **Replaced 2026-12-30** by versioned JSONB in the Content module ([Architecture §3.1](ARCHITECTURE.md)); SR-TD02 stays |
| ADR-03 | Block-based storefront + theme customization | Confirmed direction; Flexible branding without arbitrary HTML or full page-builder complexity | Retain block/theme and tenant scope; expiry and content check AP-D08 |
| ADR-04 | Managed PaaS | Confirmed direction; Lower operational burden; provider, region and cost pending | Refine managed PaaS to AWS TDD-D16/SR-TD04; costs open |
| ADR-05 | Content & Storefront first | Confirmed direction; Foundation independent of Live Commerce; payment, legal, risk and pilot-budget validation in parallel | Revise to Discovery & Marketing-first R1–R3 (PD-20/AP-D10), commerce deferred |
| ADR-06 | Monorepo | Confirmed direction; Coordinated contracts and changes; independent build/deploy pipelines | Retain monorepo/path CI TDD-D17 |
| ADR-07 | React + Vite + shadcn/ui for both portals | Confirmed, supersedes Ant Design; Shared design tokens and components; complex tables/forms require explicit component selection | Retain React/Vite/shadcn/ui TDD-D07/08 |
| ADR-08 | Next.js + TypeScript + Tailwind CSS + shadcn/ui for storefront | Proposed baseline; SEO and hybrid rendering; replaces static-only production stack in PRODUCT.md subject to sign-off | Retain Next.js refined by TDD-D06/10 and AP-D03; safe SSR eligibility |
| ADR-09 | Modular monolith + vertical slices, selective DDD | Proposed baseline; One business codebase/database, API + worker processes; simplifies transactional order management | Retain AP-D01, TDD-D01/13; Campaign/Membership by stage |
| ADR-10 | PostgreSQL, separate Commerce/CMS databases on one managed instance initially | Proposed baseline; Low operational cost with ownership boundaries; shared instance failure domain | Revise name Commerce to Business; one DB per environment since 2026-12-30; no new commerce schema |
| ADR-11 | PostgreSQL-backed jobs and search first | Proposed baseline; Avoid Redis, broker and dedicated search until measured need | Retain PostgreSQL; own dispatcher TDD-D12, search TDD-D11; typed catalogue and analytics AP-D02/07 |
| ADR-12 | Direct transfer + one Slip Verification adapter + seller actual-receipt confirmation | Avoid handling funds; manual-only slip review is weaker and PSP payment deferred; API cannot independently prove all required attributes until validated; D01,D08; FEAT-05 | Defer entire merchandise payment/slip/payee implementation (PD-04), L3-C/Payment only |
| ADR-13 | Verified seller/payee and seller governance | No capacity engine; versioned agreement and contractual enforcement; FEAT-01/03/14; D27/29, SR-D04 | Extend brand/listing/campaign approvals and governance AP-D08; payee deferred |
| ADR-14 | Broad complaint and seller remedy workflow | No company payout; separate complaint closure from actual remedy; FEAT-08; D26–30, SR-D01/05 | Extend all complaints including external and own service, independent remedy; SR-TD03 |
| ADR-15 | Meter pilot usage/cost now; defer paid billing and quota purchases | Test pricing before building subscriptions; no hardcoded plans or automatic overage; D16–25; FEAT-09 | Revise usage baseline R1; manual free entitlement R2, paid own service R3; order quota superseded |
| ADR-16 | Server-enforced live-commerce and risk pause controls | Separate foundation from launch/financial approval; preserve existing order and claim handling; D15 (superseded; manual pause only),D21–22; §12 PRODUCT | Revise capability controls by activity L1/L2/L3-M/L4; L3-C dormant, pause preserved |
| ADR-17 | Basic PostgreSQL usage/governance reporting | Proposed; metric definitions and legal requirements pending; FEAT-16; VAL-51 | Extend first-party marketing/cohort analytics AP-D07; no GMV or sales inference |

| ID | Confirmed direction | Applied architectural outcome |
|---|---|---|
| AP-D01 | Retain Existing Stack + Modular Monolith + AWS | §§2–3,9; use TDD-D01–20 where unaffected |
| AP-D02 | Common Relational Fields + Typed Category Attributes | §4; catalogue schema + category registry, no EAV-first or four service stacks |
| AP-D03 | Next.js Hybrid Rendering + Authoritative Eligibility | §5; eligible indexable content only |
| AP-D04 | Campaign and Membership modules in modular monolith by release | §§3,6; R2 free, R3 paid |
| AP-D05 | PostgreSQL Transactional Reservation + Fixed Capacity + Contextual Rotation | §6.1; no oversell, independently enforce display |
| AP-D06 | Versioned Package + Typed Entitlement + Manual Billing + Transactional Allowance | §6.2; own fees only, local transaction |
| AP-D07 | First-party Events + PostgreSQL Aggregation + Hangfire | §7; R1 baseline before R2 attribution |
| AP-D08 | Extend Authoritative Visibility + Versioned Approval + Explicit Capability Controls | §§4–5,8,10 |
| AP-D09 | Retain/Revise 19 Spikes + 3 Candidate Spikes by Dependency | §13; no completion or new committed TSP IDs |
| AP-D10 | Architecture R1–R3; BRD/TDD 1.2 focus R1; incremental replan | §§12–14; no downstream rewrite now |

No service decomposition or general-purpose CMS of our own, seller-per-DB, EAV-first schema, separate category app, search cluster, static-only public catalogue, unrestricted CMS access, cross-site identity tracking, event-sourced feed or automated paid runtime. Alternatives reviewed in ARCH 0.6; revisit only with evidence and explicit scope/cost approval.

## 3. System topology and module boundaries

### 3.1 Context and proposed AWS deployment topology

Logical flows, not a provisioned AWS design or service availability commitment. Separate environment instances and principals. Exact region, subnets/endpoints, route/origin security, sizing and availability topology are feasibility outputs.

```mermaid
flowchart TD
    G[Guest / Consumer] --> WEB[Public host / CloudFront]
    R[Brand Owner / Staff] --> RP[Roaster host / CloudFront]
    O[Operator] --> AD[Admin host / restricted access]
    WEB --> NX[Next.js SSR / ECS Fargate]
    RP --> SPA[S3 private SPA origins]
    AD --> SPA
    WEB --> EDGE[Same-origin /api routing via ALB]
    RP --> EDGE
    AD --> EDGE
    EDGE --> API[ASP.NET Core Business API / ECS Fargate]
    NX --> API
    API --> BDB[(RDS Business DB)]
    WK[.NET Worker / ECS Fargate] --> BDB
    API --> EV[S3 private evidence]
    WK --> EV
    API --> PM[S3 private origin for governed media]
    WK --> PM
    WK --> EM[Email provider adapter]
    API --> OBS[Managed monitoring]
    WK --> OBS
    NX --> OBS
    G -. Verified external purchase channel .-> SHOP[Brand external site / contact]
```

One Business database runs on one managed PostgreSQL instance initially (per environment). No payment-service arrows. External links are neither platform transactions nor integrated checkout. The public frontend and two portal SPAs are the only surfaces. The API and worker are two runtime roles of the same modular monolith and may scale independently; Next.js is a separate runtime process, not an independently owned business service.

| Runtime | Responsibility | Access |
|---|---|---|
| Public storefront | Next.js TypeScript/Tailwind/shadcn; SSR, SEO, content rendering, public/consumer flows | Authoritative public API; private preview only through authorized server path; no DB or service credentials in browser |
| Brand Portal (roaster-portal) | React/Vite SPA; onboarding, catalogue, content editor, freshness and brand updates, complaints, appeal, own aggregate analytics | Same-origin API; seller scope checked per operation |
| System Admin | React/Vite SPA; brand/listing approval, governance, taxonomy, queue, analytics | Same-origin API; operator role + MFA; restricted editorial handoff |
| Business API | ASP.NET Core Identity and business modules; synchronous requests, query projections | Private RDS Business DB; private storage |
| Worker | Outbox dispatcher and handlers, reconciliation, aggregation, notifications | Same code/module contracts; dedicated job identity and limited credentials; no public endpoint |

Brand images stay in our own private storage, in a bucket of their own, and only .NET reads and writes them (decided 2026-12-30, [R1-FS08](specs/slice-r1-fs08.md)). The Content module separates the brands, and every row of storefront content is keyed by its brand.

Governed media is delivered only through an authoritative controlled public route; direct unguarded CloudFront/S3 origin access forbidden. Only independently safe immutable static assets use ordinary CDN caching. The controlled route may stream protected bytes after check; exact routing/cost/latency must pass CSP-SEO/TSP-15. No public signed URL fallback that bypasses eligibility.

### 3.2 Module ownership and dependency direction

Modules remain code/data boundaries, not separate services. Shared schema per module, not per seller; SellerId immutable tenant key. Identity owns authentication; Seller owns business membership/capabilities. API and worker share module contracts and implementation; The Content module owns content only.

| Module | Owns | Current contract / trace |
|---|---|---|
| Identity | Identity account, platform role, security state and host-scoped session/MFA | Authenticated actor context and revocation; Foundation, BR-R1-02/04 |
| Seller (Brand) | Invitation, membership/staff delegation, reviewed business details and external channels, optional documents without expiry (changed 2026-12-31), agreement validity, pilot eligibility, brand restriction | Current eligible brand/profile/evidence/channel and grants; FEAT-01/14 |
| Catalogue | Product common fields, typed category/taxonomy, variants, immutable approved listing version/draft, commercial price/availability, freshness, listing evidence and restrictions/recall | Current eligible listing candidate and exact approved version, category projection, validity; FEAT-03/04/14 |
| Content Integration | Versioned content as JSONB, .NET publication intent/ack and content suppression, storefront/editorial and brand-update publishing references | Exact approved CMS version/asset binding, publication and safe content facts; FEAT-02/17 |
| Discovery | Read orchestration and eligible search/filter, related, new release, sitemap/meta/redirect projections | Candidate IDs only until authoritative eligibility, organic rank; FEAT-04/17 |
| Engagement (historical Personal) | Favorite, Follow, BrandUpdate; query-time following feed, without stored activity records (changed 2027-01-02, §5.5) | Own relationships and chronologically eligible activity, committed relationship facts; FEAT-11 |
| Dispute | Complaint, case participant, private evidence/messages/internal notes, decision/remedy and appeal case/decision | Case access, action facts and resource-owner enforcement command; FEAT-08/14 |
| Reporting | Totals, monthly consumer–brand pairs and their definition (§8) | Own brand plus operator aggregate; no domain authority; FEAT-16 |
| Notification | Inbox, durable notice/email intents/attempts/templates | Minimal notices and failure facts; BRD-D23 |
| Audit / Action Queue | Owning transaction audit append contract, authorized unified query projection | Links to resource-owner commands with recheck; no independent workflow |
| Campaign/Membership | Future ownership reserved conceptually in ARCH 0.6 | No runtime, tables, jobs or feature dependencies in R1 |

Keep module-local vertical slices for commands/queries and complexity-focused domain entities. No mandated event sourcing, separate read DB, generic aggregates or MediatR. Seller/Catalogue/Content Integration expose narrowly scoped current facts; a composition-layer visibility contract evaluates them without circular dependencies. Discovery/Engagement are consumers only; they do not change approved versions or resources. Dispute owns appeal decision, resource owner executes and acknowledges; independent restrictions stay. Reporting and Notification consume facts asynchronously, not authority. No separate Risk/Compensation module.

### 3.3 Dependency and transaction rules (shared baseline; implementation evidence pending)

- Modules expose narrowly scoped in-process application contracts, not EF entities, DbContext or table access. Direction: endpoints/vertical slices → module application contracts → own persistence/integration; domain has no dependency on UI, other persistence, Payload or AWS SDK. BuildingBlocks holds only small shared primitives (actor context, time, IDs, outbox, audit, Problem Details).
- Identity owns authentication and platform roles; Seller is the sole owner of seller organization membership and delegated capabilities. Identity establishes actor; Seller resolves active membership and eligibility; Catalogue/Content Integration use explicit Seller contract; Discovery and Personal query current authorized visibility; Dispute calls Seller/Catalogue/Content Integration authorization/enforcement contracts, never writes their tables; Reporting/Notification consume published facts, not domain authority. Avoid cyclic module dependencies; read-only orchestration permitted at composition layer.
- Single owning module transaction by default. A cross-module synchronous invariant must have explicitly designed local transaction semantics, lock ordering and failure rules; never assume separately scoped DbContexts automatically share transaction. No cross-DB transaction or direct join into CMS DB. Durable cross-owner effects use outbox; query-only reporting projection may read published contract/projection, not another owner's mutable tables.
- Synchronous security and visibility checks must not be deferred to jobs. For race-sensitive state changes check authorization and current state at commit using concurrency token/conditional update and correct DB isolation/locking where needed. A seller cannot write/publish a product into a stale approved state.
- No ambient trusted admin capability based solely on frontend route, SellerId or background job source; pass a validated actor or constrained service identity plus ownership data. Architecture tests enforce module references and ownership.

## 4. Logical data model and persistence

### 4.1 Ownership and principal logical entities

UTC instants and opaque stable IDs, local Bangkok display; versioned business-day and reporting calendar pending. Business and CMS DBs separate on one managed PG instance per environment. EF Core DbContext/schema per module, unique/composite constraints for tenant references, scoped credentials; no cross-owner persistence. Physical DDL and endpoint details eventually belong to cp-to-spec.

| Owner | Logical records | Integrity |
|---|---|---|
| Identity | User, platform role, auth/MFA/session/security state | Unique normalized login, protected keys, revocation |
| Seller | Brand, Invitation, StaffMembership, VerificationReview/Evidence, VerifiedChannel, AgreementAcceptance, EnforcementAction (warnings and restrictions of brands, products, updates and storefronts, changed 2026-12-31), PilotParticipation | Active membership, approved role/category scope without an end date (changed 2026-12-31), exact agreement and channel versions |
| Catalogue | Product, CategorySchemaVersion, TaxonomyTerm/Version, ListingDraft, ApprovedListingRevision, ListingReview, ListingEvidenceRef, Variant/CommercialFacts, FreshnessConfirmation, Recall | SellerId consistency, append immutable approved compliance version; draft concurrency; typed JSONB and verified projections; current validity independent |
| Content Integration | ContentBinding, PublicationIntent/Ack, ApprovedCmsVersionRef, GovernedAssetBinding, BrandUpdate publication refs | Unique current intent/version generation; exact immutable CMS reference or validated fallback |
| Discovery | Eligible read projections, normalized fields, slug/redirect references | Derived only; never authorization; stale projection suppressed |
| Engagement | Changed 2027-01-02: Favorite, Follow, BrandUpdate (§5.5). Catalogue owns Restock. | Unique relationship per consumer/product or consumer/brand; query-time eligibility |
| Dispute | ComplaintCase, CaseParticipant, EvidenceRef, CaseMessage, InternalNote, CaseDecision, RemedyAssessment, SLAHistory, AppealCase/Decision, ExecutionRef | Optional external reference, no order required, case/remedy distinct, scope-safe access |
| Reporting | Changed 2026-12-31: DailyCount, EngagementPair, EngagementMonth, FinalMonth (§8.1) | Valid permitted dimensions, distinct month/consumer/brand, versioned metrics, dedup, no raw seller exports |
| Notification | Notification, EmailIntent/Attempt, TemplateVersion | Idempotent event/recipient purpose, minimal payload |
| Infrastructure | Outbox, HandlerReceipt, audit append records, queue read projection | Own transaction, lease/receipt/replay; job not business authority |
| `content` schema | Storefront versions as JSONB with a hash, images, publications (replaces the CMS DB, 2026-12-30) | Module migrations; the application login cannot change or delete a recorded version; stable business refs, no business approval write |

### 4.2 Typed category persistence (TDD-PD01)
- Common relational representation does not imply public mutability. Separate stable internal ProductId/SellerId and pointers from revision-bound common fields (category, title, public slug/redirect references as applicable, description, claims, approved variant structure and media). Draft common values are mutable but only the immutable approved revision or verified projection keyed to that revision may supply public content. Current price/availability facts are separately version-bound under §4.3; all exposed URL/slug changes must satisfy current approved references and eligibility policy. Common/filterable facets are governed relational fields or indexed typed projections; not arbitrary JSON paths or dynamic SQL from consumers.
- Category payload stored as typed JSONB on ListingDraft/ApprovedListingRevision with explicit schema discriminator/version. .NET closed category contracts (Coffee, Tea, Matcha, Craft Chocolate), serializer and validator reject unknown/invalid keys/types, invalid enum/taxonomy tags and incompatible category combinations; preserve display values separately from search normalization. Allowed values and required/optional fields are controlled by system schema + operator taxonomy; free notes text only, sanitized, cannot create facet or avoid claims review. Illustrative attributes in BRD §6, no final dictionary or legal claims assumption. Multiple taste groups and one valid primary where applicable; no mandatory coffee attributes for other categories.
- Schema evolution: version every contract; additive optional fields if backward compatible, explicit migration for changed meaning/required fields; no silent mutation of approved revision. Validate existing draft and approved data on version changes. If compliance/current accuracy not provable hide affected listing pending review; retain prior readable versions and history. Index projections produced from validated approved facts atomically with relevant owner changes or reconciled with version check; stale projection cannot determine visibility. Prefer typed projection equality/range index/pg_trgm evidence over blanket JSONB GIN. Exact schema, index design, weight units, variant price/availability, Thai normalization/ranking and migration mapping depend on BRD-VAL-03/08/TVAL-07/21; TSP-06.
- Proposed prices integer minor units with explicit currency; no checkout calculation or settlement. No quantity/stock ledger. Variant identity and commercial state scoped to approved variant structure; topology changes involving compliance reviewed. Validate allowed current price/availability policy before specs.

### 4.3 Listing publishing, review and version consistency (TDD-PD02)
**Changed 2026-12-31.** An approved brand publishes a listing without an operator, and only its latest version counts. A version in review is hidden until an operator passes it, and no earlier version takes its place. [R1-FS07 §3](specs/slice-r1-fs07.md) has the rules. In this document, "approved listing revision" and "current approved version" now mean the latest published version that is not in review. Text that requires approval before publishing, or keeps an earlier version visible during a review, no longer applies. Everything about exact versions, acknowledgement, freshness and restrictions still does.

**Freshness changed 2026-12-31.** It belongs to the brand and no longer to each revision. Seller records the last day on which the brand signed in, and all its listings are hidden after 90 days until it confirms once. [R1-FS10 §3](specs/slice-r1-fs10.md) has the rules. The freshness text below and SR-PD02 no longer apply, except that the state is derived on read and never depends on a job or an email. Live price and availability follow SR-PD01, with the values and rules in the same spec.

Immutable ApprovedListingRevision is Catalogue-owned exact approved compliance content/reference, distinct from mutable draft and separately governed commercial facts. Brand approval, listing review, acknowledgement, evidence validity, commercial availability, freshness and restriction are independent axes. Approval never follows a mutable pointer.
- Draft edits validated and reviewed if new/sensitive; material field classification and required evidence version/validity under legal/operational matrix. Fail closed on unknown edit classification, no auto-publish. Approval command checks actor, current draft version, current brand/evidence and restriction; create immutable approved candidate with evidence refs and audit. Publication intent pins candidate plus exact CMS content/media version; prior public pointer remains until matching ack and current eligibility. Version conflict or stale ack rejected. Technical acknowledgement may establish current revision while freshness is still unconfirmed; it does not authorize serving.
- Price/availability updates can use separately typed commercial fields only per approved non-sensitive whitelist, current approved variant/version anchor and compare-and-set; do not copy draft, create unreviewed variant/claim, or mix sensitive pending fields into view. Need validated truthful rendered combination; if conflict, hide or require new review. Draft edits never mutate prior approved revision; safe prior version may remain during review **only** while current rights, accuracy, freshness, evidence and governance permit. On unsafe old version revoke eligibility immediately; CMS publication cannot restore.
- Record approval/version/policy, decision and active pointer history; earlier immutable version not authorization. New intent and outbox atomic; current generation and eligibility rechecked on acknowledgement and public reads. Reconcile outbox, CMS and reference mismatches; no cross-DB atomicity assumption. The exact version reference of SR-TD02 is the contract; Catalogue immutable approved compliance revisions remain mandatory.
- Freshness: own confirmation timestamp/version, derive due/stale from authority time + approved policy on read, not only scheduler; reminder jobs for due and operator queue; batch confirmation per item with version/current authorization/evidence/state check and explicit outcomes (no blanket success or override). 30/60 days proposed, not approved; define calendar, effective period, thresholds, resumption and evidence before activation. Stale hiding and purchase link denial independent of availability or membership. Job outage does not keep stale item visible. Restore requires all current checks; safety/recall restriction independent.
- Test races: draft edit vs review; brand suspended while publishing; old ack after newer version; expiry without reminder job; bulk confirmation concurrent restriction; safe old version with unapproved pending draft; price change while sensitive draft pending; expiry/restriction and recall overriding all. TSP-02/04/08/19 and CSP-SEO.

**SR-PD01 — explicit public listing composition contract.** Catalogue owns the active acknowledged approved revision and commercial fact version. Proposed logical view contract:
- Resolve ProductId/SellerId and current active acknowledged ApprovedListingRevisionId; approval candidate awaiting CMS acknowledgement is not public authority. Only stable identity, references and owner state may be obtained from unversioned record; public claims/title/category/description/tags/notes/variant structure/media from exact approved revision or validated revision-keyed projection. Content Integration supplies exact matching acknowledged CMS/version/asset references, not mutable latest content.
- Join only whitelisted non-sensitive commercial fields with matching SellerId, ProductId, ApprovedListingRevisionId, VariantId (where applicable) and current commercial concurrency token. Validate references, compatibility, scope, active pointer at commit and current authoritative read. Price/availability changes never copy sensitive draft or carry forward from a different variant structure via implicit join. On new approved publication, initialize validated version-bound facts from an explicitly reviewed/confirmed compatible set, or keep affected listing/CTA unavailable until complete; no automatic transfer of mismatched values. Unknown/incompatible/missing fact => fail closed for affected listing or CTA under approved policy, never fabricate price or availability.
- Compose a coherent eligible view from current state and exact references; search/index/CMS cache/metadata/OG/media/feed may reuse validated version-keyed facts only with current visibility, freshness and approved composition checks. Reject stale projections referencing wrong revision or commercial fact; filter before counts/facets/pages. Use owner read contracts and coherent local DB read/conditional current version checks for race-sensitive composition; no cross-DB snapshot guarantee. Test mutation across reads and late ack; if uncertain suppress response/CTA. No separate service/snapshot copy of mutable master beyond the already approved immutable revision contract.
- Shared catalogue specs define minimal category dictionary and field classification before dependent implementation: common vs typed specific fields, required/optional, valid units/values, schema version, variant/price/filter semantics, permitted claim/evidence categories, explicit sensitive field and non-sensitive whitelist. Exact policy pending BRD-VAL-03/02, VAL-54/59 and TVAL-07/21; no dynamic EAV or universal claims.

**SR-PD02 — current revision confirmation contract.** Confirmation references SellerId/ProductId/current acknowledged ApprovedListingRevisionId, actor, verified instant and applicable freshness policy version; compare active pointer and authorization/evidence/restriction at commit. A request for A after B becomes current fails with per-item stale version outcome; bulk handles each item atomically per owner operation (no inferred all-success). Draft-only edit may leave A confirmed if still truthful and eligible, but B cannot inherit A confirmation. Initial B confirmation may be recorded only through explicit version-specific lawful confirmation after current acknowledged version is established; no silent refresh from publish. If unconfirmed, suppress under approved freshness policy until required confirmation. Technical acknowledgement/current approved pointer is distinct from public serving eligibility and must not require pre-existing confirmation of a newly acknowledged revision; authorized confirmation of that current acknowledged revision while hidden is permitted subject to all other applicable checks and never bypasses restrictions. Precise initial confirmation/publish workflow and due/stale timing need Founder-approved spec, not a new hardcoded window. For stale A, reconfirm only when all independent legal/approval/governance checks allow. Do not reset required evidence expiry or restrictions. Due/stale evaluated at read from authoritative current version and approved policy/clock even if worker fails. Test A/B race, bulk mixed state, publication acknowledgement race, expiry and job outage. BR-R1-12/13; BRD-VAL-03/VAL-64; TSP-04/08/19.

### 4.4 Files, privacy, retention and governed media
Separate S3 private evidence from governed media origins and safe public assets with per-environment credentials. Evidence metadata owner-specific; bytes not in CMS public content, logs/events or CDN. Quarantine, size/type/content checks, malware strategy, immutable refs, scoped short-lived private evidence access after current permission, logs redacted; no guessable path, unsafe executable or arbitrary uploaded HTML. Revoke access on current check, acknowledge already downloaded copies cannot be retracted. Retention/deletion/legal hold and backup handling depend on policy. Public governed media is not equivalent to safe immutable public media: exact approved resource/version/asset reference required on delivery, no direct object access, signed URL/cache bypass. If a formerly safe asset becomes revocable, remove from safe path and reconcile; object-store and CDN behavior tested; §5.3. TVAL-15, BRD-VAL-05/06.

## 5. Publication, storefront, discovery, SEO and engagement

### 5.1 Shared eligibility contract (BR-R1-01/03/06/12/13/15)
Composition checks stage capability, current eligible brand/identity/terms/evidence and no restriction, approved exact listing (where relevant), current evidence and freshness, acknowledged exact publication, approved/eligible referenced resources and media, current relevant availability for purchase CTA. Editorial independent content has own governing state; referenced resources filtered. Personal queries retain private relationship remove path without exposing revoked content. Missing/unknown authority = fail closed. Suppression authoritative at commit for subsequent checks; in-flight/external cached copies cannot guarantee retraction; validate race policy and origin behavior. Do not let projection, cache, job, CMS flag or prior approval override current authority. Evaluate before facets/counts/metadata/pagination and related/feed use; never reveal restricted rows by counts or slug. Discontinued direct URL behavior pending BRD-VAL-03; no buy link. Coming Soon/Sold Out eligible display but CTA disabled. Verified current destination, disclaimer, approved link ID and server-check at redirect; no arbitrary URL, bank instructions or order creation; no login requirement, no fail-open due to analytics error. Anti-open redirect/SSRF/abuse validation TSP-19.

### 5.2 Publishing contract (TDD-D04/09/10, SR-TD02, TDD-PD02)

```mermaid
sequenceDiagram
    participant P as Authorized Portal / Operator
    participant A as .NET owner
    participant D as Business DB
    participant W as Worker
    participant S as Public SSR
    P->>A: Publish intent for exact approved revision and content reference
    A->>D: Validate current ownership/approval/eligibility; commit intent + outbox
    A-->>P: Pending (not published success)
    W->>D: Claim durable intent
    W->>D: Read the exact version
    W->>W: Check brand and hash
    W->>D: Conditional technical ack if intent/state still current
    S->>A: Check current visibility and approved version
    A-->>S: Eligible version or hidden
    S->>A: Fetch only the approved version
```

- **No CMS in R1** (decided 2026-12-30, [Architecture §3.1](ARCHITECTURE.md)). Every save adds one immutable version with its content as JSONB and a hash, in the same transaction as the audit record.
- .NET controls business eligibility (including editorial policy); the Content module owns storefront content and its versions. Brands edit and preview through the Portal. Editorial tooling is open and belongs to R1-FS14. Editorial content also needs .NET publication authority before it is public.
- Atomic intent/outbox with current brand/listing approval and content version. Worker reads the exact version, checks its brand and hash, and conditionally acknowledges only the matching current intent/version/generation. Newer edits, unpublish, suspension or termination supersede old intent. Acknowledged content reference must pin exact version; never blindly fetch "latest". A failed or stale acknowledgement leaves intent pending/failed/superseded; operator can inspect retry/reconciliation. If previous approved version remains valid, it may be served only after current eligibility and version match; never serve unauthorized draft/old version after revocation.
- Publisher retries bounded with backoff; a request that is not acknowledged within two hours ends as failed, and content whose brand or hash does not match is never returned. If no safe match, keep hidden. No distributed transaction; state transition audit includes actor, reason, correlation, version and outcome. Suspension is committed in .NET synchronously and effective for new requests; invalidation is asynchronous accelerator, not the enforcement mechanism. Race test with simultaneous publish/suspend and delayed old job mandatory.
- Themes: approved palette/token values, predefined typed block registry, bounded media; no arbitrary HTML/CSS/JS. Brand storefronts have five palettes and the blocks hero, story, gallery, products, announcement and contact, with plain text and no links (confirmed 2026-12-30, [R1-FS08 §3](specs/slice-r1-fs08.md)). A brand chooses one of three templates, which fixes the order, and fills in, hides or shows each part (confirmed 2026-12-30, R1-FS08 revision 2). A draft can hold unfinished parts. Completeness is checked when publishing is requested, and unfinished or hidden parts are never shown to customers. Rich text and allowlisted links remain open for editorial content. Renderer handles unknown block schema safely (omit or fail closed with diagnostics); version block contracts and preview against same schema. Propagate authorized product references through visibility checks.

SR-TD02: Published Version Reference is the primary shared contract (owner/SellerId where applicable, ContentId, approved exact version). Recorded content versions are immutable, so this is the contract in use. If a separate published snapshot is ever needed, bind it to owner/version, verify integrity and access, apply current .NET visibility on every governed request, and reconcile/purge according to policy. Snapshot storage details remain spec-level. No fallback waives isolation or governance tests.

The review rules of §4.3 apply to every listing publish intent; an approved brand publishes its own listings. Brand updates and editorial follow current governing state; publication activity emitted only on committed matching acknowledgement, not draft/edit. Failed integration leaves safe previous version only as allowed under §4.3; otherwise hidden.

### 5.3 Authoritative media delivery and SEO (TDD-PD03)
| Surface | R1 delivery contract |
|---|---|
| Safe static JS/CSS/independently non-governed assets | Versioned immutable CDN only with classification proof; no private/authenticated response or potentially revoked listing asset |
| Homepage/category/search/related/collection/new releases | Server query current eligibility before counts, pages and embedded references; SSR wherever governed. No stale approved projection bypass. |
| Product/brand detail, editorial/SEO meta/OG | Current exact eligible version checked on direct path and metadata generation; structured facts mirror visible fields, no fake offers/rating/sale |
| Canonical/sitemap/redirect | Eligible canonical route only, bounded dynamic generation, old slug redirect only to eligible current target; faceted permutations/private routes excluded or noindex as approved; no robots.txt access control |
| Favorites/following feed and preview | Authenticated private responses/no shared caches; preview authorized and noindex; no suppressed resource exposure |
| Governed asset route | Server resolves stable asset reference, approved owning version/current eligibility and current resource mapping before byte delivery; private origin, no public direct S3 link, no CDN cache bypass; cache-control prevents shared reuse, also validate browser cache behavior |
| Outbound | Recheck approved destination and eligibility/availability at navigation; permit lawful navigation even if analytics unavailable, record coverage gap |

Proposed governed media route serves from restricted origin via validated stream/proxy; bounded content length/media type and scoped read identity, no open proxy or untrusted URL. Resume/range/error/thumbnail transforms and alternate host/origin behavior must retain checks; do not expose raw signed URLs valid after revoke. Costs and latency measured with representative crawler/media load. If too costly, reduce image variants/size or disable unsafe delivery rather than relax restriction. External browser downloads/social preview caches/crawler copies cannot be forcibly retracted; suppress platform-controlled response, request removal per policy, record evidence. TSP-04/15 and CSP-SEO warm caches, delayed invalidation, out-of-order ack, authority outage, direct asset/origin, sitemap, OG and feed. No production cache/route configuration claimed validated.

### 5.4 Search and related products (TDD-D11, TDD-PD01)

PostgreSQL indexed normalized searchable fields; pg_trgm candidate for similarity/prefix-like matching, structured indexed filters and bounded pagination. Introduce small search interface returning candidate IDs/ranking plus filter metadata; authoritative eligibility applies before result page/count/facet construction. Use deterministic ordering with ID tie-break; no dynamic unvalidated SQL. Thai/English titles, mixed-script, Thai combining marks, spelling variants, transliteration and free-text tasting notes require representative dataset benchmark; do not assume Thai tokenization/relevance. Normalization policy preserves original display values. Four confirmed tastes (สดชื่น, หอมหวาน, นุ่มนวล, เข้มข้น), multiple selections and exactly one primary selected where applicable. Central taxonomy; seller free-text notes complement master values. Proposed OR within filter, AND across filters, eligibility-matched variant price and min/max display; exact semantics/availability, currency, weights and null/tie rules pending. Validate query bounds, limits and abuse controls. Only consider alternative Thai search engine if tested quality/latency fails and cost/security implications approved (no new search cluster by default).

Category-specific facets from validated schema and indexed eligible values, typed range/category validation and bounded expressions. Related products contextual category/taste/tag relevance, current eligibility before output; no user behavior profile, paid ranking or fabricated ratings. Explicit stable ranking/tie-break policy, exclude target itself, support cross-brand discovery where relevant; exact weights, variant and null semantics pending sample tests. New Releases uses first approved publication occurrence, not last edit timestamp. No search engine switch absent measured need and approval.

### 5.5 Published activity and query-time Following Feed (TDD-PD04)
**Changed 2027-01-02.** There are no activity records and no events for the feed. Engagement reads the modules directly on every request: first publications and restocks from Catalogue through `IDiscoverableProducts.ListNewsAsync`, and its own updates. So nothing can lag, be replayed or show an old copy. The entries cover 90 days, in order of time and then ID, 20 on a page with a keyset cursor. Where the text below speaks of activity records, receipts or an outbox, this paragraph replaces it. [R1-FS16 §5](specs/slice-r1-fs16.md) has the design.

**Restock rule, decided 2027-01-02.** A product is on sale if a size of its published version is available. News is recorded in `catalogue.restocks` when a product that was on sale has been off sale for at least 24 hours and is on sale again, at most once in 7 days. One that comes too early is not recorded later. Taking down, reviews and operator actions do not count as going off sale. This settles the restock part of BRD-VAL-03 for synthetic data.

**Measured 2027-01-02** on a laptop (Intel Core Ultra 5 225H, 31 GB) with 10,000 products of 200 brands, 2,000 updates and 2,000 restocks: for a consumer who follows all 200 brands, 95% of 200 requests by 10 readers took at most 174 ms, without errors. The target is 500 ms.

Engagement consumes committed source facts from Catalogue/Content Integration, creates immutable activity references with stable source event/resource/version/type/brand, first publication occurrence UTC and idempotent receipt. Activity types new release, restock, short one-way brand update only; define restock transition and repost limits under BRD-VAL-03. New release first ack only; edit/replay not new timestamp; restock requires approved truthful transition; update on published ack and approved current claims/content. No fan-out consumer timeline, no extra service or personalization. Query own current follow relationships then eligible activity resources, chronological occurred/publication instant plus stable ID tie-break, bounded keyset pagination proposed. Filter current brand/product/content/version/availability restrictions before rendering; no stale activity snapshot exposing content. Keep safe unavailable private reference only if policy permits and never restricted fields; unfollow removes entries; remove own relationship despite restriction. Activity replay and late delivery idempotent, use occurrence not processing time, ordering/duplicates tested. Outbox lag visible; no live fanout or push. Index by brand/time/type as justified and measure query/joins at representative follow sizes. Foundation source fact contracts precede producers, feed consumes facts without dependency cycle. TSP-08/18, CSP-SEO. FEAT-11/17, BR-R1-16.

**SR-PD05 — historical activity vs current view.** Activity event ID/type/original occurrence, brand/resource ID and approved source revision are immutable historical facts, not the current public payload. On read, resolve current eligible resource via §4.3/5.1, not the historical snapshot; safe newer approved revision may supply current facts without removing valid historical occurrence or generating a new-release timestamp. Restock occurrence is historical: if product now Sold Out or Coming Soon, show current availability and no purchase CTA, not “available now”; any copy indicating past restock must be unambiguous. If activity itself revoked or resource currently hidden, omit from feed without restricted text/media. No new occurrence for edit/replay/republication; exact restock transition/repost limits remain BRD-VAL-03. Fixture: release A → safe update B → restock → sold out; release timestamp unchanged, old activity does not serve draft or outdated buy CTA, suspension hides all and unfollow removes. BR-R1-16, TSP-08/18, CSP-SEO.

## 6. Shared API, event and integration contracts

### 6.1 HTTP/clients (D08)

- REST versioned path e.g. /api/v1; feature-owned resource routes and explicit command intent for governed transitions. OpenAPI is generated from endpoint contracts and checked in CI; generated TypeScript client in shared package, no manual drift. DTOs separate from persistence, no overposted role/SellerId/verification state. Backwards-compatible additions within version; breaking change explicit version/migration and staged client rollout.
- Validate input at server boundary even when Zod checks client. Standard RFC 9457 Problem Details (type/title/status/detail/instance as appropriate plus stable safe error code, trace correlation, field errors); no stack traces, PII, document refs or tenant enumeration. Unauthorized vs forbidden vs hidden-resource policy defined per spec, avoid existence leaks. Standard status semantics including conflict for stale state/version and throttle response; UI handles consistent error/empty/loading/expired session. Paginate and cap list/filter/export size; stable sort; concurrency token or ETag where useful, reject stale mutation with conflict.
- Mutations requiring replay safety (invitation accept, publish, enforcement, submitted complaint, outbound notice) use operation-specific idempotency key or stable unique intent plus transaction constraints with same actor/resource/payload; repeated same operation returns original result, conflicting key rejected. Favorites/follows use uniqueness/idempotent add/remove. Never blindly retry unsafe mutations in browser after timeout. API authoritative response, TanStack Query refetch/invalidate relevant keys (including tenant and actor); clear private caches on logout/seller switch.
- Dates ISO UTC; display as Thai local time; versioned business-day policy. Currency and units explicit. No actual endpoint list or payload schema until story/spec; shared contract version and test fixtures govern client/server compatibility.

### 6.2 Durable effects and scheduled jobs (D12/13)

In-process synchronous contracts for business invariants; PostgreSQL transactional outbox for durable asynchronous effects. Change, relevant audit and outbox insert atomically in **owning** transaction. Proposed envelope: eventId, type, schemaVersion, occurredAt UTC, producer, aggregateId/version, sellerId where relevant, correlation/causation IDs, minimal payload (no private evidence bytes/tokens). Version event contracts; additive changes tolerant readers, incompatible type/version explicit. Suggested facts (not final names): SellerVerified/EnforcementChanged, ListingApprovalChanged, FreshnessConfirmed, ProductVisibilityChanged, PublicationRequested/Acknowledged, PublishedActivityRecorded, ComplaintDecisionRecorded, AppealOutcomeRecorded, FavoriteChanged/FollowChanged, NotificationRequested.

- Worker polls/claims outbox with bounded lease/recovery; persist dispatch progress in the outbox itself, within a DB connection budget. The outbox is the only record of waiting work, so there is no separate job store to reconcile. Scheduled work, such as reminders, rollups and cleanup, has no scheduler yet and needs one in the slice that first uses it. Design claim/work/receipt to handle a crash at any step; duplicate dispatch acceptable and deduped by eventId + handler/recipient/operation as applicable.
- Idempotent handler receipt and local effects atomic for purely DB operation. For CMS/email/cache calls do not claim exactly-once; use stable external operation key where supported, verify state before retry, conditional monotonic updates, store attempts/result, reconcile partial failure; bounded retries with jitter/backoff, terminal failure surfaced to authorized operator. Dead-letter/quarantine and explicit replay with audit; no infinite retry, no silent deletion. Replay does not bypass current tenant/state authorization or duplicate notices/remedies.
- Worker process separate from API (prevent duplicate background servers unless explicitly configured and tested), startup/health dependency checks, job timeout and bounded concurrency. There is no job dashboard. Operators with MFA list failed work and replay one item at a time with a reason, through audited API endpoints that never show event content.

### 6.3 Notification and operational queue (D15)

Event-driven inbox and durable email intents (templates versioned), adapter selected after deliverability/privacy/cost spike; AWS SES candidate only, not confirmed. Portal polling/refetch, no WebSocket. Notices for invites, brand/listing verification and correction, freshness due/hidden, case requests/decisions, urgent suspension/enforcement, appeal outcomes and reminders according to reviewed matrix. Email minimal information, safe link to authenticated/verified tracking, no evidence or internal notes; consent and required communications distinction reviewed. Retry failure visible in queue with human fallback; failed email cannot undo state transition or by itself prove notice received. Track event/recipient/version, attempts and delivery evidence separately, no guarantee of inbox receipt.

Unified queue queries authorized read entries (owner module key, type, severity, deadline, status, assignee if approved, deep link); urgent/overdue from case and governance facts/versioned calendar; source module rechecks state/permission at action time. Show projection as-of and stale/degraded warning, reconcile missing entries; operator may find current cases directly if projection lag. No new workflow service. Case deadlines never depend on email success or browser clock; calendar, evidence complete event and SLA policy approved before production.

### 6.4 External dependencies

| Integration | Direction | Evidence status / failure handling |
|---|---|---|
| AWS target | ECS Fargate, RDS, S3, CloudFront, proposed ALB/ECR/Secrets/monitoring | Chosen direction, no region, account, quote or deployed test; TSP-12/13/15/17/18 |
| Email | Adapter; provider TBD (SES candidate) | Unverified; TSP-10; retry + operator fallback |
| Outbox dispatcher | Durable background work in PostgreSQL | Own code, proven locally by TSP-07, TSP-08 and R1-FS03; AWS and production load untested |
| External purchase channels | Verified external URL/contact only, no commerce API | Verification/disclosure and routing test TSP-19; disable on revoke/unavailability |
| Slip verification, bank, PSP, billing, delivery | Deferred | No R1 integration/spike dependency; original payment gates required before L3-C if commerce revived |

Additional versioned facts for listing review/approval pointer, freshness, publish ack and first release/restock/brand update use owner transaction + outbox; no private evidence/claims payload beyond opaque refs. Analytics event contract §8 defined before instrumented producers; committed facts not inferred from client. Reporting/Engagement projections can replay independently with current authority at read, cannot grant visibility. API compatibility tests cover category schema versions, stale draft conflict, private preview and governed asset routing. No R2 marketing or R3 fee contracts required by R1.

## 7. Identity, security, privacy and governance

### 7.1 Auth and authorization (D02/03/18)

Changed 2027-01-02 for consumers: they have accounts, tables and sessions of their own in the Identity module, separate from operators and brands, also with the same email. They sign in with a provider, without a password. Signing in with an emailed code is built, but off by default. The consumer area `/api/v1/consumer` uses `SameSite=Lax` cookies and checks the exact storefront origin instead of an anti-forgery token. [R1-FS15](specs/slice-r1-fs15.md) has the rules. Where the text below differs, it holds for operators and brands only.

ASP.NET Core Identity is sole business identity authority. One identity can have distinct scoped sessions on public/brand/admin hosts, not cross-subdomain shared cookies; same-origin API routing/BFF per host. No browser localStorage/sessionStorage auth token or third-party seller CMS credentials. Host-only cookie (no Domain; Secure, HttpOnly, Path=/ and appropriate SameSite policy; consider __Host- naming), TLS, rotate session on sign-in/elevation, anti-forgery tokens for cookie-authenticated mutating endpoints, explicit origin validation and authorization server-side; CORS deny broad cross-origin. Security stamp/session revocation and current membership/role/verification check on each privileged action; avoid stale role escalation. Protect ASP.NET Data Protection keys centrally with durable, environment-isolated restricted key store, rotate and back up appropriate keys; test multi-task session consistency, expiry, revocation and restore. Clear private caches at sign-out/change seller. Operator, Brand Owner and staff with sensitive capabilities (including private evidence access) mandatory MFA; recovery, lost factor enrollment, owner transfer, privileged reauth and emergency operator access audited, verified and policy-gated. Non-sensitive staff/consumer MFA policy pending; default least privilege. Sensitive capability grants require MFA enrollment and verified session before use; deny access after factor/session revocation. Exact capability matrix remains TVAL-04. No self-grant operator, no shared owner login.

| Actor | Scope / permission |
|---|---|
| Guest | Public eligible reads, verified external click, rate-limited complaint intake and email verification; no personal lists or private data |
| Consumer | Own favorite/follow/feed and own complaint access; public reads |
| Brand Owner | Confirmed active membership; own verification/store/catalogue/listing drafts/freshness/approved channels/brand updates, staff invite/basic delegation, own case/appeal and aggregates; owner-level operations restricted; MFA |
| Brand Staff | Explicit delegated capabilities inside current own SellerId; no owner-level powers by default; membership revoke immediate privileged denial; mandatory MFA for sensitive capabilities |
| Operator | Authorized verification/taxonomy/editorial/complaint/enforcement/appeal/report actions; MFA, purpose-limited evidence access/audit; no silent bypass |
| Worker | Scoped service role for narrow operation, seller/content/version correlation and owning module policy; reject arbitrary caller-selected tenant |

Exact permission matrix/account recovery/ownership transfer BRD-VAL-01; propose deny-by-default, no bypass on admin route or service credential. Seller selection is context, not authority. Every API, background work, file access, direct URL, report/filter, CMS nested reference and preview obtains server-confirmed actor/tenant scope; enforce record SellerId and consistent keys; test ID tampering, cross-seller relationship and stale membership. Restricted CMS editorial auth must be delegated from central identity or equivalently verified operator-only bridge; cannot become second independent business identity/authorization authority. Validate with TSP-02/03/14; no native unrestricted CMS seller admin.

### 7.2 Complaint tracking and governance (BRD-D16–20, D26–30)

Guest complaint accepted without order; email verified before secure case access. Proposed single-purpose cryptographically random short-lived one-time verification/tracking invitation token stored hashed, bound to case and email, rate-limited, exchanged for case-scoped session/access; revoke/expire/reissue safely, no guessable sequence or URL token leakage/referrer/logs; do not confuse a verified email with proof of payment. Registered complaint access by authenticated owner. Operator-mediated communication, separate confidential internal notes; share necessary lawful evidence with specific seller/case participant only, not entire file history or email. Cases may have no seller/product link; don't force R1 transaction. Sensitive evidence access records purpose and audit. Apply anti-spam and abuse controls without removing guest complaint access; accessible escalation path for urgent issues.

Proposed case and remedy states as BRD §6, distinct axes: Submitted/Triage/Awaiting Information/Under Investigation/Decision Issued/Closed; remedy Not Applicable/Pending/Fulfilled/Unfulfilled. Case decision does not imply external refund receipt; record seller-reported evidence and operator finding separately, unresolved closure explicit, no platform payment action. No THB 1,000 cap, exposure or reserve, no blanket historical seven-day limit. D30: review within 3 business days after required evidence complete; seller remedy 3 business days as applicable; urgent channel. Exact start/pause/calendar/holidays/definition of complete, category-specific remedy and appeal SLA pending BRD-VAL-04/VAL-16/17/49/53. Store due-date inputs, changes, reasons, timestamps and calendar version, schedule reminders and overdue queue; no automatic remedy/penalty.

Enforcement: Operator warning, urgent temporary suspension, product/content/seller suspension/termination according to reviewed policy, record actor/reason/evidence, scope, start/end if applicable, agreement/policy version, notice and outcome. .NET visibility is authoritative immediately after committed decision for new authorized checks; propagation targets/edge race tested. Appeal submitted by affected seller; Dispute owns case/evidence and operator decision; resource owner executes restriction changes and acknowledges outcome before reinstatement is reported; do not auto-reinstate on time/appeal; independent restrictions preserved. Suspended sellers retain separately authorized complaint/appeal access, not public publishing. Operator workflow covers no seller response and unresolved remedies; no automatic refund guarantee. Terms, notice, appeal, product-safety/urgent routing and duties need written legal/governance review, not established here.

### 7.3 Security baseline and data protection

- Threat model: account takeover, cross-seller IDOR, CMS service misuse, stale moderation, exposed case media, phishing/external redirect, abuse/spam, XSS/upload, CSRF, SSRF, dependency/supply-chain, analytics reidentification, backup/data restore exposure. Risk-based tests mandatory, unresolved critical findings block launch.
- Input limits, parameterized queries, encoding/sanitization/CSP/security headers, origin/TLS checks, rate limits per actor/IP/risk and operation; CDN/WAF optional after sizing; application enforcement mandatory. No sensitive query/route tokens in logs; no raw request bodies, secrets, identity docs, private notes or tracking tokens in telemetry.
- Separate per-environment secrets and DB roles; AWS IAM task roles, restricted secrets manager access, GitHub OIDC deployment identity candidate; patch/vulnerability/license checks and documented break-glass. Public CDN origin locked down; API and private storage not directly accessible outside approved routes. No production data in local/staging; synthetic or approved anonymized fixtures only.
- Audit append for privileged access/state changes (actor, target, seller/case context, action, reason, safe diff/reference, correlation, UTC, outcome). Restrict audit reading and tampering, version policy by purpose; propose append-only DB permissions and restricted backup, not unbounded immutable PII or a cryptographic nonrepudiation claim. Log access to private evidence, investigate alerts, record deletion/retention actions where appropriate.
- Data classification public/operational/personal/restricted evidence/secrets; minimization, purpose, disclosure, retention, deletion, access request/incident processes, approved processor/location and backup retention. No data collected purely for speculative commerce. Legal/privacy notice, agreements and compliance owner review separate gates; exact retention periods, lawful bases and statutory reports not inferred from architecture.

Additional R1 governance: urgent listing/product safety take-down and recall coordinated through existing Seller/Catalogue/Content Integration/Dispute, no internal order record. Preserve affected scope/version, evidence, decision, seller contact and lawful notice/authority route; disable public listing/links/media; notify identifiable affected people only with lawful basis, do not represent all purchasers identified. Closed + Unfulfilled after documented recourse is valid; partial/uncertain proof never represented Fulfilled. Platform service complaints accepted in R1 but fee remedy and campaign delivery later. Identity/agreements/food claims checklists and independent listing approval before public display; required document, legal category scope and expiry remain open. All media routes check current restrictions, including preview authorization; abuse controls do not suppress legitimate complaint access.

## 8. First-party marketing analytics and pilot measurement (TDD-D14, TDD-PD05)

**Changed 2026-12-31:** totals and monthly pairs replace stored usage events, scheduled recomputing and watermarks. [R1-FS11](specs/issue-79.md) has the rules and the design, and [TSP-09](specs/issue-97.md) the evidence.

The Reporting module keeps totals, and for a limited time which signed-in consumer engaged with which brand in a month. It never keeps what a person viewed, clicked, favorited or followed. No third-party cross-site tracking, fingerprinting, purchase attribution or conversion claim. Nothing is counted unless the stage control `visitor_events` allows it, and it stays closed until the notice, purpose and retention are approved. The public pages, redirects, favorites and follows that call it come with R1-FS12 and R1-FS16, and reports with R1-FS19.

### 8.1 Qualified-pair contract

This is version 1 of the definition. A later version applies from the start of a month and is recorded here.

- **Pair:** one consumer and one brand in one calendar month in Bangkok, with at least one favorite addition, follow addition or valid outbound click. More of them, also for other products, stay one pair. The same consumer and another brand are another pair. Views never make a pair, nor does a favorite or follow that already existed. Removing one keeps the pair.
- **Totals:** views, outbound clicks, favorite additions and follow additions are counted per brand, Bangkok day and product, with guests apart from signed-in consumers. Every counted fact adds one, also a repeated click, a favorite added again and a brand's visit to its own page. The numbers can be inflated, so never use them for ranking or payment.
- **Guests** get no identifier. They are in the totals and never in the pairs, so never present the pairs as the whole audience.
- **Left out:** known bots, requests without a user agent, and prefetches. The headers are never stored.
- **Contract:** `IMarketingCounts`, called within the visitor's request after every check for showing the brand or product. It never throws and holds the visitor up for about a second at most. Favorites and follows use it too, and not the outbox, which would keep who favorited what.
- **Storage:** the API adds totals up in memory and saves them every 2 seconds. A crash loses about 2 seconds. A pair is saved at once, by its key.
- **Closing:** 30 full days after a month ends, the worker saves its number of pairs per brand and deletes the pairs. A closed month never changes, so past months cannot be recalculated, not after a correction, a new definition or the deletion of an account.
- **Coverage:** the metric `origin.marketing.failures` and the history of the stage control show what was not counted. R1-FS19 decides how a report shows this, and when a number is too small to show.
- **Access:** a brand sees only its own totals, never names or personal histories. Operators see totals. Disclosure for a complaint is authorized separately.

Canonical metric SR-PD05: only a favorite addition, a follow addition or a valid outbound click qualifies, as BRD 1.3 FEAT-16 says. The broader "qualified product discovery" of PRODUCT 0.7 §12 adds no fourth fact. Open: Legal's approval (BRD-VAL-05, TVAL-10) and VAL-62.

### 8.2 Pilot and outcome evidence

| KPI | Proposed hypothesis from PRODUCT 0.7 | Definition to confirm |
|---|---|---|
| Participation/activation | ~12 / ≥10 active | Invited vs approved vs active eligible published brands |
| Published products | ≥100 | Current eligible published listings across four categories |
| Monthly unique visitors | ≥3,000 | Cannot be measured, because guests have no identifier (decided 2026-12-31). Do not infer it from views. |
| 30-day return visitor rate | ≥20% | Cannot be measured, for the same reason |
| Cross-brand discovery | ≥25% | Eligible visitor cohort visiting multiple brands, denominator pending |
| Valid outbound clicks | ≥300/month | Valid brand-directed intent, not sales |
| Monthly Qualified Consumer–Brand Engagements | baseline first; no approved numeric target | BR-R1-17; pairs of signed-in consumers only (§8.1) |
| Unmanaged critical incidents | 0 | Definition, monitoring, response and owner approval pending |

~12 invited 4-category pilot, 30-day review; caps, time and targets pending, no automatic graduation, expiry, paid activation. Measure traffic source, engagement, seller activation, governance SLA/remedy independence and actual measured operating time/cost. Product hypotheses are not SLA or code gates. R2 campaign attribution/impressions and free manual entitlement only future phase concepts, R3 paid entitlement, paid cohorts/cost and service billing only later; R1 no GMV/order/ROAS. Founder elects Graduate/Iterate/Pause after actual evidence. TSP-09/18/19; TVAL-10/22.

## 9. Infrastructure, delivery and reliability

### 9.1 AWS design refinement (TDD-D16/17/20)

Proposed initial deployment design: managed containers rather than Kubernetes. Use ECS Fargate independent task/service definitions for Business API, Worker and Next.js; build immutable Docker images and publish to ECR. S3 private static origins for two portal SPAs with CloudFront; route each host's /api/* to Business API via authenticated/locked-down origin and ALB or equivalent verified routing. Next.js SSR via CloudFront dynamic behavior to Next origin; no cache for governed/authenticated responses. CloudFront behavior/ALB route forwarding, TLS, DNS, allowed host, cookies/headers/query forwarding, cookie isolation, caching and origin security are TSP-03/04/12, not proven configuration.

| Layer | Proposed AWS treatment | Key validation / trade-off |
|---|---|---|
| Network and edge | VPC, private workloads/RDS, controlled egress, TLS and DNS; ALB/CloudFront public origins restricted; least-privilege security groups; consider WAF | Region/data location, routing, NAT vs endpoints, private origin connectivity, egress and ALB cost; no blanket direct public task access |
| Compute | ECS Fargate services for API/Next and worker; health checks, task IAM, deployment rollback; ECR image digests | Three runtime roles, memory/CPU, min/max tasks, independent scaling, graceful job drain; no unverified autoscaling/HA guarantee |
| Data | RDS PostgreSQL one instance per environment, one Business DB with distinct application, worker and migration principals, limited connection pools | RDS resource contention, pg_trgm support, backup retention, restore, instance class, Multi-AZ decision and cost pending |
| Storage | S3 separate private evidence and governed media private-origin and safe static asset stores, private static portal origins; per-env IAM and encryption, object version/recovery strategy | File safety, lifecycle, private download/access review; authoritative governed media routing with private origin; only safe assets cached, prior copies limitation; storage/egress costs |
| Secrets and access | Secrets Manager candidate, environment-specific KMS/encryption policy, task roles, CI deployment OIDC candidate | Role policies, rotation, secret leak scan and key persistence/recovery |
| Observability | OTel SDK/exporter, AWS-managed logs/metrics/alerts (CloudWatch candidate), budget alarms | Signal fidelity, redaction, sampling, retention, costs and notification delivery |
| Email | Provider adapter; SES candidate | Domain verification, delivery/bounce, region/account/production access, privacy and cost; no external provider chosen by D16 itself |

Separate Local (Docker Compose or equivalent local API/worker/PG/CMS; fake email), Staging (isolated AWS credentials/data, synthetic test; representative topology), Production (separate data/credentials, least privilege, manual gate). Decide account/VPC isolation and staging availability schedule with founder; no prod records in staging/local. No campaign, entitlement, billing or live commerce routes in any R1 deployment. Staging preview and public production flags server-enforced, allowlisted authentic users/sellers before Public Beta. Production configuration and incident pause must not depend solely on client flags; preserve legitimate complaint/appeal routes during suppression. Do not enable public beta when configuration missing.

**Known sizing drivers:** approximately 12 invited brands across four categories, 3 application surfaces, 3 container roles, 1 logical DB on 1 RDS instance per deployed environment initially, 2 portal static origins, public media/private evidence, egress/edge, jobs and email. Unknown catalogue/media volume, visitors/concurrency, peak search, evidence size/retention, notification and case rates, job cadence, log volume, operator hours, acceptable availability and region. Fixed-cost baseline may exceed the concept's illustrative THB 2,000–5,000/month; it is neither a quote nor approved cap. Measure minimum viable/staging/production configurations, NAT/ALB/RDS/worker/monitoring/backup/CDN/storage/requests/egress/email/security, tax/FX and founder time. Cost alarms/limits alert operator; not automated seller exposure capacity. R1 cost model must exclude slip calls/checkout; include actual costs with operating contingency, review cadence, pause criteria and separate later release estimate. cp-pm not mandatory for draft, but actual quotes and founder budget approval remain mandatory gates. No AWS resources purchased or configured here.

SR-TD04 stage profiles: Local Docker Compose; isolated Staging available for integration/acceptance on an approved schedule; Private Preview minimum viable AWS profile with all applicable security/backup/legal controls; Public Beta sized by load and recovery evidence; Growth capacity/HA only on measured need. Approve cost forecast and spending ceiling before provisioning each paid profile (including paid spike resources). No production data in local/staging. AWS remains selected; no region, sizing or HA commitment inferred.

### 9.2 CI/CD and migration governance (D17/19)

Monorepo with lockfiles and pinned toolchain/SDK/image versions, generated API client and block contracts. GitHub Actions path filters accelerate independent changes; shared contract, lockfile, infrastructure, identity/security, module dependencies trigger all affected checks (do not skip dependent builds). PR required checks: formatting/lint/typecheck, unit/integration, architecture rules, generated OpenAPI diff and contract compatibility, dependency/license/secrets and vulnerability scans, build, critical Playwright tests on representative environment. Reproducible artifacts, reviewed change lineage, ECR image digest, environment config and migration artifact retained. Deploy staging first, acceptance/security tests, approved schema transition and manual production approval required; no automatic prod release. Environments use least-privilege principals and audited manual emergency override (policy TBD, no waived launch gates).

Business migrations module-owned EF Core in controlled job with migration lock/ordering; the outbox tables belong to each module's own migrations. Do not run uncontrolled migrations concurrently on horizontally scaled API/worker startup. Additive expand/backfill/contract across compatible releases; API/events/block revision compatibility during independent deployment; keep old handler versions until backlog drained or explicitly migrated. No destructive changes on rollback path without verified recovery. Evolve data via explicit migration; validate pre/post row counts, integrity, tenant/visibility, publication/outbox reconciliation. R1 is planned greenfield; no live migration confirmed; sample brand catalogue/onboarding imports and data quality TBD, no legacy bulk migration commitment. Use synthetic seed data, nonfinancial mock only. Binary/application rollback preferred when schema compatible, otherwise forward corrective migration or coordinated restore; never promise recovery by code rollback alone.

### 9.3 Observability, recovery and incident management (D20)

Instrument API, SSR, CMS bridge, worker, database timings and outbound email with correlated trace/operation IDs, structured redacted logs and metrics; no secret, evidence, email, token or payment details in trace/labels. Proposed AWS-managed log/metric/alert pipeline; sampling, retention, high-cardinality dimensions, SLO windows and cost validate. Observe error rate and p95 latency on key routes, auth failure/rate-limits, CMS version mismatch and publish lag, outbox age/retries/terminal failures, queue/job lag, visibility check failures, complaint urgency/SLA and unresolved remedy outcomes, email delivery failure, aggregation freshness, connection pools/CPU/storage, backup health and cost. Alerts have owner, threshold, runbook, escalation and acknowledgement; urgent support coverage needed for D30. No automated financial action from metrics.

Preliminary recovery targets for R1: RPO at most 1 hour and RTO at most 4 hours (D20), subject to workload, architecture, region/topology, key and evidence lifecycle tests, approved cost and human coverage. Not a contractual SLA or proof. Proposed automated RDS backups/PITR, S3 object recovery/versioning for required data, protected environment configuration/secrets/key backup and deployment artifact lineage. Align retention/erasure rules with backups and legal/operational approval. Single RDS instance is shared failure domain; no confirmed Multi-AZ, cross-region DR or zero-downtime guarantee. Assess shared DB contention and failure cost before choosing separation/HA.

Restore drill: choose recovery point and isolated environment; restore both logical DBs to consistent instance checkpoint or explicitly reconcile their temporal divergence; verify required S3 evidence/media versions and key/config access; reestablish credentials; hold public visibility and external email jobs fail-closed/paused; compare references, version binding, seller enforcement, case/evidence and audit integrity; reconcile orphaned CMS/publication/outbox/notification state, approved listing version and governed asset refs, feed activity facts, reporting watermarks and freshness and idempotency receipts; safe replay (don't resend externally unless needed/authorized), aggregate rebuild where needed; verify auth/revocation and negative-tenant tests; measure actual RPO loss and RTO end-to-end before operator/founder reopening. A DB-only PITR test is insufficient for multi-system consistency. If target missed, review resource/restore plan and trade-off with founder, not silently waive. Incident pause suppresses affected public routes/content and unsafe writes while retaining isolated complaint/appeal support and guidance; log operator actions, notify affected actors per approved policy, validate runbook. Run staging restore before launch, cadence TBD.

R1 sizing additionally includes crawler bursts, guarded media streaming/egress, typed JSONB/relational index selectivity, listing review and freshness/recall workload, feed queries per follow count, marketing totals and monthly pairs (changed 2026-12-31, §8). Proposed reduced stage topology/asset sizes subject to exact safety checks, stage quote and approval. No infrastructure provisioned; no region/patch/price guarantee. Dependent migration: typed attribute schema version migrations and immutable approved history, event version compatibility for activity/analytics, reindex projections and verify source versions/current eligibility after deploy/restore. Rollback never reopens hidden listing or broadens identity policy. Do not apply real migration until scope/data inventory and approved plan.

### 9.4 Governance-safe restore, controlled reopen (SR-PD03)
Avoid restore-point regression of governance and privacy state. Before restore/recovery or rollback, set recovery hold over public publishing/media/search/outbound/feed and unsafe job dispatch; deny if gate/authority unverified. Hold persists separately from restored business data (approved operational/environment control, restricted credentials); never automatically release because old restored record says active. Maintain lawful safe case/appeal access or approved alternate channel as applicable, reconcile queued cases/notices without duplicate actions.

1. Record recovery timestamp/affected environment and scope; restore isolated Business/CMS DBs, storage and identity keys coherently as §9.3. Compare recovered state with surviving authorized governance/audit/notice/incident/approval and deletion/revocation evidence after the checkpoint; include product/brand/content/asset restrictions, safety recalls, publication generations, required evidence/links, staff/session/guest case grants, retention/deletion requests, stage approvals and remedy/appeal owner acknowledgements. Do not infer absence of action from missing logs.
2. Reconcile with responsible resource owners, idempotently reapply necessary restrictions/revocations and lawful privacy actions through owner contracts, record source/actor/time and decisions. Verify storage/object access, case rights, restored audit and event receipts; quarantine ambiguous jobs and notifications, never replay old publication/grant blindly. If completeness/current authority not established, quarantine affected resources/actors and preserve suppression; if loss scope unknown, hold affected public capability in full. No promise of recovering facts outside RPO; no separate distributed ledger mandated.
3. Test negative authority, active listing composition/freshness, safe guest case, privacy deletion/restriction, current stage matrix and media/SEO paths. Operator records recovery evidence, unresolved scope and explicit decision; only release verified scoped capability after Operator approval plus existing applicable Founder launch/reopen authorization. Unverified resources remain suppressed. Record actual loss window, elapsed RTO/RPO, incidents and exceptions; no silent waive, no automatic activation.
4. TSP-17 restore drill adds scenario: checkpoint precedes product recall, staff revoke, deletion request and gate pause, restored old state must not expose data/allow role/republish; surviving evidence reconciled and actor approval recorded, missing evidence remains held. TSP-15/19 support private data and access checks. D20 RPO 1h/RTO 4h preliminary unchanged; drill pending. No recovery proof obtained in this revision.

**Governed media cost and capacity dependency (SR-PD06/SR-PV08):** Before production AWS profile approval, CSP-SEO/TSP-04/15/18 measure representative crawl/browser traffic, warm/cold origin, image size/variants/range/transform, p95 delivery latency, authoritative read/DB load, cache-safe hit rate, network/egress and estimated monthly AWS cost per stage, including founder operations. Approve target, workload and quote with Founder against Pilot Budget before provisioning. Scope down image size/format/variants, safe asset caching or disable unsafe path if needed; never relax eligibility for cost. No extra Redis/CDN layer or separate service without measured need and reviewed variance. No provider quote or performance evidence obtained.

## 10. Quality targets and verification

Numbers below except D20 preliminary targets are **proposed for calibration**, not user-approved SLA or test results. Representative workload, datasets, measurement window, browser/device/language mix, test environment, budget and exception policy must be approved (BRD-VAL-06/08).

| Quality attribute | Candidate target / invariant | Verification |
|---|---|---|
| Authorization/privacy | Zero known cross-tenant/case evidence leaks and privileged bypass in acceptance suite; default deny | Negative authorization and file/preview/report tests; threat review |
| Governance visibility | No newly served governed response after committed suspension when current authority checked; fail closed on unavailable authority; latency/edge-media cleanup target TBD | Simultaneous publish/suspend, stale index/cache/CDN, direct URL/metadata/favorites/featured/external link, dependency fail tests |
| Availability | Proposed 99.5% monthly public browse availability measured at edge; define planned downtime/exclusions and operator support | Synthetic probes, load/failure test, cost review; not SLA |
| Performance | Proposed p95 500 ms for typical business read API excluding network/client; public mobile experience measured by Core Web Vitals (targets to calibrate) | Workload/SQL/explain plans, representative Thai content/data/mobile test; concurrency targets TBD |
| Accessibility | Proposed WCAG 2.2 AA for critical flows; Thai-first responsive UI, keyboard/focus/error behavior, supported browser matrix TBD | Automated checks + manual keyboard/screen reader and mobile test |
| Data recovery | RPO <= 1h, RTO <= 4h preliminary confirmed direction, actual values unvalidated | Full restore drill §9.3 incl. CMS/object refs |
| Async freshness | No silent terminal job failure; daily analytics candidate, queue/publish lag threshold TBD | Simulated fault/duplicate/crash/replay, aggregation and projection reconciliation |
| Complaint SLA | 3 business days after evidence complete for review, seller 3 business days as applicable; expedited routing separately | Calendar/timezone/holiday simulation and staffed end-to-end drill, no automatic refund |

Risk-based verification strategy (TDD-D19):

| Level / tool | Required focus |
|---|---|
| xUnit | Seller/catalogue eligibility, complaint/remedy independence, concurrent transitions, deadlines/calendars, dedup, rule invariants and problem responses |
| xUnit + real PostgreSQL (Testcontainers or Aspire-hosted) | Real transaction, constraints, module ownership, race cases, outbox failure/retry and PG job/search behavior; do not substitute in-memory DB for integrity tests |
| Architecture tests | Module dependency direction, no cross-module DbContext/entity references, API versus worker composition, prohibited commerce modules/routes and private data boundaries |
| Contract tests | Generated OpenAPI client compatibility, versioned events and blocks, scoped content/preview/version, notification/email adapter, schema/migration compatibility |
| Vitest | UI validation, errors, stale/session reset, local state, tenant-scoped query keys, accessible component behavior and pure display rules |
| Playwright | Guest discovery, owner invitation/verification/staff, publish/storefront, variants/taste search, favorite/follow/feed, four category approval and freshness, governed media/SEO, secure guest complaint, operator triage/suspend/appeal, audit/report, external link disclaimer and no checkout |
| Security/negative tests | Cross-seller/guest case IDOR, CSRF, role/session revocation and MFA, upload/storage access, CMS privileged path bypass, tampered links, cache poisoning, PII redaction |
| Resilience/performance | CMS partial failures, outbox crash after dispatch, old event after new suspension, email outage, worker restart, query load/DB contention, restore/drain/reopen |

Critical controls include suspended seller/product direct link, search facets/metadata, stale SSR/cache, seller reinstatement retaining independent product restriction, case access during suspension, incomplete evidence and unresolved outcome, duplicate event, no leak of notes/follower identities, verified-channel change, revoked staff, unavailable authority and no R1 payment instructions. Mandatory CI evidence green, unresolved critical/security/governance defects block release; any noncritical exception documented and approved. Unit coverage target not prescribed. Acceptance by founder/operator is separate from CI pass and business KPI evaluation; all tests currently planned, not executed.

### 10.1 Added R1 critical verification contracts (all unexecuted)
| Evidence family | Required outcome / negative tests | Trace |
|---|---|---|
| Typed category persistence | Invalid schema/version/value/tag, category mismatch, retired taxonomy, variant/pricing and tenant isolation; projections consistent with validated version; migration does not mutate approval | TDD-PD01, TSP-06, TVAL-07/21 |
| Immutable approvals | Brand approval not listing approval; stale draft/ack rejected, price-only update independent; a version in review is hidden and no older version returns; draft never public | TDD-PD02, TSP-02/04/08 |
| Freshness | Due/stale derived despite job outage, batch partial outcomes, no stale link or automatic recall reversal, independent restrictions | BR-R1-13, BRD-VAL-03, VAL-64 |
| SEO and media | All-platform paths (direct, SSR, content block, OG, canonical, sitemap, redirect, facet/count/related/feed, media/range/origin) current authority; warm cache/outage/race and private preview no leak | TDD-PD03, CSP-SEO/TSP-04/15 |
| Feed | First publication and restock/update facts dedup, chronological order, no edit bump, own follow/unfollow private, ineligible item filtered, replay safe | TDD-PD04, TSP-08/18 |
| Analytics | Changed 2026-12-31 (§8.1): pair fixture, guests excluded from pairs, bots and prefetches left out, repeated facts one pair, month boundary, closing a month and deleting its pairs, failure metric, own-brand access; click not sale | TDD-PD05, TSP-09 |
| Governance | Urgent safety action and media disable, external seller-led recall without order data, Closed + Unfulfilled, preserve complaint/appeal during pause; execution ack and independent restriction | LG-D10/11, TSP-19 |
| Stage boundary | No R1 campaign, membership/billing/commerce schema or surfaces, no seller-default compensation; gate missing = denied real activity | AP-D10, TSP-19, §13 |

Critical security, privacy, governance or approval-version failure is a blocker, no implied pass from document review. Original 99.5%, p95 500ms, WCAG 2.2 AA and cadence remain proposals only; D20 RPO 1h/RTO 4h preliminary, none measured.

### 10.2 System review acceptance extensions (all planned)
| Finding | Negative verification / pass condition | Existing evidence |
|---|---|---|
| SR-PV01 | Mutable common title/claim and new draft cannot leak to public output; version-mismatched price/variant rejected; SEO/feed/media reflect coherent exact eligible composition even under concurrent publish | TSP-02/04/06/08 |
| SR-PV02 | Confirm A after B active rejected, B does not inherit A freshness; per-item bulk outcome, job outage, expiry and independent suspension | TSP-04/08/19 |
| SR-PV03 | Restored old state before recall/revoke/delete/gate-pause cannot authorize public content/access; reconcile evidence, hold uncertain scope, Operator approval and applicable Founder authorization before reopen | TSP-15/17/19 |
| SR-PV04 | Missing/wrong environment/scope/version/revoked stage approval denied; pause retains authorized safe complaint/appeal; no R2/R3 runtime | TSP-19/03/14 |
| SR-PV05/06 | View-only not qualified; guest privacy and distinct pair fixture; historical restock then sold out current state, exact activity timestamp, no hidden data | TSP-09/08/18, CSP-SEO |
| SR-PV07/08 | Approved minimal typed dictionary and version/whitelist fixtures, governed media load/cost/proof and safety fallback | TSP-06/04/15/18, CSP-SEO |

None executed by document task. Treat blocking evidence at relevant slice and activity gates; do not publish Tracker or mark spike completed.

## 11. Engineering conventions and repository structure

Proposed monorepo layout, not scaffolding or final namespace commitments:

```text
coffee-collective/
  apps/
    storefront/          # Next.js TypeScript SSR
    roaster-portal/      # React + Vite
    system-admin/        # React + Vite
  packages/
    api-client/          # OpenAPI generated TS client
    ui/                  # shadcn primitives/tokens, no shared authorization
    content-blocks/      # versioned block schemas/renderers
  backend/
    Business.Api/        # ASP.NET Core .NET 11
    Business.Worker/     # outbox dispatcher
    Modules/             # feature slices per module and own DbContext
    BuildingBlocks/      # small shared technical primitives
    Tests/               # unit, integration, architecture, contracts
  infrastructure/        # reviewed IaC and env config; method/tool TBD
  docs/
    PRODUCT.md
    ARCHITECTURE.md
    BRD.md
    TDD.md
```

- Backend feature slices organized by business action; use clear command and query types/handlers, small validators, module-local mapping and no blanket repositories/DDD for simple CRUD. Share operations only via explicit module contract. Async timeouts, cancellation, typed results, structured redacted diagnostics. Do not introduce middleware/library frameworks without justified trade-off.
- Frontend feature-based structure, TypeScript strict, Tailwind/shadcn tokens, reusable UI composition, TanStack Query for server state, local state for interaction, RHF + Zod for forms, generated client, TanStack Table only if useful; no Redux/global store unless measured need and decision. Client validation not security authority. Story/spec owns UX details; no screen designs or endpoints prescribed here.
- Versioned DB migrations per owner; centralized engineering conventions for UTC, identifiers, error codes, event envelope, correlation, audit and authorization. Dependency/license pinning, lint/format/tests in CI. Define versioning/upgrade plan .NET 11 STS and Node/Payload/Next/EF compatibility at TSP-01/02. No dependency versions or licenses claimed verified. Avoid speculative future modules and paid engine.
- Source traceability required in later story/spec: FEAT + BRD rule/decision + TDD shared contract + applicable validation/gate. BRD and TDD approval before cp-setup; no implementation plan or code generated from this TDD.

## 12. Scope variance and traceability

### 12.1 Feature/journey/rule mapping
Current Product/Architecture tables carry feature and journey IDs across releases; only nine R1 capabilities active. Detailed R1 contracts §§3–10; R2/R3 references are conceptual, not R1 technical tasks.

| ID | Active product capability/disposition | Journey | Release | Product trace | Architecture |
| --- | --- | --- | --- | --- | --- |
| FEAT-01 | Brand verification, agreement, optional supporting documents (changed 2026-12-31); payee deferred | JRN-01 | R1 | PD-02,11,22; D03; LG-D07 | §3/4/8 |
| FEAT-02 | Shareable brand storefront; limited profile on expiry | JRN-02 | R1 | PD-06,13,17,25 | §4/5 |
| FEAT-03 | Multi-category catalogue, attributes, availability, listing compliance and recall | JRN-02/05 | R1 | PD-02,22; LG-D07/10 | §4 |
| FEAT-04 | Search, category/taste discovery, related products, external links | JRN-03 | R1 | PD-04,06,13 | §4/5 |
| FEAT-05 | Internal checkout/direct payment/slip | JRN-03 | Deferred | D01,D08; PD-04 | Deferred §1/10 |
| FEAT-06 | Internal order/fulfilment/tracking | JRN-04 | Deferred | D11–13; PD-04 | Deferred §1/10 |
| FEAT-07 | PSP conditional payout | JRN-04 | Deferred | PD-04 | Deferred §1/10 |
| FEAT-08 | All complaints, evidence, independent remedy status, service complaints | JRN-05 | R1–R3 | D26–30; LG-D09–11; PD-24 | §8/6.3 |
| FEAT-09 | Brand membership, manual entitlement/billing, expiry; consumer paid deferred | JRN-06 | R2–R3; automation R4 candidate | PD-03,07,10,12,16–18,23–25 | §6.2 |
| FEAT-10 | Consumer member pricing | JRN-06 | Deferred | PD-10 | Deferred §1 |
| FEAT-11 | Favorites/follow/following feed; reviews/reorder deferred | JRN-07 | R1 | PD-14 | §3/5 |
| FEAT-12 | Taste profile/personalization | JRN-07 | Deferred; R5 candidate | PD-20 | Deferred §1 |
| FEAT-13 | Partner benefits/advanced analytics | JRN-06/07 | Optional post-MVP | PD-20 | Deferred §1 |
| FEAT-14 | Governance, warning, suspension, termination, appeal, safety, campaign enforcement | JRN-01/02/05/08 | R1–R3 | D29; LG-D07/09/10; PD-22 | §4/5/8 |
| FEAT-15 | Company-funded compensation/reserve | JRN-05 | Superseded; excluded | D26 | Superseded §1/6.3 |
| FEAT-16 | Basic analytics and governance statistics; campaign attribution/reporting | JRN-03/05/08 | R1 basic; R2 campaign; R3 paid cohorts | PD-26,27; LG-D11 | §7 |
| FEAT-17 | Editorial, SEO, sharing, new releases, curated collections | JRN-02/03/07 | R1 | PD-06,13,14 | §5 |
| FEAT-18 | Campaign lifecycle, reserved inventory, rotation, sponsored disclosure | JRN-08 | R2 | PD-08,09,15,16,23 | §6.1 |
| FEAT-19 | Optional campaign packages, manual purchase entitlement and service remedy | JRN-06/08 | R3 | PD-03,07,12,18,24 | §6.2/6.3 |

| ID | Product journey | Outcome | Trace | Architecture |
| --- | --- | --- | --- | --- |
| JRN-01 | Invite brand → L2 → business details, agreement, optional documents (changed 2026-12-31) → approve brand | Verified brand that can publish its own listings; some listings are reviewed | D03; PD-02,11,22; LG-D07/08 | §4/8/10 |
| JRN-02 | Create category-specific listing/storefront → compliance checks → publish eligible content → share | Discoverable accurate product; take down if required | PD-02,13,22; LG-D07/10 | §4/5 |
| JRN-03 | Discover → view eligible listing → verified external purchase link with off-platform disclosure | Outbound intent only; historical internal order deferred | PD-04,06,13; D01 deferred | §5/7 |
| JRN-04 | Historical internal fulfilment journey retained but deferred; external seller handles delivery | No platform order/tracking state | D11–13; PD-04 | Deferred §1/10 |
| JRN-05 | Complaint → triage → evidence → decision → remedy tracking → enforcement/appeal | Separate complaint and remedy outcomes; safety action | D26–30; LG-D09–11; PD-24 | §8/6.3 |
| JRN-06 | Free pilot → manual entitlement → voluntary paid offer → billing/renewal/expiry | Brand membership; limited profile after expiry | PD-03,05,07,12,16–19,23–25 | §6/11 |
| JRN-07 | Discover → favorite/follow → following feed/new releases → return | Retention; reorder/personalization deferred | PD-10,14 | §3/5/7 |
| JRN-08 | Seller requests campaign → operator review/reserve → publish/rotate → report or remedy | Measured delivery; no sales guarantee | PD-08,09,15,16,23,24 | §6/7 |

| ID | Active product rule | Trace | Architecture |
| --- | --- | --- | --- |
| BR-01 | Invite and verify brand before approval; L2 before real seller data; separate listing and campaign compliance; payee checks deferred to L3-C. | D03, SR-D04, D27/29; LG-D07/08; PD-04,22,24 as applicable | §4/8/10 |
| BR-02 | Show accurate seller identity, listing information and external-channel disclosure; no platform checkout or guarantee; preserve statutory rights and independent liability. | D01,D26/27; LG-D09; PD-04,22,24 as applicable | §4/5/8 |
| BR-03 | External complaints and seller remedies follow applicable terms/law; no blanket seven-day cutoff or closure extinguishing rights. Internal order rules deferred. | D27/28/30; LG-D11; PD-04,22,24 as applicable | §8 |
| BR-04 | External purchase only; historical direct payment and PSP deferred. | D01; PD-04,22,24 as applicable | §1/10 |
| BR-05 | Evidence, traceable decisions, separate Complaint and Remedy Status; urgent safety take down and coordination. | D28/30, SR-D01; LG-D10/11; PD-04,22,24 as applicable | §8 |
| BR-06 | Complaint access independent of membership; no seller-default compensation or cap on seller obligations; independent platform service liability preserved. | D26–28; LG-D09; PD-04,22,24 as applicable | §6.3/8 |
| BR-07 | Seller responsible for applicable remedies; enforce contract, notify unresolved outcome and recourse; no guarantee of actual refund. | D26/27/29; LG-D09; PD-04,22,24 as applicable | §8 |
| BR-08 | No wallet or merchandise fund custody; own service fees separate. | D01; PD-04,22,24 as applicable | §1/6.2 |

| ID | Marketing rule | Architecture |
| --- | --- | --- |
| MKT-R01 | Eligible approved brand and listing only; campaign approval separate. | §4/6 |
| MKT-R02 | Identify product, placement and time window. | §6.1 |
| MKT-R03 | Operator approval before activation. | §4/6.1 |
| MKT-R04 | Reserve finite capacity; no overbooking. | §6.1 |
| MKT-R05 | Clearly label sponsored placement. | §5/6.1 |
| MKT-R06 | Contextual category relevance and rotation. | §6.1 |
| MKT-R07 | Payment never changes organic relevance ranking. | §5/6.1 |
| MKT-R08 | Suspend campaign when brand/product becomes ineligible. | §5/6.1 |
| MKT-R09 | Stop display at expiry. | §6.1/6.2 |
| MKT-R10 | Provide campaign performance report. | §7 |
| MKT-R11 | No guaranteed sales, conversion or impressions. | §6.1/7 |
| MKT-R12 | Reschedule or refund platform delivery failure under agreement/law. | §6.3 |

| ID | Active R1 requirement | Trace |
|---|---|---|
| BR-R1-01 | Every public surface requires eligible brand, exact published acknowledged listing revision that is not in review where relevant, compatible version-bound commercial facts, current evidence/freshness and no overriding restriction; fail closed on uncertainty | BRD-D03/18; PD-22; AP-D03/08; SR-PD01 |
| BR-R1-02 | Seller scope and server-enforced delegated capabilities; no cross-brand access | BRD-D07/22; SR-TD05 |
| BR-R1-03 | Keep brand verification, listing review, publish, availability, freshness and enforcement independent; no seller override | BRD-D14/18; BRD-PD07/08 |
| BR-R1-04 | Guest browse freely; account for personal features, never require login for eligible external link or complaint | BRD-D02/13/16; PD-10 |
| BR-R1-05 | Own-brand aggregate only; no follower identities, individual histories or export of private consumer metrics; lawful minimum complaint disclosure separately | BRD-D21/22; BRD-PD10 |
| BR-R1-06 | Show the brand's live external channel and explicit off-platform disclaimer; no purchase link if unavailable, stale, in review or restricted. Owners add channels themselves; an address that another brand uses, or whose review never passed, is reviewed first. Never call a channel verified (changed 2026-12-31) | BRD-D05/14/18; PD-04 |
| BR-R1-07 | Review within 3 business days after evidence complete; seller remedy within 3 business days as applicable; urgent/legal deadlines take precedence | D30; BRD-D16–20 |
| BR-R1-08 | Enforcement records actor, reason, evidence, affected item/version, time, notice, outcome and execution acknowledgment | D29; LG-D10; SR-TD03; SR-PD03 |
| BR-R1-09 | Closing case does not imply remedy or waive rights; record actual proof, unfulfilled outcome and recourse | LG-D09/11; VAL-53 |
| BR-R1-10 | Separate scoped stage approval records and explicit capability matrix; default-deny unapproved real activity; R1 external only, no paid runtime; preserve independently authorized safe complaint/appeal and require reconciled Operator approval before applicable reopening | PD-20/21; AP-D08; SR-PD03/04 |
| BR-R1-11 | System-defined common and category-specific attributes; operator-managed taxonomy, seller selects valid terms and adds notes; no arbitrary seller-defined fields | BRD-PD01/06; SR-PD06 |
| BR-R1-12 | An approved brand publishes a listing without an operator. The brand's first listing, a listing after an open or failed review, and any listing an operator selects are reviewed and hidden until they pass, without falling back to an earlier version. Public fields come from the exact published revision plus only version-bound whitelisted commercial facts (changed 2026-12-31) | PD-22; BRD-PD02/07; SR-PD01 |
| BR-R1-13 | Periodic/bulk confirmation binds to current acknowledged approved revision; no draft or implicit transfer to new revision, evidence expiry or restriction bypass. Stale hiding; 30/60 days proposed only | BRD-PD08; VAL-64; SR-PD02 |
| BR-R1-14 | Organic result relevance independent of money; contextual category/taste related products only; no personalized profiling | PD-09; BRD-PD03 |
| BR-R1-15 | Eligible public products, category and brand pages shareable/indexable; draft/private/ineligible content excluded from all delivery including metadata/assets | PD-13; AP-D03/08; SR-PD06 |
| BR-R1-16 | Chronological new release/restock/update activity, immutable original occurrence; current eligible product and availability for rendered view; no misleading CTA, edit bump, community/chat | BRD-PD04/09; SR-PD05 |
| BR-R1-17 | Canonical R1 (BRD 1.2 §6 FEAT-16) monthly distinct permitted consumer–brand pair from valid favorite addition, follow addition or outbound click; views/raw metrics separate; guest dedup subject to privacy approval | PD-26; BRD-PD05/10; SR-PD05 |
| BR-R1-18 | No inference of sales, guarantee of traffic or conversion; raw metrics and qualified pairs labeled by window, validity, coverage and cohort | PD-06/26/27; SR-PD05 |
| BR-R1-19 | Urgent product safety take-down and recall coordination via existing workflows; no assumption of external purchaser identity | LG-D10; VAL-57; SR-PD03 |

R1 technical map: FEAT-01 Seller + Identity §§3/4/7; FEAT-02 Content Integration §§4/5; FEAT-03 Catalogue §§4/5; FEAT-04 Discovery §5; FEAT-08 Dispute §7; FEAT-11 Engagement §5.5; FEAT-14 Seller/Catalogue/Content Integration/Dispute §§4/5/7; FEAT-16 Reporting §8; FEAT-17 Discovery/Content Integration and Engagement §5. No runtime for other feature IDs except observational pilot facts from Seller/Reporting. PR-01–07 historical preserved by ARCH 0.6 and PRODUCT 0.7; payee/slip dormant, obligations/complaint/remedy/transparency/budget review active as applicable.

### 12.2 Detailed decisions

| ID | Confirmed direction | Feature | Current R1 disposition |
|---|---|---|---|
| BRD-D01 | Content, Storefront & Governance only | Scope | Revise: R1 Discovery Foundation; R2/R3 marketing, commerce deferred. |
| BRD-D02 | Guest browse; account for personal features | Foundation/04 | Retain; free guest access and account for personal actions. |
| BRD-D03 | Verified sellers self-publish; post-moderation | 01/02 | Revise: self-publish eligible content; new/sensitive listing review independent. |
| BRD-D04 | Taste-first and coffee filters | 04 | Extend four categories and contextual related products. |
| BRD-D05 | Verified external purchase channels and disclaimer | 02/04 | Retain external verified link, no transaction management. |
| BRD-D06 | Operator invitation; seller submits evidence | 01 | Retain invite-only. Documents are optional (changed 2026-12-31). |
| BRD-D07 | Owner/staff basic delegated rights | Foundation/01 | Retain, privileged MFA by capability. |
| BRD-D08 | Theme, colors, logo, banner, ordered predefined blocks | 02 | Retain predefined theme/blocks and review policy. |
| BRD-D09 | Product variants weight/grind/price | 03 | Extend category variants; no quantity. |
| BRD-D10 | Central taxonomy plus free-text notes | 03/04 | Extend system-defined category attrs and governed taxonomy. |
| BRD-D11 | Four tastes, multiple selection, one primary | 03/04 | Retain four taste groups where applicable, category-specific tags. |
| BRD-D12 | Keyword, multi-select, relevance/price/newest | 04 | Extend category-aware filters and Thai/English normalization; semantics open. |
| BRD-D13 | Favorite coffee and follow roaster only | 11 | Extend to following feed, new releases/restock/updates; no social UGC. |
| BRD-D14 | Manual availability; no quantity | 03 | Retain manual availability; add freshness independent. |
| BRD-D15 | Operator editorial, featured items and collections | 02/04 | Retain under FEAT-17, organic editorial/SEO/share. |
| BRD-D16 | Guest and registered complaint; guest email verification/tracking | 08 | Retain guest access and broad non-order complaints. |
| BRD-D17 | Operator-mediated case, evidence, private notes | 08 | Retain case-mediated private evidence and separate remedy. |
| BRD-D18 | Proportionate enforcement including urgent suspension | 14 | Extend listing/safety; campaign later. |
| BRD-D19 | Portal appeal and reviewed reinstatement | 14 | Retain Dispute decision and owner execution acknowledgment. |
| BRD-D20 | External transaction complaints, no refund guarantee/execution | 08 | Retain external boundary; own service complaint accepted, fee remedies later. |
| BRD-D21 | Platform and own-seller aggregate analytics | 16 | Extend basic qualified-pair and traffic source; campaign attribution later. |
| BRD-D22 | No follower identities; necessary lawful complaint disclosure only | 08/16 | Retain own-brand aggregate, privacy-safe guest analytics. |
| BRD-D23 | Unified queue, portal and important email notifications | Operations | Extend listing/freshness/urgent work in queue; no new workflow engine. |
| BRD-D24 | Five invited roasters private preview, gated public beta | Rollout | Revise ~12 brands/4 categories; gated private preview then public beta. |
| BRD-D25 | Outcome-based KPI separate from software acceptance | Evaluation | Revise by stage/cohort/30-day review; no approved budget or thresholds. |

| ID | Confirmed direction | Requirement |
|---|---|---|
| BRD-PD01 | Common Attributes + Category-specific Attributes | FEAT-03 §6, BR-R1-11 |
| BRD-PD02 | Review a brand's first listing, listings that follow an open or failed review, and those an operator selects (changed 2026-12-31) | FEAT-03/14, BR-R1-12 |
| BRD-PD03 | Four Taste Groups + category tags + rule-based related products | FEAT-03/04, BR-R1-11/14 |
| BRD-PD04 | Published new releases and brand updates in chronological feed | FEAT-11/17, BR-R1-16 |
| BRD-PD05 | Deduplicated qualified consumer–brand pair for favorite/follow/valid outbound | FEAT-16, BR-R1-17 |
| BRD-PD06 | System-defined schema + Operator-managed taxonomy + free-text notes | FEAT-03/04, BR-R1-11 |
| BRD-PD07 | A listing in review is hidden, without falling back to an earlier version (changed 2026-12-31) | FEAT-03/14, BR-R1-12 |
| BRD-PD08 | Periodic/bulk confirmation and stale hiding; 30/60 days proposed | FEAT-03/14, BR-R1-13 |
| BRD-PD09 | New releases, restock and short one-way updates | FEAT-11/17, BR-R1-16 |
| BRD-PD10 | Monthly qualified pairs, privacy-safe guest measurement and separate raw metrics | FEAT-16, BR-R1-17/18 |

| ID | Confirmed Product 0.7 direction | Product section | Architecture reference |
| --- | --- | --- | --- |
| PD-01 | Discovery & Marketing-first | 1–3 | §1 |
| PD-02 | Coffee, Tea, Matcha, Craft Chocolate | 3,8 | §4 |
| PD-03 | Subscription + optional campaign | 5 | §6.2 |
| PD-04 | External purchase; order/payment deferred | 3,9,11 | §1.1/3/10 |
| PD-05 | Conditional free pilot then paid test | 6 | §11 |
| PD-06 | Qualified discovery + promotion + measurable results | 1,5 | §§5–7 |
| PD-07 | One Brand Membership + optional campaign | 5 | §6.2 |
| PD-08 | Seller creates; operator approves/allocates | 5,8 | §6.1 |
| PD-09 | Organic relevance; separate sponsored placement | 4,9 | §§5/6.1 |
| PD-10 | Consumer free in MVP | 3 | §1.1 |
| PD-11 | Approximately 12 brands across four categories within approved budget | 6 | §11 |
| PD-12 | Manual entitlement and billing pilot | 5 | §6.2 |
| PD-13 | SEO + seller-powered growth + editorial | 4 | §5/7 |
| PD-14 | New releases + favorites + follow + following feed | 4,8 | §3/5 |
| PD-15 | Reserved inventory + contextual rotation + operator approval | 5,9 | §6.1 |
| PD-16 | One standard campaign request/month subject to capacity; no guaranteed impressions | 5 | §6.2 |
| PD-17 | Limited public profile; marketing benefits disabled on expiry | 5 | §6.2/5 |
| PD-18 | Test 390/590/790 THB and campaigns 290–590 THB | 5,6 | §6.2/11 |
| PD-19 | Outcome-based pilot, experimental KPI, budget cap, 30-day review | 6,12 | §11 |
| PD-20 | Business MVP R1–R3 | 3 | §1.1/12 |
| PD-21 | L3-M and L3-C under L3 | 11 | §10 |
| PD-22 | Approve brands and campaigns before they appear. Approved brands publish listings themselves, and some listings are reviewed (changed 2026-12-31) | 10,11 | §4 |
| PD-23 | Unused allowance expires; platform failure reschedule/remedy | 5 | §6.2/6.3 |
| PD-24 | Reschedule or refund platform service failure under terms/law | 5,10 | §6.3 |
| PD-25 | Limited profile; hide unconfirmed active listings | 5 | §6.2 |
| PD-26 | R1 basic analytics, R2 campaign attribution, qualified consumer–brand engagements | 12 | §7 |
| PD-27 | KPI hypotheses by release/cohort; budget/threshold pending | 6,12 | §11 |
| PD-28 | Retain FEAT-01–16 and VAL-01–58; add FEAT-17–19 and VAL-59–65 | 8,15 | §13/14 |

### 12.3 Historical scope variances (SV-01–08)

Unchanged historical rows below document comparison to Revision 0.5, not active R2 commerce. Apply current overlay immediately after table.

| ID | Baseline vs refined R1 | Disposition / impact |
|---|---|---|
| SV-01 | Rev 0.5 broad commerce pilot vs BRD-D01 R1 content only | Founder-confirmed release allocation, not permanent removal of D01 direct payment; exclude orders/payment/payee/stock/fulfillment; R2 re-estimate and gates |
| SV-02 | FEAT-11 P1 vs favorites + follow now; FEAT-03 variants, FEAT-04 external links | Confirmed BRD-D05/09/13; additional schema/use cases/verification, no order conversion; re-estimate |
| SV-03 | Architecture pending appeal/post-publish vs self-publish, portal appeal, broad cases, own-seller analytics | Confirmed BRD-D03/16–22; governance and privacy tests, operator workload; no extra refund responsibility |
| SV-04 | Generic PaaS vs AWS (D16); co-deployment vs proposed separate runtime tasks | AWS confirmed; task separation, region, topology and cost proposals pending spikes/approval; legacy budget not validated |
| SV-05 | Storefront ISR/cached product pages in ARCHITECTURE §5.2 vs D06/D10 SSR governed and authoritative | Confirmed technical refinement; more origin/DB load; verify cache security and sizing |
| SV-06 | Commerce DB naming/module Inventory/Payment/Membership concepts vs minimal R1 Business DB | Naming/deployment refinement, no future schema stubs; retains trace IDs and deferred business scope |
| SV-07 | Architecture design targets pending vs D20 candidate RPO/RTO, other numerical NFR proposals | Preliminary RPO/RTO 1h/4h only; other targets proposed, resource/ops implications not approved |
| SV-08 | Scope agreement, budget and shared contracts not yet formally approved | No scope expansion by this document; cp-system-review and founder approval; re-estimate if validation changes scope or cost |

| New variance ID (draft) | R1 technical impact against TDD 1.1 | Status |
|---|---|---|
| SV-09 | 4-category Catalogue typed JSONB + governed taxonomy and version migration; separate listing approval/draft/approved facts | Confirmed direction PD-02/22/AP-D02/08/BRD-PD01–08/TDD-PD01/02; policy and estimate pending |
| SV-10 | Organic SEO/share/related, governed media delivery, new release and query-time feed | Confirmed direction PD-13/14/TDD-PD03/04; origin/crawler cost and proof open |
| SV-11 | Qualified monthly pairs, lawful guest and separate raw metrics; event contract before producers | PD-26/BRD-PD05/10/TDD-PD05; privacy/dedup policy and cost open |
| SV-12 | ~12 brands/4 categories, 30-day outcome review and workload/cost | PD-11/19/27; budget/threshold/coverage not approved |
| SV-13 | L3-M/C split, staged R2 campaign/free entitlement and R3 own fees; commerce unassigned | PD-20/21, AP-D04–06/10; no added R1 runtime |

New SV-09–13 identifiers proposed to preserve change trace, not formal scope approval. SV-01 former future commerce allocation is superseded by PD-04/20; SV-02/03 broadened by listing review and organic retention, not additional refund duties. SV-04/05/06/07/08 retained with new cost/policy evidence. BRD 1.3 defines current business scope; technical estimates and variance routed to Founder/cp-pm before cost commitment.

### 12.4 Historical product and system review decisions

#### Historical decision traceability (retained from PRODUCT 0.7)
Historical wording below is not active scope. PD register and current sections prevail.

| ID | Historical confirmed wording | Historical trace | Current disposition |
|---|---|---|---|
| D01 | Direct Payment ผ่าน Order ของ Platform | FEAT-05,07; BR-04,08 | Deferred PD-04 |
| D02 | Historical — superseded by D26–28: ชดเชยแบบจำกัดวงเงินจากเงินบริษัท | FEAT-08,15; BR-06 | Superseded unchanged |
| D03 | Invitation Only คัดเลือกโรงคั่วเอง | FEAT-01; BR-01 | Retain invite-only, extend categories |
| D04 | Historical — superseded by D26–28: คุ้มครองสูงสุด 1,000 บาทต่อออเดอร์ | FEAT-08,14,15; BR-06 | Superseded unchanged |
| D05 | Historical — superseded by D26–28: ประเมินเงินสำรองจาก Exposure ก่อน | FEAT-15; Financial Risk Gate | Superseded unchanged |
| D06 | Historical — superseded by D26–28: คุ้มครองเฉพาะไม่ได้รับสินค้า | FEAT-08 | Superseded unchanged |
| D07 | Historical — superseded by D26–28: ออเดอร์เกิน 1,000 บาทซื้อได้ แต่คุ้มครองสูงสุด 1,000 | FEAT-05,08; BR-02,06 | Superseded unchanged |
| D08 | Slip Verification API ร่วมกับโรงคั่วยืนยันยอดจริง | FEAT-05 | Deferred PD-04 |
| D09 | Historical — superseded by D26–28: โรงคั่วคืนเงินก่อน Platform ชดเชยเมื่อไม่ดำเนินการ | FEAT-08; BR-07 | Superseded unchanged |
| D10 | Pilot 5 โรงคั่วแรก | FEAT-01,14; Operational & Seller Readiness | Superseded PD-11 |
| D11 | พัสดุสูญหายคุ้มครอง โดยโรงคั่วแก้ไขก่อน | FEAT-06,08; historical wording retained only as seller remedy under D27, subject to legal review | External seller remedy retained; internal order deferred |
| D12 | แจ้งข้อพิพาท 7 วันหลังพ้นกำหนดส่งมอบ | FEAT-06,08,14; VAL-15: historical non-delivery reporting window, subject to legal review, never a blanket statutory cutoff | Historical window only; legal review |
| D13 | ให้โรงคั่วแก้ไข 3 วันทำการ | FEAT-08 | Retain as applicable |
| D14 | Superseded: remove THB 3,000 seller exposure limit; no seller/platform admission caps | FEAT-14/15 | Superseded unchanged |
| D15 | Superseded: remove automatic capacity-based order stop; manual incident pause remains | FEAT-05/14/15 | Superseded unchanged |
| D16 | Founding Roaster ฟรีช่วง Pilot ภายใต้งบ/เงื่อนไข; ระยะเวลาปรับตาม D21 | FEAT-01,02,09 | Revised founding brand PD-05/11 |
| D17 | Subscription + Included Order Quota | FEAT-09 | Superseded PD-07/16 |
| D18 | Historical — superseded by D26–28: Platform รับต้นทุน protection จากรายได้รวม ไม่เก็บค่าแยก | FEAT-08,09,15 | Superseded unchanged |
| D19 | คง Coffee Club แต่เปิดหลังพิสูจน์คุณค่า | FEAT-09,10,13 | Deferred PD-10 |
| D20 | ออกแบบราคาใหม่ทั้งหมด | FEAT-09,10; pricing superseded | Retain PD-18 |
| D21 | ไม่กำหนดเวลา ใช้เกณฑ์ความสำเร็จแทน | FEAT-09; Pilot policy | Extended PD-19 |
| D22 | ประเมินต้นทุนก่อนอนุมัติงบ | §6.3; Pilot Budget Gate; VAL-33/47 | Retain PD-19 |
| D23 | ซื้อ Prepaid Order Package หรือ Upgrade โดยสมัครใจเมื่อโควตาหมด | FEAT-09 | Superseded PD-03/07 |
| D24 | ไม่เปิด Permanent Free Plan ตอนนี้ รอข้อมูล Pilot | FEAT-02,09 | Retain with PD-17/25 |
| D25 | ทดลองราคาและสัมภาษณ์ระหว่าง Pilot ก่อนอนุมัติราคาจริง | FEAT-09; Seller/Consumer Monetization Gates | Extended PD-18/19 |
| D26 | No company-funded compensation; seller-backed refund commitment | FEAT-08; BR-06/07; FEAT-15 superseded (historical only); applies to voluntary seller-default scheme, independent liability preserved | Retain seller-default exclusion; PD-24 service remedy distinct |
| D27 | Seller remedies under contract, policy and law; no platform THB 1,000 cap | FEAT-01/08; BR-02/07 | Retain |
| D28 | All complaint types including non-order | FEAT-08; BR-05 | Retain |
| D29 | Warn, suspend product/seller, terminate selling rights with reason | FEAT-03/14; BR-01/05 | Extend campaign enforcement |
| D30 | Review within 3 business days of complete evidence; seller remedy within 3 business days as applicable; urgent channel | FEAT-08/14; BR-05/07 | Retain applicable SLA |

| ID | Historical direction | Historical trace | Current disposition |
|---|---|---|---|
| LG-D07 | ตรวจสอบเอกสารตามประเภทโรงคั่วก่อนอนุญาตให้ขาย ส่วนสินค้า แบรนด์ที่ผ่านแล้วเผยแพร่เองได้ และบางรายการถูกดึงเข้าคิวตรวจ (แก้ไข 2026-12-31) | FEAT-01/03/14; BR-01; VAL-54; L2/L3 | Extend listing and campaign checks PD-22 |
| LG-D08 | แบ่ง Legal Gate เป็น L0–L4 ตามกิจกรรมที่เปิดใช้งาน | §12.2; VAL-03/06/55/56 | Retain L0–L4; split L3 PD-21 |
| LG-D09 | บังคับใช้สัญญา ระงับผู้ขาย และแจ้งช่องทางใช้สิทธิเมื่อผู้ขายไม่คืนเงินจริง โดย Platform ไม่จ่ายแทน | FEAT-08/14; BR-02/06/07; VAL-04/25/50/53 | Retain seller enforcement; service liability separate |
| LG-D10 | รองรับ Take Down และประสานแจ้งผู้ซื้อที่ได้รับผลกระทบผ่าน Existing Modules | FEAT-03/06/08/14; BR-05; VAL-57 | Retain recall without order data |
| LG-D11 | แยก Complaint Status ออกจาก Remedy Status | FEAT-08/16; BR-03/05; VAL-53 | Retain separate status |

| SR-D01 | Retained: credible evidence review without seller confirmation; no automatic paid status. |
| SR-D02 | Superseded: no compensation or protection reserve. |
| SR-D03 | Partially superseded: decision SLA retained; platform payment SLA removed. |
| SR-D04 | Retained: verified seller account only, no third-party accounts in pilot. |
| SR-D05 | Retained grouping and queue; Dispute owns complaint resolution, not company compensation. |

SR-D01 evidence review retained, paid-state handling deferred; SR-D02 superseded; SR-D03 review SLA retained; SR-D04 payee deferred; SR-D05 governance/queue retained.

| ID | Original direction | Current disposition |
| --- | --- | --- |
| SR-TD01 | Pin 0.5 product + architecture, check newer revisions before sign-off | Preserved for BRD/TDD 1.1; this draft checks newer PRODUCT 0.7; repin only via formal rebaseline |
| SR-TD02 | Published Version Reference; immutable snapshot fallback if spike fails | Retain exact version and fallback tests §5 / TSP-02/04/08 |
| SR-TD03 | Dispute owns appeal and decision; resource module owns enforcement | Retain §8; include Campaign later, acknowledgement |
| SR-TD04 | AWS stage-based infra profile; cost approval before provision | Retain §9, TSP-11/12/18 |
| SR-TD05 | Mandatory privileged MFA by role and sensitive capability | Retain and extend §8, TSP-14/19 |
| SR-TD06 | Spike by story dependencies; combine foundations if evidence retained | Retain §§12–13, no closure |

SR-TD01 reconciled current source revisions for draft only, not formal repin; SR-TD02 exact version/fallback proof open; SR-TD03 owner execution ack; SR-TD04 stage budget; SR-TD05 privileged MFA; SR-TD06 evidence-preserving dependency spikes. Earlier SR-T03/T07/T09–14 findings remain consistent with transaction, calendar, owner/role, source and gate contracts; no evidence closure.

## 13. Validation Register, feasibility spikes and gates

### 13.1 Product and BRD validation
Exact Product VAL-01–65 register copied below. Original wording/status/evidence includes obsolete five-roaster and order references; current disposition + R1 overlay and launch gate control. No item closed. Deferred is not passed; superseded never reactivated.

| ID | Original / new question | Original status / new status | Evidence requirement | Current disposition / gate |
|---|---|---|---|---|
| VAL-01 | Seller-backed model and platform legal classification | Blocking | Written legal review; prior company-funded model superseded | Reassess marketing legal classification and independent liability; L1/L3-M/L4. |
| VAL-02 | Direct payment role/payment-services obligations | Blocking | Legal review of actual funds flow; Legal | Deferred L3-C/payment only. |
| VAL-03 | Digital platform notification, ETDA obligations and applicability by activity/size | Blocking | Reviewed checklist incl. filing type/deadline/required terms, receipt or documented lawful non-applicability; L1 then update L3/L4; VAL-51 ongoing reports | Retain; reassess ETDA by marketing activity L1/L3-M/L4. |
| VAL-04 | Consumer rights, refund/cancellation remedy matrix, buyer disclosures and independent Platform liability | Blocking | Reviewed statutory/contractual remedies, fair terms, seller identity/total price/payment wording, explicit non-guarantee without waiver; checkout evidence and policy tests; L1 applicable terms, L3 full | Retain external disclosures, consumer rights and platform service liability; checkout evidence deferred. |
| VAL-05 | Seller agreement, food/product obligations, refund and contractual enforcement | Blocking | Reviewed agreement incl. safety/recall, IP, data, notice/appeal, suspension and existing obligations; L2 before signing, L3 enforcement test | Retain; brand/listing/campaign and service terms L2/L3-M/L4. |
| VAL-06 | PDPA and data governance before actual collection | Blocking | Operating entity/controller and processor roles, data inventory, purposes/legal bases, notices, applicable consent, access/retention/deletion, rights process, vendor/transfer assessment, incident/notification procedure and tests; L1 before any actual visitor data, L2 before seller data, L3 before order/slip/complaint, L4 new uses as applicable | Retain before real data; analytics/attribution legal basis and privacy tests. |
| VAL-07 | Seller sales/refund records, platform accounting/tax and applicable reporting | Blocking | Reviewed accounting/tax classification & documentation, registration and seller-reporting obligations as applicable; relevant stage before operations, L3 full and L4 paid plans (VAL-44/51) | Retain applicable accounting/reporting; own service fees L4; commerce records deferred. |
| VAL-08 | Verify approved seller account ownership/relationship | Blocking | Verified account onboarding test; Payment | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-09 | Detect forged and reused slips | Blocking | Duplicate/fraud test suite; Payment | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-10 | Match amount/receiver/reference to order | Blocking | Reconciliation/exception tests; Payment | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-11 | Wrong, duplicate, expired/late payments | Blocking | Safe exception policy/test; Payment/Risk | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-12 | Secure bank account change | Blocking | Reverification and access test; Payment | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-13 | Slip Verification API feasibility, data fields, reliability, cost | Blocking | Provider terms, pricing and integration proof; Payment | Deferred L3-C/payment; original evidence still required if revived. |
| VAL-14 | Non-delivery/lost shipment seller remedy | Confirmed direction D27/28; evidence pending | Reviewed eligibility and refund/reshipment rights matrix; L3 | External seller remedies retained; internal order deferred. |
| VAL-15 | Historical 7-day non-delivery reporting window | Pending, launch blocker | Legal review; no blanket complaint deadline and order completion does not extinguish rights; L3 | Historical window only; legal review for external complaints; no blanket cutoff. |
| VAL-16 | Evidence and decision criteria across complaint categories | Blocking | Evidence, appeal, exception and closure tests; no inaccurate statement of resolution; L3 (L1 complaint policy as applicable) | Retain complaint and campaign evidence/appeal tests. |
| VAL-17 | Complaint review and seller remedy SLA | Confirmed direction D30; evidence pending | Calendar, start, legal deadline precedence, urgent handling and staffing tests; applicable stage, L3 full | Retain applicable SLA/urgent handling. |
| VAL-18 | Fraud and duplicate seller refunds | Blocking | Evidence and exception tests | Retain remedy evidence/fraud; internal refund processing deferred. |
| VAL-19 | Wrong/damaged/incomplete goods and other complaints | Confirmed direction D28; evidence pending | Reviewed remedy matrix incl. statutory consumer rights, safety and routing; L3 | Retain external complaint matrix. |
| VAL-20 | Historical THB 1,000 cap | Superseded D26/27 | No platform cap; seller obligations reviewed | Superseded unchanged; no reactivation. |
| VAL-21 | Seller exposure admission limit | Superseded | No seller cap | Superseded unchanged; no reactivation. |
| VAL-22 | Aggregate exposure admission limit | Superseded | No aggregate cap or platform compensation | Superseded unchanged; no reactivation. |
| VAL-23 | Historical protection reserve | Superseded D26 | No reserve; operating contingency under VAL-47 | Superseded unchanged; no reactivation. |
| VAL-24 | Automatic capacity-based order stop | Superseded | No automatic financial stop; manual incident procedure | Superseded unchanged; no reactivation. |
| VAL-25 | Seller contractual enforcement and unresolved refund escalation | Blocking | Agreement and tested enforcement/suspension, preserved open orders, notice to buyer of unresolved status and available recourse; LG-D09; L3/Governance | Retain external enforcement and unresolved remedy; no internal orders. |
| VAL-26 | Dispute support cost per order | Unvalidated | Actual time and expense logs; Seller Monetization | Measure complaint and campaign support cost per brand. |
| VAL-27 | Seller willingness to join new platform | Unvalidated | Interview and 5 verified participants; Operational | Interview and approximately 12 invited brands across four categories. |
| VAL-28 | Seller acceptance of refund and verification policy | Unvalidated | Documented acceptance; Operational | Test acceptance of verification, seller remedies and marketing policy. |
| VAL-29 | Seller willingness to bring existing buyers | Unvalidated | Referral trials and engagement; Pilot | Measure seller referral and cross-brand discovery. |
| VAL-30 | Buyer trust in direct payment | Unvalidated | Interviews, checkout feedback/conversion; Pilot | Direct payment deferred; test external-link trust separately. |
| VAL-31 | Buyer trust in seller-backed commitment | Unvalidated | Buyer interviews and complaint outcomes | Test brand trust and external complaint outcomes; no guarantee. |
| VAL-32 | Seller and buyer willingness to pay membership | Unvalidated | Test real price offers and conversion; monetization | Brand demand; consumer paid demand deferred. |
| VAL-33 | Pilot duration and budget | Partial D21,D22 | Outcome-based duration confirmed; budget ceiling/approval pending; Pilot Budget | Outcome-based; budget/time ceiling pending. |
| VAL-34 | Actual variable cost/order | Unvalidated | Logs incl. retries, support and governance; Seller Monetization | Measure variable cost/member and campaign. |
| VAL-35 | Fixed cost/seller | Unvalidated | Allocated recurring cost, no double count; Seller Monetization | Allocate fixed cost without double count. |
| VAL-36 | Seller willingness to pay | Unvalidated | Tested concrete offers; Seller Monetization | Actual paid offers at approved test levels. |
| VAL-37 | Average and distribution of orders/seller | Unvalidated | Actual usage under pilot operating budget and capacity (not exposure limits); Seller Monetization | Marketing usage, distribution and campaign delivery. |
| VAL-38 | Plans and included quota | Pending | Price/usage design reviewed; Seller Monetization | One membership, standard campaign request, capacity and price. |
| VAL-39 | Quota exhaustion management | Confirmed direction D23; details pending | Voluntary upgrade/package, define blocking/expiry; Seller Monetization | Allowance expiry, affected entitlement and optional package. |
| VAL-40 | Contribution margin target | Pending | Approved cost model/target; Seller Monetization | Contribution model and target pending. |
| VAL-41 | CAC and churn | Unvalidated | Acquisition/retention cohorts; Seller Monetization / monitor after launch | CAC, renewal and churn cohorts. |
| VAL-42 | Coffee Club value proposition | Unvalidated | Benefit tests and seller commitments; Consumer Monetization | Deferred consumer monetization. |
| VAL-43 | Consumer willingness to pay | Unvalidated | Tested offers and economics; Consumer Monetization | Deferred consumer monetization. |
| VAL-44 | Subscription billing, prepaid entitlement, tax and cancellation | Pending | Reviewed contracts, billing/renewal/refund and tax documents; L4 before respective paid plan | Manual service billing, tax, cancellation and remedies L4. |
| VAL-45 | Affiliate and marketing revenue feasibility | Unvalidated | Partner evidence and costs; Growth | Optional partnership feasibility; campaign economics in pilot. |
| VAL-46 | Pilot success/graduation criteria | Pending, launch blocker | Founder approved thresholds and review cadence; Pilot Budget | Release/cohort thresholds and graduation pending. |
| VAL-47 | Maximum pilot budget and stop-loss | Pending, launch blocker | Approved cash/time/risk ceilings and pause policy; Pilot Budget/Risk | Cash/time stop-loss and service contingency pending. |
| VAL-48 | Founding Roaster transition to Paid Plan | Pending, launch blocker | Accepted pilot terms, voluntary paid conversion and notice; Pilot Budget/Operational | Voluntary founding brand paid transition and notice. |
| VAL-49 | Complaint access including non-order and urgent cases | Blocking | Channel, routing, privacy/evidence and urgent escalation tests; L1 applicable public channel; L3 full/Governance | Retain external and urgent complaint access. |
| VAL-50 | Product/seller suspension, termination and reinstatement | Blocking | Contract review, authorized warning/suspension/appeal tests preserving existing orders and complaints; VAL-57 safety details; L3/Governance, L1 moderation as applicable | Retain enforcement/appeal; preserve obligations and stop campaigns. |
| VAL-51 | Usage statistics definitions and required ongoing regulatory/tax reporting | Blocking | Legal checklist, reporting owner/calendar, metric definitions (closure vs remedy), privacy/retention, manual export and report tests; L1 as applicable, L3 full/Governance; L4 reassess | Retain reporting and privacy; marketing metric definitions. |
| VAL-52 | Seller agreement acceptance/version and enforcement history | Blocking | Evidence of actor/version/time and authorization tests; L2 agreement, L3 enforcement/Governance | Retain agreement version/acceptance/enforcement. |
| VAL-53 | Independent Complaint and Remedy Status, remedy proof and unresolved-case disclosure | Blocking | State transition tests (Closed + Unfulfilled; incomplete payment not Fulfilled), escalation/appeal and buyer recourse messaging; no platform-funded seller-default payment; L3/Governance | Retain independent complaint/remedy status and proof; separate service remedy. |
| VAL-54 | Applicable roaster and food product compliance before sale | Blocking | Advisor-approved category/role/premises/product matrix; seller and product evidence checklist, validation/expiry review, sale-blocking test; L2 procedure and L3 actual approval | Four-category brand/product evidence before listing; L1/L2; sale L3-C deferred. |
| VAL-55 | Direct marketing registration applicability for platform and each seller | Blocking | Reviewed duties/exemptions by actor/activity; required registration receipts or documented non-applicability before regulated activity; L1/L2 as applicable, L3 full, L4 reassess | Reassess registration by activity L1/L2/L3-M/L4; L3-C deferred. |
| VAL-56 | Operating entity and company/commercial registration | Blocking | Named legal operator/controller, contracting authority, relevant registrations/permissions and tax responsibility; before public activities/contracting/real data (L1/L2 as applicable), L3 reaffirm | Retain entity/registration before actual activity. |
| VAL-57 | Notice and Take Down / Product Safety & Recall | Blocking | Reviewed notice/urgent procedure, product disablement, affected-order identification and buyer notification evidence, manual recall coordination and authority route as applicable; L1 moderation and L3 scenario test/Governance | Recall without internal order data; seller coordination, notices and lawful notification. |
| VAL-58 | Trademark and content/IP licensing | Blocking for relevant release | Search/rights review, decision on working name and license/permission for platform/seller content; L1 before public use; L2 seller agreement, L3 product content | Retain trademark/content/IP; campaign rights L3-M. |
| VAL-59 | Food advertising and claims | Pending / blocking before applicable activity | Reviewed category-specific checklist and required permissions | L1/L3-M |
| VAL-60 | Sponsored disclosure and organic fairness | Pending / blocking before applicable activity | Approved disclosure policy and placement tests | L3-M |
| VAL-61 | Campaign inventory and delivery | Pending / blocking before applicable activity | Capacity/rotation/exception and delivery tests | L3-M |
| VAL-62 | Measurement integrity | Pending / blocking before applicable activity | Metric definitions, bot/dedup/attribution and privacy tests | L1/L3-M |
| VAL-63 | Consumer acquisition and retention | Unvalidated | Actual traffic sources, return and cross-brand evidence | Pilot |
| VAL-64 | Membership expiration and freshness | Pending / blocking before applicable activity | Approved rights/expiry policy and stale listing tests | L4 |
| VAL-65 | Platform service remedy | Pending / blocking before applicable activity | Reviewed reschedule/refund terms and failure tests | L4 |

R1 applicability overlay: VAL-01/03–07 legal/privacy/terms/tax as applicable, 14–19/25 external complaints/evidence, 26–31 pilot operating cost/trust/referral excluding payment, 33/46–48 budget/cap/transition; 49–59 governance/food/advertising/IP, 62/63 analytics and acquisition. VAL-64 L4 expiry remains pending and R1 freshness proof required; VAL-60 organic independence R1/sponsorship R2; VAL-61 campaign inventory R2; VAL-65 service remedy R2/R3 as applicable; no seller-default reserve. VAL-32/34–45 exploratory cost/pricing then later monetization gates; no paid R1. VAL-02/08–13 commerce deferred; 20–24 superseded. Legal/Founder/Operator/Technical coordinate proof per activity.

| ID | Original unresolved detail | Updated R1 evidence / owner | Blocking point |
|---|---|---|---|
| BRD-VAL-01 | Staff permissions, sensitive capability MFA enforcement, owner transfer, account recovery | Founder/Technical: role/capability matrix and recovery/transfer policy, denial and revocation proof | Identity/seller/evidence specs; security gate |
| BRD-VAL-02 | Verification documents, badge and external link verification/recheck | Legal/Operator: four-category role/product/claims checklists, agreement, badge, channel verification, recheck and expiry; no blanket license assumption | L2 before actual onboarding; L1 before public; affected specs |
| BRD-VAL-03 | Block inventory, required taxonomy fields, variant availability, price/filter semantics and discontinued visibility | Founder/Legal/Technical: category dictionary and required/optional attrs, tags and taste mapping, units/price/sort/filter, material-edit classification, change/expiry workflow, freshness threshold & bulk exception, feed/update rules and block inventory; approved test cases | Catalogue/discovery/CMS/feed specs, L1 listing readiness |
| BRD-VAL-04 | Complaint evidence completeness, business-day calendar, urgent and appeal targets, escalation/coverage | Legal/Operator: category/recall/recourse matrix, clock start/pause, urgent legal deadlines, seller non-response, appeal notice and resource acknowledgment, staffing proof | Complaint/governance specs and applicable L1/L2/governance |
| BRD-VAL-05 | Privacy notice, retention, lawful disclosure, analytics definitions and statutory reports | Legal/Founder/Technical: permitted identifiers, guest dedup and consent/basis, no fingerprint, UTC/business reporting boundary, bot/self definition, deletion/recompute, small cohorts, valid click, necessary disclosure and reporting calendar | Analytics/evidence specs; L1/L2 before collection |
| BRD-VAL-06 | Notification matrix, accessibility, performance, recovery and propagation targets | Founder/Operator/Technical: notice matrix/SLA, SEO/asset revocation, target devices/accessibility, load/reliability/restore and monitoring | TDD/affected specs; technical/governance readiness |
| BRD-VAL-07 | KPI thresholds, measurement period, budget and stop/pause criteria | Founder: approve cohort, metric denominator and period, maximum evaluation period, cash/time cap, stop-loss and 30-day review; actual economics and staffing | Pilot budget, operational & founder launch |
| BRD-VAL-08 | CMS tenancy, stack compatibility, hosting and licenses (ADR-01/02/04/08–11/17) | Technical/Founder: .NET 11 and stack support/license, CMS exact version/fallback, tenant and publish tests, SEO/hosting stage quote; cost approved prior to provision | TDD/spikes, affected specs and technical gate |

All 8 BRD-VAL items open. No new BRD ID or policy decision invented.

### 13.2 TVAL-01–25 (original question/owner/due and current impact)
ARCH 0.6 §13.2 preserves original TDD 1.1 register and current impact; table retained. Current TDD-PD proof overlay follows. TVAL-01–23 open, 24 deferred commerce, 25 partial later reactivation, not closed.

| ID | TDD 1.1 validation question | Original owner/status | Original due point | Original trace | Current impact / evidence pending |
| --- | --- | --- | --- | --- | --- |
| TVAL-01 | .NET 11, EF/Npgsql, Node/Payload/Next versions supported, licenses, patches and STS upgrade plan | Technical / Open | Stack pinning | BRD-VAL-08; TSP-01/02 | Retain open; retest affected release paths |
| TVAL-02 | CMS delegated auth, tenant nested references/media, exact version anchor, editor preview, block schema | Technical / Open | CMS specs | BRD-VAL-03/08; TSP-02 | Extend exact listing and future campaign version contract |
| TVAL-03 | Cookie host scope, BFF routing, CSRF, key store and session revoke across tasks | Technical / Open | Identity specs/launch | BRD-VAL-01/08; TSP-03/14 | Retain open; retest affected release paths |
| TVAL-04 | Staff capability matrix, owner transfer, MFA/recovery/break-glass | Founder/Technical / Open | Identity/seller specs | BRD-VAL-01; TSP-14/19 | Extend sensitive campaign/billing capability permissions |
| TVAL-05 | SSR/ISR split, authoritative fail-closed checks, asset policy and propagation target | Technical / Open | Publishing/launch | BRD-VAL-06/08; VAL-50; TSP-04 | Extend all SEO/public/expiry and sponsor paths; CSP-SEO |
| TVAL-06 | OpenAPI/RFC9457/client generation, compatibility rules and idempotency contracts | Technical / Open | Shared API baseline | BRD-VAL-08; TSP-05 | Retain open; retest affected release paths |
| TVAL-07 | Thai search normalization/relevance, sample data, filters/facets/price/sort semantics | Founder/Technical / Open | Discovery specs | BRD-VAL-03; TSP-06 | Revise category-specific fields, Thai/English filters and related |
| TVAL-08 | Hangfire PG adapter/license, worker concurrency/permissions, dashboard and retry rules | Technical / Open | Worker baseline | BRD-VAL-08; TSP-07/11 | Retain open; retest affected release paths |
| TVAL-09 | Atomic outbox, handler receipt, lease, crash/replay and monotonic publication | Technical / Open | Async/publication specs | BRD-VAL-08; TSP-08 | Extend reservation and allowance atomic invariant; CSP-CAM/ENT |
| TVAL-10 | Analytics metric definitions, consent/purpose, privacy/retention, small cohorts, reconciliation | Founder/Legal/Technical / Open | Reporting specs/launch | BRD-VAL-05/07; VAL-51; TSP-09 | Revise R1 baseline qualified engagement, R2 attribution and R3 cohort privacy |
| TVAL-11 | Email provider, notification matrix, delivery/retry/notice evidence and polling | Operator/Technical / Open | Notification specs/launch | BRD-VAL-06; TSP-10 | Retain open; retest affected release paths |
| TVAL-12 | Shared RDS sizing, extension/role/migration isolation and backup topology | Technical / Open | Infra approval | BRD-VAL-08; TSP-11/17/18 | Extend reservation load and analytics retention sizing |
| TVAL-13 | AWS region, account/network, origin security, quote and budget implications | Founder/Technical/Legal / Open | Infra purchase/launch | BRD-VAL-07/08; VAL-33/47; TSP-12 | Extend stage profile cost and marketing traffic |
| TVAL-14 | CI/path filters, compatibility, IaC choice and migration/rollback | Technical / Open | Deployment baseline | BRD-VAL-08; TSP-13 | Retain open; retest affected release paths |
| TVAL-15 | Evidence access, quarantine, scan, retention/deletion, backup/legal hold, media suppression | Technical/Legal / Open | Evidence specs/launch | BRD-VAL-05; VAL-06/49/52; TSP-15 | Extend category/creative evidence and governed media |
| TVAL-16 | Telemetry redaction/alerts, thresholds, on-call/operator capacity and logs cost | Operator/Technical / Open | Operational readiness | BRD-VAL-04/06; TSP-16/18 | Retain open; retest affected release paths |
| TVAL-17 | End-to-end restore and measured RPO/RTO, object/CMS consistency, key recovery | Technical/Operator / Open | Public launch | BRD-VAL-06; TSP-17 | Retain open; retest affected release paths |
| TVAL-18 | Workload, accessibility, performance, availability and scaling budget | Founder/Technical / Open | Acceptance/launch | BRD-VAL-06/07/08; TSP-18 | Extend crawler, multi-category/analytics and campaign load |
| TVAL-19 | Threat model, tenant/case abuse, verified links/badge, identity and agreement evidence, legal disclosures | Legal/Technical/Operator / Open | Affected specs/launch | BRD-VAL-01/02/05; VAL-01/03–06/49–52; TSP-19 | Extend versioned approval, advertising/urgent safety and billing threat tests |
| TVAL-20 | Complaint completeness/calendar, urgent response, appeal/notice, remedy proof and unresolved escalation | Founder/Legal/Operator / Open | Complaint specs/launch | BRD-VAL-04; VAL-14–19/25/49/53; TSP-19 | Extend service remedy separately |
| TVAL-21 | Final block inventory, variant-level availability, price rounding/filter/discontinued rules, taxonomy | Founder / Open | Affected specs | BRD-VAL-03; TSP-02/06 | Revise multi-category attributes and listing approval semantics |
| TVAL-22 | Pilot terms, approved KPI thresholds/period, cash/time ceiling, pause, actual 5 roasters and operator coverage | Founder/Operator / Open | Private preview as applicable/public launch | BRD-VAL-07; VAL-27–29/33/46–48; TSP-12/18 | Revise ~12 brands, release cohorts, 30-day review and cap |
| TVAL-23 | Governance/Legal: written applicable food/content-platform/consumer/data, agreements, badge/terms and complaint/report duties; reconcile later legal revisions | Legal/Founder / Open | Applicable real data/public launch | BRD-VAL-02/04/05; VAL-01/03–06/25/49–53 | Extend PRODUCT 0.7 legal gates including L3 split and advertising, not legal evidence |
| TVAL-24 | Payment, direct transfer provider/funds flow, payee, slip, settlement exceptions, commerce fraud/refund reconciliation | Founder/Legal/Technical / Deferred | Release 2 gates only | VAL-02/07–13/18/30–31/53 | Deferred: no release assignment; L3-C only if separately revived |
| TVAL-25 | Monetization prices, subscription/quota, voluntary packages, cost/contribution, billing/tax/consumer membership | Founder / Deferred | Monetization gates | VAL-26/32/34–45/48 | Partial reactivation: R2 free entitlement/campaign terms, R3 own fee pricing/billing/cancel/remedy; order quota/consumer paid remain deferred; no evidence closed |

| Additional proof area | Existing validation ID / blocker |
|---|---|
| TDD-PD01 typed JSONB schema, validation and indexed projections, version evolution | TVAL-07/21/02; BRD-VAL-03/08; catalogue/discovery specs |
| TDD-PD02 immutable Catalogue approval, safe commercial fields, exact CMS ack, race and freshness | TVAL-02/05/09/19/21; VAL-54/59/64; material field matrix before affected specs |
| TDD-PD03 authoritative media/SEO, origin bypass, propagation and cost | TVAL-05/15/18/19; CSP-SEO; public surfaces specs and launch |
| TDD-PD04 activity replay, source approval, chronological/filter correctness and load | TVAL-09/18/21; TSP-08/18; feed specs |
| TDD-PD05 guest lawful identity/valid events/dedup and metric version/privacy | TVAL-10/22; VAL-06/51/62/63; analytics specs and collection |
| Urgent recall/closure proof and approval checklists | TVAL-19/20/23; VAL-54/57/59; governance and legal gates |

Existing TVAL-24 old due “Release 2” replaced by L3-C only if revived. TVAL-25 later R2 free entitlement and R3 approved own fee/renewal/remedy, no order quota; R1 cost observations only. No technical validation passed.

### 13.3 TSP-01–19 (original planned evidence retained)
Original caps proposed, not cost/schedule authorization. Older wording is evidence floor; overlay adds affected R1 criteria.

| Spike | Goal / proposed cap | Pass evidence and fallback | Owner / consumer |
|---|---|---|---|
| TSP-01 | Runtime/SDK/EF/Npgsql/Node compatibility; 1–2 pd | Supported version/patch/license matrix, container build and real PG integration test; if blocked, seek founder-approved runtime/upgrade alternative | Technical; stack baseline |
| TSP-02 | Payload tenancy + delegated auth/version/preview; 2–3 pd | A/B seller and nested/media bypass denied, approved version pinned, draft/private admin not public, block compatibility; if exact version retrieval fails use immutable published snapshot fallback; retest all criteria; other isolation failures require remediation, no unrestricted admin | Technical; Content Integration |
| TSP-03 | AWS/local same-origin route, cookie, CSRF, key persistence; 1–2 pd | All three hosts sign-in/out, session scope, origin bypass denied, cookies forwarded only appropriate paths, no shared cache; adjust BFF/routing | Technical; Identity |
| TSP-04 | Next SSR/cache, suspend/reinstate and race; 2 pd | Warm old caches, disable authority, delay event, direct/list/search/featured/meta/favorite links hidden, old publisher cannot revive, independent product restriction preserved; force more SSR/disable unsafe cache | Technical; Governance |
| TSP-05 | OpenAPI → generated TS, Problem Details/version check; 1 pd | Reproducible generated client, field errors and compatibility CI failure proof; refine generation tool | Technical; all apps |
| TSP-06 | Thai/English PostgreSQL relevance/filter load; 2 pd | Representative catalogue/query set, expected ranking/filter/facet cases and query plans, agreed benchmark; improve normalization/index or review alternative engine | Technical/Founder; Discovery |
| TSP-07 | Hangfire + PG storage and worker; 1–2 pd | License/support matrix, durable restart/retry, restricted dashboard, controlled DB connections and storage migrations; simpler durable PG dispatcher alternative requires review | Technical; Worker |
| TSP-08 | Outbox crash/replay/duplicate ordering; 2 pd | Atomic change+event evidence, crash after enqueue/external call, duplicate safe effect, version ack, dead-letter/reconcile; correct claim/dedupe design before use | Technical; Integration |
| TSP-09 | Analytics privacy and aggregate accuracy; 1–2 pd | Known fixtures reconcile, seller-only aggregates, no raw identities, late/duplicate/backfill test, approved definitions; reduce dimensions or use minimal manual measures | Technical/Legal/Founder; Reporting |
| TSP-10 | Email adapter, delivery, bounce/retry, notice privacy; 1 pd | Sandbox/domain approval path, version template, bounced/failed delivery visible, no sensitive data; alternate provider/manual follow-up | Technical/Operator; Notification |
| TSP-11 | PostgreSQL shared-instance resource/isolation; 1–2 pd | Two DB/role separation, extension/storage support, connection/load budget and backup test; adjust pools/class or separate instances with cost approval | Technical; Infra |
| TSP-12 | AWS region/network/origins and pricing/operational feasibility; 2 pd | Region/processor review, sandbox architecture/config test, cost model incl. staging and fixed overhead, reviewed security/network paths; simplify topology or seek approved hosting variance | Technical/Founder/Legal; Budget/Infra |
| TSP-13 | GitHub Actions/path dependencies, migration/rollback; 1–2 pd | Contract shared change triggers dependents, Build/staging deploy and manual production gate, expand/contract/rollback rehearsal; fix pipeline before prod | Technical; Delivery |
| TSP-14 | MFA, owner/staff revocation, recovery; 1–2 pd | Mandatory privileged MFA including sensitive staff access and denial without verified factor; lost factor/owner transfer workflow and incident access test; no bypass; refine recovery/role policy | Technical/Founder; Identity |
| TSP-15 | S3 private evidence/public media access and file safety; 2 pd | Cross-case/seller denial, token expiry, upload quarantine/type/size/scanning strategy, retention and revocation limits, no CDN leak; proxy private access/simplify accepted types | Technical/Legal; Seller/Dispute |
| TSP-16 | OTel/redaction/alerts; 1 pd | Correlation across API/worker/CMS, redacted sensitive fields, synthetic alert and cost/retention review; reduce signal volume, adjust pipeline | Technical/Operator; Ops |
| TSP-17 | RDS PITR + CMS/S3/data protection restore; 2–3 pd | Isolated end-to-end drill, actual RPO/RTO with object/version/outbox recon and safe reopen; revise backup/topology or targets explicitly | Technical/Operator; Launch |
| TSP-18 | Load/accessibility/sizing and staffing; 2–3 pd | Representative p95/availability/load and critical-flow accessibility evidence, cost/memory/DB metrics and operational case workload; calibrate targets/scale with founder | Technical/Operator; Acceptance/Budget |
| TSP-19 | Governance/security integrated threat and acceptance proof; 2–3 pd | All critical cross-tenant/guest token/private notes/external redirect, agreement, urgent/suspension/appeal/remedy tests, documented legal policy dependencies; fix before opening | Technical/Legal/Operator; Launch |

| Spike extension | R1 extra exit evidence |
|---|---|
| TSP-02/04/08 | Immutable approved listing ref independent of CMS, pending/safe old, sensitive draft/price race, out-of-order ack, stale and unsafe suppression across all paths |
| TSP-06 | Four representative category datasets, typed JSONB validation/projections, Thai facets and related query load, category schema evolution |
| TSP-08/18 | Published activity occurrence/duplicate/replay and query-time follow feed at representative load; no fanout |
| TSP-09 | Pair synthetic fixtures, raw vs qualified, guest no identity until approved, bot/self/late/retention, no personal export, coverage |
| TSP-11/12/18 | Crawler/guarded media, JSONB indexes, event retention, ~12 brand workload, stage cost approval |
| TSP-15 | Governed media origin/access, safe cache classification, range/redirect/no direct origin, evidence remains private |
| TSP-16/17/19 | Replay/restore current listing, asset version, freshness and feed/reporting; recall without order, all-surface gate tests |
| Others | Original criteria retained; re-run affected contracts and acceptance, no completion inferred |

### 13.4 Three candidate spikes (not official new TSP IDs)

| Candidate / proposed owner | Stage and dependency / consuming spec | Evidence criterion and safe fallback | Trace / indicative effort |
|---|---|---|---|
| CSP-SEO — Technical | R1 after TSP-04 synthetic visibility fixture and CMS version contract prototype; before SEO/share/sitemap slice specs; final integrated tests after delivery | Warm caches, delayed invalidation, authority outage, suspended brand/listing/meta/OG/redirect/canonical/sitemap/related/feed/media; assert no current unauthorized served data, eligible pages crawlable, no duplicate/indexed private routes; if unsafe force SSR/disable CDN route and retest | AP-D03/08; VAL-50/57/58/62; TVAL-05/18; 1–2 pd proposed |
| CSP-CAM — Technical + Founder/Operator | Before R2 campaign spec; after local PG/transaction/outbox foundations; synthetic inventory and entitlement contract stubs; joint test with CSP-ENT (no requirement to finish R2 feature first) | Concurrent last slot, overlapping multi-bucket/cross-category shared slots, retry/idempotency/cancel/reschedule/expiry/rollback, rotation context and labels, approval and fail-closed; no overbooking or unearned allowance; simplify fixed slots with same checks or stop launch | AP-D05/08; VAL-60/61/65; TVAL-09/18; 2–3 pd proposed |
| CSP-ENT — Technical + Founder/Legal/Accounting | Before R2 allowance spec and R3 billing spec; after PG local contract prototype; pair test with CSP-CAM; re-run R3 receipt/remedy after approved terms | Competing allowance consumes with final slot, no partial commit or negative balance, duplicate request/receipt, UTC period/timezone boundaries, expired grants during job outage, no implicit renewal, cancellation, platform affected entitlement reschedule/refund evidence and limited profile; if unsafe simplify package/slots or keep stage disabled; no bypass | AP-D06/08; VAL-38/39/44/61/64/65; TVAL-09/25; 1–2 pd proposed |

19 planned TSP retained; three candidates only. CSP-SEO R1 after synthetic CMS/version and authority foundation, before SEO/governed media specs; may combine with TSP-04/15 if distinct proof retained. CSP-CAM/CSP-ENT R2/R3 later and no R1 runtime dependency. No TSP-20–22 assigned. SR-TD06: bundle with foundation when exit criteria independently evidenced, not blanket upfront phase. Source facts and privacy before event-producing features; test synthetic data only until applicable gates. No real infrastructure expenditure approved.

### 13.5 Launch gates — none approved

| Gate | Activity blocked until evidence and approval | Key trace |
|---|---|---|
| L0 | Internal synthetic-only design/test, requires separate internal work authorization; no public activity or actual personal/brand data | PRODUCT §11 |
| L1 | Public discovery/visitor data; named operator/entity, reviewed public terms, privacy/data legal basis before collection, applicable food/listing and advertising claims, content/IP, moderation and complaint channel, required filings | VAL-01/03–07/49–51/54–59/62 |
| L2 | Actual onboarding/contracting and verification data; identified contracting party, privacy/security before collection, seller agreement/version and applicable evidence/checklist; approve relevant brand/listing before public display | VAL-05/06/27/28/52/54–56/58/59 |
| L3-M (under L3) | Free or paid marketing campaigns: applicable L1/L2, reviewed advertising permission/claims/sponsored disclosure, approval separation, inventory/delivery safety, measurement and governance | VAL-59–62/65 as applicable |
| L3-C (under L3) | Internal commerce: deferred/blocking; actual funds flow, payee/slip/order/payment/consumer compliance, all applicable previous gates and reapproval | VAL-02/07–15/18; Payment Gate |
| L4 | Paid marketing membership/packages: applicable L1/L2/L3-M, approved price, terms, billing/tax, expiration and service remedy. **No dependency on L3-C** | VAL-32/36–44/48/64/65 |
| Payment | Merchandise commerce only; deferred/blocking until provider capabilities, contract, actual receipt/refund and reconciliation tests; no provider built now | VAL-02/08–13 |
| Financial Risk | Approved operating contingency, fraud/abuse controls, own service obligations and incident pause per marketing stage; no seller-default exposure caps/reserve | VAL-25/47/53/65 |
| Pilot Budget | Approved development/operating cash and founder time ceiling, criteria, review cadence and stop-loss | VAL-33/46–48 |
| Governance Readiness | Versioned checks, accessible complaint and urgent safety/enforcement/appeal, remedy evidence, aggregate/regulatory reporting and audit | VAL-16/17/25/49–54/57/59–62 |
| Operational & Seller Readiness | Invited approved cohort, signed applicable terms, training/workload/escalation, E2E acceptance under current scope | VAL-27–29/48 |
| Technical/security/privacy acceptance | Critical path integration/negative tests, applicable legal data controls, performance/accessibility, restore and monitoring evidence; no critical leaks | TVAL-01–23; TSP-01–19 as relevant |
| Seller Monetization | Tested paid offers, costs/contribution, approved terms/price, manual receipt/renewal/cancel/refund and paid entitlement tests | VAL-26/32/34–41/44/48/65 |
| Consumer Monetization | Deferred; no paid consumer access in MVP | VAL-42/43/44 |
| Founder Launch | Recorded named owner, activity/scope, evidence/version refs, outstanding risks, date, applicable gate approvals and rollback/pause procedure | All applicable above |

Preserve L3 umbrella split L3-M marketing and L3-C deferred commerce; L4 needs applicable L1/L2/L3-M, not L3-C. Private Preview still requires applicable real-data onboarding privacy/security/legal terms, budget and operational gates. Public beta only after L1 and applicable L2, approved public listing/claims, governance, critical acceptance, restore, cost/cap and founder launch record. Payment deferred not passed. Financial Risk covers operating/legal/abuse and actual own-service obligations as appropriate, no protection reserve. Stage authorization server-enforced default deny; no public/real data, campaigns or paid fee enablement from this document. No paid AWS resources until explicit stage cost approval. Pause blocks unsafe new activity and visibility, preserves independent case/appeal access, existing rights and remedy obligations. Reopen only after authorization and current checks.

### 13.6 Activity capability matrix and stage approval record (SR-PD04)
| Capability / activity | Required authorization before actual activity | Incident pause / recovery behavior |
|---|---|---|
| Internal synthetic design and tests | L0 separate internal authorization, no real data; approved spending if any | May continue in isolated authorized environment; cannot publish actual data |
| Real brand invitation/onboarding/verification or agreement | Applicable L2, lawful processing/security, identified operator/terms/evidence, operational/budget and founder authority for that activity | Deny new or unsafe activities in affected scope; retain authorized case/appeal |
| Listing approval/public publishing and eligible browse/media/outbound | Applicable L1/L2 by activity/scope, approved brand/listing/evidence/claims/IP, governance, security/technical and budget/readiness, explicit public launch authorization | Hide affected/ineligible resources and deny unsafe writes or redirects; no public visibility after restore until reconciled and approved |
| Visitor event collection/aggregation | Applicable L1 and approved purpose/legal basis, identifier/consent as applicable, privacy/metric policy and security; no guest identifier without approval | Stop affected/unlawful/uncertain collection; permitted aggregate/access only; show coverage gap |
| Consumer registration/favorite/follow/feed | Applicable L1, approved privacy, identity/security and public feature authorization; current eligibility for reads | Deny unsafe new writes or hidden content; preserve authorized management/removal when safe |
| Complaint intake and existing case access | Applicable privacy/security/legal complaint authorization for actual activity, guest verification for tracking or registered/case participant authorization; no order or membership needed | Maintain safe, independently authorized intake/access and recourse; if affected technical path unsafe, provide approved alternate safe channel and reconcile case evidence |
| Seller appeal and existing remedy coordination | Applicable agreement/complaint authorization and actor/case/resource permissions; operator authority | Preserve authorized case/appeal access, notices and existing obligations; no blanket lockout from seller suspension; alternate safe route if needed |
| Recovery, restriction and governance actions | Authorized Operator, required evidence, current scope, applicable controls; Founder launch/reopen authority where applicable | Actions continue only via independently authorized, safe operational channel; maintain audit/reconcile; no automatic public reopen |
| Campaign booking/serving | R2, applicable L1/L2 + L3-M, all relevant gates | Disabled in R1 |
| Paid membership/package activation/collection | R3, L4 + applicable L1/L2/L3-M and seller monetization; no L3-C dependency | Disabled in R1 |
| Internal commerce/payments | Deferred, L3-C + Payment and all applicable gates, separate scope approval | Absent in R1–R3 |

The matrix is an explicit business/technical control model, not legal advice or approval. Apply gates per actual activity, environment, resource/brand/category scope and applicable policy version; do not require L1 public-beta authorization merely to perform separately authorized L2 onboarding, or allow actual visitor data under L0. Complaint/appeal access is independent of a marketing pause, but never bypasses applicable privacy/security/authorization; alternative safe channel requires approved handling, audit and follow-up. No capability is passed or activated by this table.

Technical shared rule: store explicit stage approval record under a small existing Business operational/configuration authority (exact owner/shape to agree in foundation; not new service or generic policy engine). Proposed record includes activity/capability, environment and resource/brand/category scope if applicable, referenced gate evidence, policy/version, approving actor/time, effective duration if any, revocation/pause status/reason and authority reference. Only authorized Operator/Founder as applicable may record approval based on required evidence; authorization check never assumes legal conclusion or ability to self-approve. Server checks applicable current record + current role/resource/evidence/restriction every real API, job/public/asset/outbound/collection entry; absent, mismatched environment/scope, expired/revoked, recovery hold or uncertain authority denies affected action. Policy and approval history audited; read/cache projections not authority. Separate L0 synthetic path and stage rollout; no runtime Campaign/Membership/commercial placeholders. Scope-specific pause permits independently authorized safe complaint/appeal/recourse; if primary path unsafe, documented approved alternate channel with reconciliation and access control. Test stage/role/tenant negative and recovery hold including restored old approval. TSP-19 and TVAL-19/23 remain open.

### 13.7 Review findings — dependency overlay (SR-PD06)
All VAL-01–65, BRD-VAL-01–08, TVAL-01–25, TSP-01–19 and three candidate IDs above retained unchanged. No official new spike ID or validation closure. Prior Spike extensions remain; §10.2 adds explicit exit criteria to existing spikes. Catalogue/approval/freshness dictionary and composition proof before affected specs; feedback/metric privacy before feed and analytics instrumentation; stage capability/authority proof before actual activity; restore reapplication and guarded media proof before public release; stage quote and cost before provisioning. Timeboxes remain proposals, not authorized expenditure. CSP-SEO R1 candidate, CSP-CAM/ENT later. Allow planning and synthetically authorized unaffected foundation work without pre-executing all spikes; no dependency bypass and no claim of revised story DAG.

## 14. Downstream impact and rebaseline handoff

Original integrated plan remains historical: 50 user stories, 20 technical foundations, 19 spikes (plus three architecture candidates). ARCH 0.6 §§12.2/12.3 contains all individual 50/20 dispositions, not a newly approved DAG. This TDD changes shared contracts, not trackers, status or delivery estimates.
| Area | Dependency and impact |
|---|---|
| Foundations | Retain identity/tenant, CI, API, PG, outbox, worker, security, CMS scoped version and AWS stage profile. Add typed schema contract/visibility and governed media proof to owning foundations. |
| Catalogue | Category dictionary and approved field matrix → JSONB/relational contract → listing review/version/availability/freshness → publish/eligible query; no CMS draft leakage |
| Discovery/SEO | Eligible catalogue/verified storefront and authority → category search/related/editorial/new releases/SEO/direct media; CSP-SEO at dependency point |
| Engagement | Identity + current visibility + committed publication/activity facts → favorite/follow/Following Feed; no fan-out |
| Reporting | Approved minimal event/identity definitions and fact producer contracts (TF-16) precede feature telemetry, US-047–049 report consumers downstream; no dashboard prerequisite for source facts |
| Governance | Legal category/recall/notice/evidence SLA matrix + identity + current restrictions → complaint/enforcement/appeal → real activity acceptance |
| Later | Campaign/entitlement and billing deferred, CSP-CAM/ENT later; no pending R2 work required to accept R1 |

Replan incrementally with cp-to-stories/cp-plan-stories only after cross-document review and appropriate sign-off. Do not create backlog or claim cycle-free revised graph here. New changes to plan size or requirements require impact estimate and Founder approval, not automatic expansion. Existing code/repository not inspected; greenfield assumption to validate; no scaffolding, deployment or real-data tests.

## 15. Consistency re-review and approval

| Design check | Result at document level | Remaining block |
|---|---|---|
| R1 nine features, R2/R3 deferred | Aligned with PRODUCT 0.7/ARCH 0.6/BRD 1.3 | Formal baseline sign-off |
| Typed persistence and immutable listing | Confirmed TDD-PD01/02, independent CMS fallback | Dictionary/review matrix, TSP-02/06/08 |
| Eligibility including media/SEO | Confirmed authoritative route, no governed cache bypass | CSP-SEO/TSP-04/15 |
| Freshness/availability/enforcement | Independent; no assumed 30/60 thresholds | VAL-64/BRD-VAL-03 |
| Feed ownership/replay | Query-time eligible activity, no new service | TSP-08/18 |
| Pair analytics privacy | Registered first, optional approved guest, distinct raw and no sales | TSP-09/VAL-62 |
| Complaints/appeals/recall | Case/remedy separate, owner acknowledgement, no order data or compensation | Legal and TSP-19 |
| Stage and legal gates | L3-M/C, L4 not dependent on commerce; all pending | Written evidence and budget |
| Historical/validation IDs | Preserved distinct tables and overlays | Cross-document review and incremental DAG |
| Technical baseline | Existing stack, no spec/code/repository change | Compatibility, sizing/licenses, recovery, NFR |

AI-F01–12 and FR-01–12 remain architecture/product design dispositions, no evidence closure. R1 fixes baseline event dependency, category schema, authority, version publication, legal activity check and incremental scope; campaign race/allowance/expiry tests later. Strategic Pivot System Review SR-PV01–08 and confirmed SR-PD01–06 reconciled in the paired documents; current reassessment is a document-level re-review, not an independent second reviewer.

### 15.1 System review findings reconciliation — Revision 1.3
| Finding | Severity | Document-level resolution | Outstanding evidence / owner |
|---|---|---|---|
| SR-PV01 | P1 | Explicit approved listing composition and version-bound commercial whitelist; no draft/common-field or stale variant bypass | BRD-VAL-03, TVAL-02/07/09/21, TSP-02/04/06/08; Product/Architecture/Legal |
| SR-PV02 | P1 | Confirmation targets current publicly acknowledged ApprovedListingRevision; no implicit transfer/extension of required evidence or enforcement | Threshold/reconfirmation policy and race/bulk proof, BRD-VAL-03/VAL-64, TSP-04/08/19; Product/Architecture |
| SR-PV03 | P1 | Fail-closed recovery; reconcile post-checkpoint restrictions/revocations/deletion and uncertain items; Operator approval before applicable Founder reopening | TVAL-15/17/19, TSP-15/17/19, approved runbook and drill; Operator/Engineering/Legal |
| SR-PV04 | P1 | Explicit activity matrix and scoped stage approval records; preserve safe complaint/appeal paths | Applicable legal/terms, actor matrix and negative stage/pause tests; VAL-06/49/50, TVAL-19/23, TSP-19; Founder/Legal/Architecture |
| SR-PV05 | P2 | BRD 1.2 qualified-pair definition canonical for R1; current revision carries it verbatim in meaning; PRODUCT concept wording broader, no view-only qualification | Metric/guest identity/legal definitions and TSP-09; VAL-62/BRD-VAL-05; Founder/Legal/Reporting |
| SR-PV06 | P2 | Immutable historical activity occurrence separate from current eligible product/availability view; no edit bump or false restock CTA | Restock/repost semantics and tests; BRD-VAL-03, TSP-08/18/CSP-SEO; Product/Architecture |
| SR-PV07 | P2 | Minimum viable four-category dictionary and material-edit/variant taxonomy before dependent Catalogue spec; no industrial-scale master data or guessed mandatory fields | Approved schema/claims dictionary and Thai fixture proof; BRD-VAL-03, VAL-54/59, TSP-06; Product/Legal/Engineering |
| SR-PV08 | P2 | Governed media candidate cost/performance evidence before production profile, retain all-surface authority; no premature cache/service | TSP-04/15/18, CSP-SEO, TVAL-05/13/15/18, approved cost/propagation targets; Technical/Founder |

All eight findings addressed at document-design level only; no implementation/test/evidence closure. P1 remedies are shared rules, not verified controls. P2 dictionary, operational cost and metric policies remain unresolved at their dependency points.

### Advisory System Re-review score — BRD/TDD 1.3
Same ten equally weighted dimensions as preceding Strategic Pivot System Review; previous total 90.1/100 = 9.01/10. This is a document-level reassessment by the same assistant, not an independent audit or measured launch readiness.

| Dimension | Prior 1.2 | Rev 1.3 pair | Remaining gap |
|---|---:|---:|---|
| Product Strategy & Scope | 9.6 | 9.6 | Formal approval still pending |
| Business Requirements | 9.1 | 9.4 | Category dictionary and exact policy values pending |
| Architecture Simplicity | 9.5 | 9.5 | No added modules; feasibility remains |
| Domain & Data Ownership | 9.1 | 9.5 | Composition/version proof pending |
| Shared Technical Contracts | 8.8 | 9.5 | Matrix/confirmation/restore semantics explicit, tests pending |
| Security & Governance | 9.0 | 9.3 | Gate, privacy and recovery proof pending |
| Marketing Value & Analytics | 9.0 | 9.2 | Metric definition canonical; audience/identity unvalidated |
| Operational & Recovery Design | 8.4 | 9.1 | Restore, post-checkpoint evidence and staffing drills pending |
| Cost & Feasibility | 8.1 | 8.5 | Dependency-based spikes, no stage quote or budget |
| Traceability & SDLC Readiness | 9.5 | 9.6 | Formal sign-off and replan/DAG pending |

**Total 93.2/100 = 9.32/10 (previous 9.01; +0.31).** No P0 identified. Four P1 and four P2 design findings have explicit dispositions; their implementation/approval/evidence gates remain open. Conditional pass for document review and dependency-based planning subject to human approval; not READY for all specs, no authorization for real-data operation or Launch. No test, spike, deployment, legal review or financial approval performed. No new Validation or Launch Gate marked passed.

### 15.2 Historical Rev 1.2 advisory TDD-only score (reference only)
Equal-weight 10 dimensions (0–10); judgment only, not measured readiness or independent audit.
| Dimension | Rating | Remaining |
|---|---:|---|
| Product/release fit | 9.6 | Sign-off |
| Module boundaries/reuse | 9.5 | Contract/architecture tests |
| Typed persistence/approval consistency | 9.4 | Policy, migration and race evidence |
| Publishing/media/SEO | 9.4 | CSP-SEO and CMS proof |
| Feed/discovery | 9.3 | Thai search and load |
| Measurement/privacy | 9.1 | Lawful identity and fixture tests |
| Security/governance | 9.3 | Legal, role and recall proof |
| Operations/cost/recovery | 8.8 | Quote, restore and coverage |
| Validation/testability | 9.3 | Planned not run |
| Traceability/handoff | 9.6 | TDD/BRD review and DAG |

Total **93.3/100 = 9.33/10 (9.3 rounded)**. Suitable for Founder Review, **NO GO for public launch/real data without applicable approved gates**. No comparable verified TDD 1.1 score asserted. Score cannot approve architecture, budget, validation or launch.

| Approval record | Actual status |
|---|---|
| TDD-D01–20, SR-TD01–06 | Confirmed historic decisions, current dispositions |
| PD-01–28, AP-D01–10, BRD-PD01–10 | Founder confirmed, not budget or written legal review |
| TDD-PD01–05 | Founder confirmed rebaseline Round 1; no additional conditions |
| SR-PD01–06 | Founder confirmed System Review directions; no validation, formal sign-off or launch approved |
| BRD/TDD 1.3 and concept revisions | Draft; formal approval pending; 1.2 historical |
| Technical owner, legal, budget, deployment and launch | Pending; no test or spike run |
| Downstream workflow | cp-system-review before formal sign-off; then cp-setup and incremental story/slice replan; no tracker publication |

## 16. Source verification and change control
Historical 1.2 provenance below is retained. Latest Coffee Collective folder inventory rechecked 2026-12-27: Product 0.7, Architecture 0.6, BRD 1.2 and TDD 1.2 exact source copies; no newer relevant revision found before editing. TDD 1.1 and both 1.2 documents unchanged; this is separate paired 1.3 Draft. No repository, provider quote, current legal classification or live deployment inspected.

| Source | Backing file ID | Library ID | SHA-256 |
|---|---|---|---|
| PRODUCT(10).md Rev 0.7 | file_00000000c4509211a0207524ea64de82 | libfile_906788a0b6788191a14195f0ccbdc53c | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| ARCHITECTURE(6).md Rev 0.6 | file_000000000bc092119563db38b396d48e | libfile_17ce61fc0618819181ddba2252539079 | c58195398ebf6f89617f7d637cbd827c2de0f35364793812c9b64899651f37dd |
| BRD(1).md Rev 1.2 | file_000000009e2c9211964863bc688895e7 | libfile_c9436dba2fe081919013a7f08900401f | a0cb8c474b61a31a3fd75ecc4d1dbf8d096033ec23aa3f049ed79242e34a7b1e |
| TDD(2).md Rev 1.1 | file_000000004e249211b4a53c017dc8f80d | libfile_81d47c913e008191aa8f19f17eeae97b | 8e9c4904a2464d091f21f0f0712fe0f7d6f7cd54d0e7eb2e9999b2d15f5a5b0c |

### 16.1 Revision 1.3 provenance
| Source | File identity / checksum |
|---|---|
| BRD(1).md Rev 1.2 | file_000000009e2c9211964863bc688895e7 / libfile_c9436dba2fe081919013a7f08900401f / a0cb8c474b61a31a3fd75ecc4d1dbf8d096033ec23aa3f049ed79242e34a7b1e |
| TDD(3).md Rev 1.2 | file_0000000064f49211973f0433f98f2d8f / libfile_35752e1746d88191a16821e99a895ba4 / 75f576dabc97f771496722147c81251febc9d36dbd2c804b05a1d58fe8cb6983 |
| Paired BRD.md Rev 1.3 (new deliverable) | SHA-256 c2eee33083db4f1d0bfc8747a5b366b2706ad89d529778c9897229d7542ac59c |
| PRODUCT 0.7 and ARCHITECTURE 0.6 | unchanged, checksums above |

Confirmed SR-PD01–06; eight findings addressed at design level only. No Tracker or integrated plan mutation, no code, no external legal determination, no evidence closure, no launch or cost authority.
