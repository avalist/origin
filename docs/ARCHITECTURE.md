# Coffee Collective — Solution Architecture

> Revision 0.6 | 27 December 2026 | **Draft for Founder Review**
> Product direction: PRODUCT Revision 0.7; architecture baseline: Revision 0.5. PD-01–28 and AP-D01–10 are confirmed founder directions, not formal sign-off. BRD/TDD Revision 1.1 and the integrated R1 slice plan remain unchanged historical baselines pending explicit rebaseline.
> **No launch, expenditure, commercial terms, validation closure or implementation authorization.**

## 1. Executive decision and constraints

Coffee Collective pivots from a coffee marketplace to a Thai-first discovery and marketing platform for independent Coffee, Tea, Matcha and Craft Chocolate brands. The seller pays for the platform's own marketing service, not commission on merchandise. Consumer use remains free; external purchase channels remain seller-controlled. Discovery, promotion and measurable *intent* are the value proposition, not an internal order system or evidence of completed sales.

Keep the existing stack and three application surfaces, one business modular monolith and one managed PostgreSQL instance per environment initially, with one business database. **Changed 2026-12-30:** R1 has no separate CMS. The Content module keeps storefront content in the business database ([R1-FS08 §9](specs/slice-r1-fs08.md), §3.1). In tables and history below that still say CMS or Payload, read "the Content module" for R1. Evolve existing modules rather than build new deployables; only Campaign and Membership are new/expanded marketing domain boundaries. Reporting remains PostgreSQL-based. The founder is initially the operator; approximately 12 invited brands across four categories are the proposed cohort under an approved budget, replacing the old five-roaster assumption. The architecture must support small-scale operation without creating obligations before gates.

**Scope precedence:** PRODUCT 0.7 active sections and AP decisions govern this draft's concept direction. Historical PRODUCT 0.6 appendix, ARCHITECTURE 0.5, BRD/TDD 1.1 and integrated plan are preserved as evidence, not normative for changed scope. Unchanged BRD/TDD directions are retained, but not automatically repinned or approved. The proposed refinements in this document require review and evidence; exact business rule semantics belong in BRD/TDD and slice specs. No provider support, legal classification or actual workload is asserted verified.

### 1.1 Release boundaries and activation

| Release | Business outcome / feature scope | Technical scope | Explicit exclusions / activation |
|---|---|---|---|
| R1 Discovery Foundation | FEAT-01/02/03/04/08/11/14/16 basic/17; invite-only brand approval, listing review in some cases (changed 2026-12-31, §4); category discovery, SEO, editorial, sharing, related products, new releases, Favorites, Follow, Following Feed, external links, complaints/appeals, analytics | Identity, Seller, Catalogue, Content Integration, Discovery, Engagement, Dispute, Reporting, Notification/Audit; foundational usage events before instrumented traffic; private preview first then public beta subject to independent gates | No Campaign/Membership runtime, billing, sponsored allocation, merchandise commerce, stock quantities or payment. R1 eligibility is brand approval, a published listing that is not in review, and pilot participation, not paid entitlement. L1/L2 as applicable, relevant gates in §10. |
| R2 Marketing Pilot | FEAT-18, FEAT-09 manual free entitlement, FEAT-16 campaign attribution and FEAT-08/14 extension | Add Campaign and Membership; finite reserved inventory, approved campaign versions, contextual rotation, sponsor label, free standard-request allowance, delivery/reconciliation/reporting; free pilot only | No paid collection, automated renewal, auction or guaranteed impressions. Applicable L1/L2 + L3-M and stage gates. |
| R3 Paid Membership Pilot | FEAT-09 paid entitlement, FEAT-19 optional campaign packages and service remedy; FEAT-16 paid cohorts; FEAT-08/14 service governance | Manual billing/verified receipts for platform fees, versioned terms, renewal/cancel/expiry, optional purchased allowances, service remedy records and accounting reconciliation | L4 + applicable L1/L2/L3-M, approved pricing/financial/operating and seller monetization gates. No automated merchant payment, wallet or payouts. |
| R4/R5 | Marketing automation; audience and revenue expansion candidates | Evaluate after evidence and separate scope approval | No committed feature or date. |
| Deferred commerce (no release assigned) | FEAT-05/06/07, internal order/direct transfer/slip/payee/tracking/PSP; FEAT-10 consumer paid pricing; FEAT-12 personalization and FEAT-13 partners later candidates | No speculative controller, schema, jobs, stock/checkout or financial reserve | L3-C + Payment and all relevant gates if revived; consumer monetization separately. FEAT-15 permanently superseded for voluntary seller-default scheme. |

R1 need not wait for R2/R3 or L3-C. Release boundaries are capability controls, not separate services. No consumer paid features, reviews/reorder, newsletter, personalized recommendations, marketplace escrow, own logistics or ad auction in R1–R3. Existing obligations and case access survive pause, expiry or suspension. Campaign capacity is physical advertising inventory, **not** seller/platform financial-exposure admission or protection reserve.

### 1.2 Confirmed architecture pivot decisions

| ID | Confirmed direction | Applied architectural outcome |
|---|---|---|
| AP-D01 | Retain Existing Stack + Modular Monolith + AWS | §§2–3,9; use TDD-D01–20 where unaffected |
| AP-D02 | Common Relational Fields + Typed Category Attributes | §4; catalogue schema + category registry, no EAV-first or four service stacks |
| AP-D03 | Next.js Hybrid Rendering + Authoritative Eligibility | §5; eligible indexable content only |
| AP-D04 | Campaign and Membership modules in modular monolith by release | §§3,6; R2 free, R3 paid |
| AP-D05 | PostgreSQL Transactional Reservation + Fixed Capacity + Contextual Rotation | §6.1; no oversell, independently enforce display |
| AP-D06 | Versioned Package + Typed Entitlement + Manual Billing + Transactional Allowance | §6.2; own fees only, local transaction |
| AP-D07 | First-party Events + PostgreSQL Aggregation in the background worker | §7; R1 baseline before R2 attribution |
| AP-D08 | Extend Authoritative Visibility + Versioned Approval + Explicit Capability Controls | §§4–5,8,10 |
| AP-D09 | Retain/Revise 19 Spikes + 3 Candidate Spikes by Dependency | §13; no completion or new committed TSP IDs |
| AP-D10 | Architecture R1–R3; BRD/TDD 1.2 focus R1; incremental replan | §§12–14; no downstream rewrite now |

## 2. Recommended stack and alternatives

| Layer | Retained/refined baseline | Rationale / outstanding evidence |
|---|---|---|
| Public | Next.js + TypeScript + Tailwind CSS + shadcn/ui; hybrid SSR/SSG/ISR subject to §5 | SEO, relevant discovery, server governance; versions, crawler performance and accessibility untested |
| Brand and operator portals | React + Vite + TypeScript + shadcn/ui, TanStack Query/Table, React Hook Form, Zod; local state by default | Retain existing components/contracts; no unrestricted CMS admin for brand users |
| Business | ASP.NET Core/.NET 11 STS, EF Core/Npgsql, ASP.NET Core Identity; command/query separation and vertical slices; selective DDD | Founder-selected runtime; compatibility, licenses, patch/upgrade plan pending TSP-01; no claim all libraries supported |
| Content | ~~Payload CMS with separate PostgreSQL DB~~ Changed 2026-12-30: typed blocks and theme tokens as versioned JSONB in the `content` schema, written and checked only by .NET | One runtime, database, key and copy of the rules less ([R1-FS08](specs/slice-r1-fs08.md)). Editorial tooling for R1-FS14 must be built in the admin portal or chosen again there |
| Persistence | PostgreSQL single managed instance per environment initially; one Business DB, module schemas and DbContexts (the CMS DB was dropped on 2026-12-30) | Lower overhead, shared failure/resource domain; DB roles, connection budget, restore drill |
| Jobs and search | Own PostgreSQL worker with a transactional outbox (TDD-D12, changed 2026-12-28); indexed normalized fields, pg_trgm and Search interface | No external broker, Redis or search cluster until evidence warrants |
| Storage/delivery | AWS ECS Fargate, RDS PostgreSQL, S3, CloudFront; managed monitoring, GitHub Actions, Docker, stage profiles | Region/quote/network/license/operational assessment and cost approval before provision |
| API | Versioned REST/OpenAPI generated TS client; RFC 9457 Problem Details, safe field errors, idempotency for relevant mutations | CI contract and consumer checks; no browser DB credentials |
| Operations | OpenTelemetry, structured redacted logs, email adapter, durable portal notices, polling/refetch | No realtime service or analytics warehouse |

Alternative comparisons: retain modular monolith vs services (latter add network, deployment and distributed consistency cost; no proven scale/isolation requirement); typed category profiles vs free-form JSON/EAV (latter weaken filter/validation and reporting; use constrained extensions only if justified); PostgreSQL finite inventory vs external ad server/auction (no bidding or high-scale requirement); own basic first-party analytics vs third-party cross-site tracking (avoid extra privacy and unverifiable conversions); manual billing vs subscription PSP (no recurring demand evidence, defer automation). A general-purpose custom CMS, all-TypeScript rewrite, Kubernetes and four separate category apps increase transition work with no demonstrated benefit. Managed AWS is confirmed direction, not approved infrastructure sizing.

## 3. System context and domain ownership

```mermaid
flowchart TD
  U[Consumer] --> W[Next.js public and BFF]
  B[Brand owner and staff] --> P[React brand portal]
  O[Operator] --> A[React admin]
  W --> API[.NET Business API]
  P --> API
  A --> API
  API --> DB[(Business PostgreSQL)]
  API --> S[S3 public media and private evidence]
  J[.NET background worker] --> DB
  J -->|deletes private files| S
  J --> N[Email adapter]
  U -. verified outbound link .-> X[Brand external sales channel]
```

The dashed line is navigation, not purchase tracking or integration. No seller monetary funds move into the platform. R3 own service-fee collection occurs externally/manually using reviewed business procedures; records are not an automated money movement service. No merchandise payment adapter, settlement or checkout in deployed R1–R3. API and worker share code and module contracts; CloudFront routes cache-safe public resources; portals use same-origin authenticated routing. Brand images stay in our own private storage, and storefront content holds only their IDs.

| Module / logical capability | Disposition | Owner and responsibilities | Stage / trace |
|---|---|---|---|
| Identity | Retain | Users, sessions, MFA, auth; seller scope via Seller contracts | R1 all surfaces |
| Seller (Brand) | Extend | Invitations, owner/staff membership, business details with optional documents, external channels that owners add and operators can review (changed 2026-12-31), agreement and brand approval, suspension/termination | R1 FEAT-01/14; R2/R3 checks; payee deferred |
| Catalogue | Revise | Product, category profile, variant/price, availability, required compliance evidence, immutable published listing versions and their reviews, product suspension and recall facts | R1 FEAT-03/04/14 |
| Content Integration | Extend | Authorized publish intent, approved version reference, reconciliation; owns content, theme and blocks as versioned JSONB (changed 2026-12-30) | R1 FEAT-02/17 |
| Discovery | Extend | Query/read model, search, eligible facets, contextual related products, new releases, SEO projections | R1 FEAT-04/17 |
| Engagement (logical within existing discovery/consumer capabilities) | Extend | Favorites, Follow, Following Feed, authenticated personal reads, no own service | R1 FEAT-11 |
| Dispute | Extend | Guest/registered complaint including non-order, private evidence, messages/internal notes, decisions, independent remedy status, appeals and service complaint coordination | R1–R3 FEAT-08/14; SR-TD03 |
| Reporting | Extend | First-party usage events, durable business facts, aggregate metrics, regulatory exports; campaign attribution then paid cohorts | R1–R3 FEAT-16 |
| Notification / Audit | Retain/extend | Durable notices, delivery status, restricted append-only audit and support trace | R1–R3 |
| Campaign | New module | Campaign version/content approval, placement inventory, reservations, rotation eligibility, delivery facts, cancellation/stop, campaign remedy request | R2 FEAT-18; R3 FEAT-19 |
| Membership / Usage | Revise and stage | Versioned membership and optional package, typed capability grants and allowance ledger; manual billing and own service remedy records R3 | R2/R3 FEAT-09/19 |
| Unified Action Queue | Retain | Read projection only across owner workflows, no independent authority | R1–R3 |
| Inventory (merchandise), Ordering, Payment Verification, Fulfillment, Settlement | Defer | Historical ownership retained if later revived after new approval; no schemas/jobs created | FEAT-05/06/07 |
| Coffee Intelligence / partner/consumer paid | Defer | Future candidates only | FEAT-10/12/13 |
| Compensation/reserve | Superseded | No seller-default scheme, payout or protection reserve | FEAT-15 |

Module write ownership is exclusive; shared DB does not permit foreign DbContext writes. Use in-process module contracts for synchronous invariants and transactional outbox for durable side effects. Shared transaction is permitted for the R2 reservation/allowance invariant through orchestration and participating owning contexts, not generic cross-module repositories. No distributed transaction, because content is in the business database. Cross-module queries use defined read contracts/projections. Row/domain constraints and server authorization derive SellerId from verified membership, including jobs, media and exports; preserve historic SellerId as technical tenant key even when UI says Brand.

### 3.1 Storefront content without a CMS (decided 2026-12-30)

The project developer decided this with the Founder's agreement. It replaces the Payload part of AP-D01, ADR-02, ADR-10 and TDD-D04, D05 and D09. The result of [TSP-02](https://github.com/avalist/origin/blob/635d9f240d925c3f7f479dd8f41c18f72c2ea7bb/docs/specs/issue-90.md) stays valid as evidence about Payload, but nothing uses it now.

- **Why.** R1 only needs brands to edit predefined blocks. Access, rules, references, versions and publishing were already in .NET. Payload stored JSON, and its admin, sign-in, media and publishing were off. It cost a runtime, a database, a key that opens every brand's drafts, a second copy of the rules, and up to 10 seconds of waiting inside a save.
- **What.** The Content module stores each version as JSONB in its own schema. Content, version and audit record are committed together. The exact version reference of SR-TD02 stays the contract.
- **Alternatives.** Keep Payload: ready-made editorial screens later, but they need an operator sign-in bridge that is not proven. Store blocks in relational tables: more schema work for every block type, and nothing queries inside a block.
- **What we give up.** Payload's editor, rich text and media tools. R1-FS14 must plan its own screens for articles and collections, or choose a CMS for editorial content only. That choice needs its own decision.
- **Look again** if R1-FS14 needs rich editorial workflows, or if many people outside the platform team must edit pages freely.

## 4. Multi-category catalogue and versioned approvals

**Proposed logical data model; no physical DDL commitment.** Common relational product fields: stable product ID, SellerId, category ID, slug/title, description/reference, lifecycle, approval/publish version, media, availability, variants; variant weight/format/price in integer minor currency units, no stock quantity. Maintain centralized taxonomy and per-category typed attributes with validation; Coffee origin/process/roast/taste, Tea type/origin/process, Matcha origin/grade/use, Craft Chocolate cacao origin/percentage/type are illustrative attributes only (exact taxonomy, units, permitted labeling and required fields pending). Common attributes remain indexed; typed category tables/records or typed constrained JSON with validated indexed projections are candidate implementations; do not force coffee attributes onto other categories. No unconstrained seller-defined filter schema. Validate Thai/English names, synonyms, normalization, category-aware filters and price/availability semantics; category schema version and mappings protect existing records. Preserve coffee taste groups where applicable; cross-category taste grouping pending business rules. Category changes that affect compliance create new listing review; migrate only with evidence and explicit approval.

| Approval | Owner / version | Eligibility and invalidation |
|---|---|---|
| Brand | Seller: reviewed profile, optional documents, content rights confirmation, agreement version and decision (changed 2026-12-31) | Decision recorded with scope, actor/reason; badge describes a review of the brand's own information, not proof of identity or a safety guarantee. Denial, suspension or withdrawal of the approval suppresses relevant content/capabilities. |
| Product listing | Catalogue: exact listing revision incl. required category/claim/media references | Separate from brand approval. **Changed 2026-12-31:** an approved brand publishes an exact version without an operator, and only the latest version counts. The brand's first listing, a listing after an open or failed review, and any that an operator selects are reviewed. They are hidden until they pass, and no earlier version takes their place ([R1-FS07 §3](specs/slice-r1-fs07.md), synthetic data only). Elsewhere in this document, read "approved listing" and "approved version" of a listing as this version. Ordinary listings may constitute advertising; applicable checks at L1/L2. |
| Campaign | Campaign: exact creative/claim/target listing/brand/placement/window version reference | Separate approval in R2; material change re-review, no reservation/activation on unauthorized version. Valid current listing/brand and relevant marketing permission at serving time. |

Independent dimensions: identity/verification, agreement, compliance approval (version and expiry), business suspension, publish state, product availability, membership entitlement (R2/R3), campaign lifecycle. Do not overload a single Approved or Active flag; reinstating brand never implicitly reinstates an independently suspended listing. Public eligibility is derived by capability from all relevant current states; publishing alone never grants eligibility. Operator records reason, evidence, actor, timestamp, affected version, notice/appeal outcome. Store case evidence privately, not inside public CMS fields. Category legal matrix (VAL-54/59) and material-edit policy open.

## 5. SEO, public delivery and authoritative eligibility

Content is the growth channel. Prefer stable category/brand/product routes, Thai-first canonical titles and URLs, share/OG metadata, indexable eligible SSR, structured data reflecting actually visible facts, sitemap split by category/resource as needed, controlled slug redirects, and editorial internal links. No fake rating, offer, purchase availability or sales metadata. Avoid indexing arbitrary faceted query permutations, private drafts, admin or personal feeds; use canonical/noindex as applicable, not robots.txt as access control. Exact URL and structured-data policy pending. Server must check current authorization even for crawler paths and verified outbound redirects; no open redirect, user-controlled scheme, or hidden payable instructions.

| Surface | Recommended strategy and check |
|---|---|
| Non-governed editorial shell | CDN/SSG/ISR only truly safe content; governed references hydrated by authoritative SSR/read path, never embedded stale payload |
| Homepage, category, search, collection, related products, new releases | Dynamic eligible candidate selection before facets/counts/pagination and rendering; cache safe static assets only until TSP-04/SEO evidence |
| Brand/product detail, metadata/OG, sitemap/redirect, external link action | Server current eligibility and exact approved version at response; remove revoked content, canonical old slug redirects only to eligible target. Fail closed (e.g. 404/410 or unavailable according to approved policy) if authority unreachable |
| Sponsored placement | R2 eligible rotation, approved creative, current time/entitlement/reservation; clearly sponsored; no sponsored cache bypass |
| Favorite/Follow/Following Feed | Private authenticated reads and filtered eligible entries; stale reference may remain privately manageable but cannot reveal suppressed content; no shared cache |
| Public media | Allowlisted published approved assets; private evidence never public. Revocable assets need guarded route/invalidation or short-lived delivery; legal take-down includes asset URL policy, not just HTML |

.NET owns current publication eligibility and the content, including the version anchor (changed 2026-12-30, §3.1). SR-TD02: use exact **published version reference**. Recorded versions cannot be changed, so the snapshot fallback is not needed. No fetching mutable latest content after approval. Versioned publish intent + outbox, worker check of the exact version's brand and hash, conditional ack of matching current version, bounded retries/reconciliation; old event must never revive suppressed or newer content. .NET does not consider publish complete until matching ack. Preview private/noindex, tenant-scoped; sanitization and typed blocks. A suspended state becomes authoritative immediately on commit; invalidation is acceleration rather than correctness. Every public path (including API, ads, CDN origin, search/facet, sitemap/metadata, feeds, outbound and governed assets) must not leak when authority is unavailable; if proof fails, reduce caching/serve dynamic or disable affected path. External crawler copies cannot be revoked instantly; remove own delivery and request removal as applicable, record evidence. Propagation targets/asset strategy pending, no SLA claim.

## 6. Marketing domain design (R2–R3 only)

### 6.1 Campaign reservation and contextual rotation

**Changed 2027-01-01:** the first version reserves nothing and has no limited inventory or membership allowance. Approved campaigns of the same place and day share it by random turns, a brand first and then one of its campaigns. CSP-CAM is not needed until places are limited ([Release 2 handoff](plans/release-2.md)). The text below remains the direction for later.

Campaign types proposed by Product: product launch, featured product, brand spotlight, seasonal collection; durations 7 / 7–14 days illustrative, not configured commercial terms. Seller prepares draft and submits; operator approves/corrects/rejects; reserve/schedule upon approval and current eligibility; active only in permitted interval; completed/cancelled/paused/stopped exceptions. Approval and reservation are distinct: approved content with no capacity remains unscheduled, no promise of placement. Exact workflow, cancellation, fairness and reschedule terms in BRD R2.

Inventory concept: fixed capacity units per placement × category/context × bounded time bucket (UTC interval, business calendar Asia/Bangkok; granularity, window semantics and capacities pending). Reserve all overlapping units atomically with approved campaign version and required allowance disposition. Shared capacity across categories/placements is represented as a common constrained pool where applicable; rotation does not create extra capacity. Use PostgreSQL row locking/constraints or serializable transaction with bounded retry (spike verifies exact choice), stable order of pool/bucket locks, nonnegative capacity and uniqueness/interval constraints as applicable. Concurrent last-slot requests: one succeeds, other receives truthful no-capacity outcome, no allowance consumption; duplicate command key returns same result. Partial multi-bucket reservation rolls back. No overbooking, no distributed locks, no paid ranking effect.

At request time enforce L3-M capability, approved versions/brand/listing, active membership grant, valid confirmed reservation and interval [start,end). Jobs can advance schedules and release expired/cancelled allocations idempotently; they are **not** authority for time/expiry. Contextual rotation of eligible reserved campaigns by placement/category, simple fair rotation within eligible set; precise allocation and tie-breaking policy pending. Separate organic ranking and sponsored slot; label on all sponsored surfaces, no hidden boost. Record rendered/delivered assignment with campaign/version/placement/attribution window; an eligible response alone is not a valid impression. Do not claim impressions, sales or conversion guaranteed. If eligibility lost, stop serving immediately; record actual cause, notice and remedy evaluation; no automatic restore upon reactivation unless current rights, approval and inventory still valid. If implementation unsafe, reduce to fewer fixed slots with the same transactional acceptance and labels, or pause campaign activation.

### 6.2 Membership, allowance and own service billing

One Brand Membership package with optional campaign package. Versioned package/benefit/terms records and price in minor units, effective period, SellerId, grant origin (free pilot/paid membership/optional service package/approved affected remedy). No hardcoded prices or automatic conversion; THB 390/590/790 and optional 290–590 are pricing experiments only. R2 operator grants free manual entitlement under reviewed pilot terms and approved budget; no invoice/charge. R3 manual billing record for platform's own fees only: approved offer and versioned terms, external payment evidence/reference, authorized operator confirmation and reconciliation, invoice/tax document reference, grant/renewal/cancellation tracking, partial/full service refund evidence where applicable. No automated charging, card storage, merchandise custody, seller payout or credit wallet. Billing status and entitlement status independent; payment alone not activation.

Typed capabilities (e.g. managed storefront/new listing/standard campaign request/advanced reports) evaluated by release and actual grant validity, not string feature flags from client. R1 limited to invitation/approval and pilot terms; do not accidentally require a future membership to browse/publish. R2/R3 grants carry start/end and approved period; one standard campaign request per month subject to capacity and approval, no carryover of unused allowance except approved affected entitlement. Optional package R3 adds defined service allowance, not organic ranking. Distinguish request authorization/hold, approved reservation and consumed allowance. Proposed invariant: log submitted request/hold and eligible allowance, consume only upon successful reservation; release on rejection/no-capacity under reviewed terms; remedy adjustment as separate compensating ledger entry, no silent mutation; exact hold/release/count timing and timezone remain BRD/VAL-38/39/61/65 open. No free duplicate reservation or negative balance.

**Local atomicity:** orchestrator invokes Campaign and Membership owning contracts using same PostgreSQL business transaction; acquire entitlement and inventory rows in consistent order, recheck version, time, available units and idempotency; reserve and apply allowance ledger entries, audit and outbox together or roll all back. Each context writes own rows. No cross-database transaction or async consumption race. Retry/idempotency, reconciliation and crash recovery tests before campaign activation. If shared transaction feasibility fails, redesign within same business DB/ownership boundary and re-review; do not use eventually consistent best-effort credits or operator override to oversell.

At request time expiry is checked from current time and authoritative term; scheduled job updates projections/notices but does not authorize rights. Expired/ineligible member retains limited lawful public profile; disable campaign, custom storefront, advanced analytics and new listings; hide unconfirmed/stale active listings and disable their outbound links. Freshness, retained listing/profile rights and reactivation rules pending VAL-64; fail closed for unconfirmed listings. Suspension overrides entitlement and does not extinguish complaint access or existing rights. No permanent free plan. R3 paid renewals voluntary and explicit; no automatic charge.

### 6.3 Service remedy vs seller remedy

When platform cannot deliver approved marketing service, record cause, affected reservation/service entitlement/terms, decision, reschedule or appropriate refund according to agreement and law (PD-23/24), actor, evidence and notice. Campaign owns delivery/cancellation facts, Membership owns service entitlement/billing adjustments; Dispute owns service complaint and case decision with resource-owner acknowledgement. Reschedule must preserve capacity invariant, release old booking and reserve alternate without double charge/consumption under reviewed policy. Own service refund is manually authorized and recorded, not automatic payment job. Seller merchandise remedies remain seller responsibility and separate from platform service liability. No seller-default scheme, platform THB 1,000 cap, exposure counters or reserve. Financial risk includes normal operating contingency and actual platform service obligations; no protection reserve redesign. VAL-65 and remedy/tax/terms validation required before applicable paid activity; free campaign failure also needs documented reschedule/remedy policy before R2.

## 7. Marketing analytics and acquisition evidence

First-party event ingestion and PostgreSQL aggregates in Reporting-owned schema. Contract/version, purpose, approved identifiers, event time/ingestion time, brand/product/placement context where relevant, source (organic/sponsored/seller referral), deduplication key, measurement version. Committed business facts (favorite/follow, published state, enforcement, campaign delivery and billing) use authoritative server events/outbox. Client views/impressions are validated best-effort only, with bot/self-traffic exclusion, rate limit, privacy-safe attribution and dedup; no inferred purchase. Verified outbound redirect records valid click intent, not completed sale. Do not require analytics success for lawful complaint/access; fail safely with observability and explicit missing-data flag.

| Stage | Measurement | Evidence / limits |
|---|---|---|
| R1 | Eligible product/brand views, referral/source, cross-brand discovery, favorites/follows, outbound clicks, new release/return engagement, cohort activation and governance facts | Establish event contract and privacy basis before real traffic; raw events restricted; own-brand aggregates only; no cross-site trackers or fake GMV |
| R2 | Campaign valid impressions, outbound intent, contextual placement/version, source separation and delivery/failure; distinct organic and sponsored | Include definitions, denominator, reporting window and coverage; event response vs observed valid impression separate; compare baseline descriptively, no causal incrementality/ROAS |
| R3 | Paid trial/renewal/cancellation cohorts, actual service revenue and delivery costs from verified records, contribution | No extrapolation of sales; don't double count one-off packages as recurring fees; reconcile manual billing with accounting |

North Star Monthly Qualified Consumer–Brand Engagements = distinct qualifying consumer–brand pairs per approved monthly window, qualifying event types reported separately (not sum of duplicates). Anonymous/registered dedup, bot exclusion, qualifying thresholds, attribution windows, data minimization, lawful basis, consent as applicable, retention, deletion/recompute and small cohort suppression pending VAL-06/51/62. Do not use fingerprinting or expose raw follower lists. Report seller own aggregate only; operator restricted overall/governance; complaint disclosures only lawful minimum. Use scheduled rollups in the background worker, which still needs a scheduler, idempotent watermark/recompute/backfill, late event and duplicate rules, completeness/reconciliation counts and reporting freshness. Cohort publication and operational costs tracked by release. R1 event contract foundation must precede instrumented features and public launch; dashboards depend on actual facts, not vice versa. This separates TF-16 event contract/aggregation from US-047–049 consumption without cycle. Advanced analytics, third-party ad tracking, warehouse and automated attribution models deferred.

## 8. Governance, privacy, security and reliability

Retain broad complaint types including non-order external transaction, safety, quality, misleading ads, seller conduct and own service complaint. Guest verifies email and uses case-scoped time-limited secure access; registered access via session. Operator coordinates private evidence/messages; split Internal Notes from disclosure; optional brand/product/campaign/service reference, no internal order required. D30 three business days review after evidence complete, seller remedy in three business days as applicable; statutory shorter deadlines and urgent take-down prevail, calendar/evidence/completeness/appeal routing still open. Complaint status independent of remedy status (Closed + Unfulfilled valid after documented escalation, never implies refund). Record actual seller refund/replacement proof and recourse; not platform guarantee. Dispute owns appeal case and decision; Seller, Catalogue or Campaign owns enforcement state, applies decision via explicit command with version/reason and acknowledgement; no automatic lift of independent restriction. Urgent suspension authorized, evidence and notice/audit; investigator cannot hide failed execution or bypass approval. Recall uses existing modules, deactivates affected listing/campaign, preserves evidence and links, coordinates seller/authority/notice and lawful notification of identifiable users only; no claim of knowing all external purchasers.

ASP.NET Core Identity central authority; secure HttpOnly host-only cookies, same-origin BFF/API routing, CSRF, rate limits, server tenant derivation, key persistence/revocation. Mandatory MFA Operator, Brand Owner and any staff with sensitive capability (private evidence, enforcement, or R2/R3 privileged grant/billing/approval access as applicable); authorization tested on every affected command and read, no UI-only or recovery bypass. Restricted worker, least privilege DB/S3 roles, private evidence vs public media separated, size/type/quarantine/scan policy, delivery of private evidence through the API after an access check on every request (R1-FS05, 2026-12-29, instead of short-lived links) and revocation/retention controls. R1-FS05 proves this locally with SeaweedFS and synthetic files; scanning, AWS permissions, encryption and retention remain open (TSP-17, TVAL-15). Public approved media appropriate for CDN only; no private evidence in analytics, public CMS, logs or exports. Audit versioned approvals, agreements, evidence access, restriction, campaign reservation/allowance/billing/remedy actions and operational gates, actor/reason/time/correlation; business changes and durable audit/outbox atomic where applicable. Privacy notice and legal basis before real collection; legal hold/retention, subject rights, vendor/transfer and incident procedure pending.

Unified Action Queue projects verification/listing/case/appeal urgent/overdue, notification failures, R2 campaign review/capacity conflicts, R3 service billing/remedy exceptions; each action routes to owner and authorizes again. No separate Risk or Compensation or workflow service. Operator handles manual review and workload; notification module versioned templates, email adapter, durable retries and visible failure, no private evidence payload; portal polling/refetch.

## 9. Delivery, AWS and cost feasibility

AWS managed services retained, stage-based profiles SR-TD04. Local synthetic Docker/PG development, Staging isolated synthetic validation, Production provision only after approved stage profile and cost; Private Preview with approved real brand onboarding before public beta if relevant gates, public traffic only after L1. Fargate service roles for public storefront, business API, worker; static portal builds delivery as appropriate behind same-origin routing; private origins, least privilege, TLS, WAF/rate controls as cost/risk reviewed, managed secrets, S3 private/public separation, RDS isolated network. No extra broker/search/warehouse. Separate DB backups/migration ownership; independent task deployment but compatible version contracts. Monorepo retain apps/storefront, roaster-portal (name may remain technically), system-admin; packages/api-client, ui, account, storefront-view; backend business API/worker/Modules/BuildingBlocks/Tests, infrastructure and docs. Rename Commerce namespace only as explicit migration choice, not required for pivot. No code scaffold in this task.

GitHub Actions Docker, lockfiles, path-based CI plus dependency-triggered checks, manual production approval, expand/contract schema changes with staged rollback/forward recovery. Risk-based xUnit, Testcontainers real PG, Vitest and Playwright; architecture dependency tests, tenant and generated contract checks, vulnerability/license/secret scans, negative authorization and accessibility flows. OTel structured redacted logs/correlation and managed alerts for latency/errors, job backlog, outbox/CMS divergence, denied visibility, media leakage, complaint SLA, capacity vs booked, duplicate/missing events, report freshness, grant expiry and manual billing/remedy reconciliation as stages activate. Managed automated backup/PITR, isolated restore including both databases, S3 object/version and identity key consistency, paused booking and reconciliation before reopening. Preliminary RPO 1h/RTO 4h retained TDD-D20, targets to validate, not commitment.

| Cost/feasibility driver | Known / unknown | Evidence and lower-cost fallback |
|---|---|---|
| Runtime libs .NET 11/Payload/Next | Direction only; versions, support, licenses untested | TSP-01/02/07; owner reviews version plan/licenses; no unapproved stack substitution |
| AWS fixed minimum per stage | No quote; Fargate task CPU/RAM/minimum count, RDS class/storage/PITR/IO, NAT/ALB/network, CloudFront/S3 requests/egress, secrets, backups/log ingestion, domain/email | TSP-11/12/18: quote per profile and utilization, right-size/isolate stages; approval before any provision |
| Audience, SEO & media | 12 invited brands / 4 categories proposed; >100 published products target only; 3,000 monthly visitors proposed, crawler bursts, cache ratios, images and query mixes unknown | TSP-06/18 + CSP-SEO; representative workload budgets, limit image variants and cap costly search, not weaken visibility |
| Analytics | Qualified events/user, bot rate, event size × retention, indexes, aggregation/job contention and exports unknown | TSP-09/11/18; sample/minimize dimensions and shorten reviewed retention; no invented traffic |
| Campaign allocation | Placement/time/category capacity, concurrent requests, rotation throughput and manual review time unknown | CSP-CAM/ENT; fewer placements/slots and manual review without bypassing constraints |
| Onboarding/compliance, complaints, billing | 12 cohort target only; evidence review/appeals, support, accounting, service recovery and founder time uncertain | TSP-19; legal/accounting/food checklist, measured operating time and caps, pause if unable |
| Email/media/security | Provider not selected; delivery, bounce, scanning, egress, privacy/retention and license costs pending | TSP-10/15/16; smaller accepted formats/approved manual fallback |
| Business economics | Free pilot cash/time cap, WTP, actual variable/fixed cost, paid churn unknown; prior THB 2k–5k/month infra assumption historical, not quote | cp-pm quote and estimate by stage; separate development cost, cash burn, founder economic cost, acquisition, contingency and tax; no duplicated cost allocation |

## 10. Legal and launch gates (all pending)

Architecture operationalizes policy, not legal advice or classification. No new legal research in this revision. Written professional review and evidence per activity, including ETDA/consumer/food advertising/IP/privacy/tax applicability, required registrations, agreements/checklists, notices and expiry/invalidation. No blanket food serial number requirement; apply reviewed category-specific evidence. No assertion that marketing platform is exempt. Retain historical L3 umbrella and split as PD-21:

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

Capability control proposal: default-deny explicit stage approval records govern real onboarding, public publish/analytics, campaign booking/serving, paid fee collection/activation; applicable policy versions and current restrictions checked at API/worker/public boundary, not client toggles. Internal synthetic testing remains separate. Incident pause blocks new unsafe obligations/visibility and preserves complaint/appeal and existing remedies. Reopen only after documented authority and resource-owner checks. No gate, budget, validation or launch is passed by this draft.

## 11. Pilot evaluation and acceptance

Outcome-based free pilot (~12 brands across 4 categories), review every 30 days; founder approves cash/time cap, maximum evaluation period, thresholds, stop-loss and operational coverage before actual pilot. Graduate/iterate/pause by decision; no automatic paid conversion or permanent free grant. R1 targets from PRODUCT hypotheses: ≥10 active brands, ≥100 listings, ≥3,000 monthly visitors, ≥20% 30-day return, ≥25% cross-brand discovery, ≥300 valid outbound clicks; R2 ≥8 campaign testers and ≥70% active brands with ≥10 outbound clicks/month; R3 ≥5 actual paid, ≥70% eligible renewal after 3 months, positive contribution; zero unmanaged critical incidents across stages. All proposed, not acceptance thresholds or forecasts. Measure cohort/denominators, coverage, cost and time; 5 paying brands is demand signal not break-even. Price tests 390/590/790 and 290–590 optional service not approved offers. Formula positive contribution = net membership revenue less attributable variable expense; break-even only if positive and fixed costs known.

Software acceptance distinct from outcomes: R1 guest discovery, four categories, versioned brand/listing checks, SEO and all eligibility paths fail closed, favorites/follow/feed, verified outbound, broad complaint/urgent/appeal, analytics/privacy and deploy/restore; R2 versioned campaign review, simultaneous last capacity booking, rollback/idempotency and expiration despite job outage, labeled contextual rotation, fairness, accurate reporting and affected entitlement; R3 authorized manual fee receipts, duplicate/payment mismatch handling, voluntary renewal, expiry, limited profile, own service remedy and reconciliation. All stage acceptance evidence required before respective gates, not claimed tested.


## 12. Downstream impact — incremental rebaseline, not execution authorization

BRD/TDD 1.1 remain pinned to 0.5 concepts (SR-TD01). Product 0.7 and Architecture 0.6 must be reviewed and explicitly approved before rebaseline. BRD/TDD 1.2 should detail R1 only; reserve R2/R3 shared boundaries without speculative schemas or implementation plans. R2/R3 detailed design after pilot evidence and before their specs. Existing variance register SV-01–08 remains historical; do not reuse its former R2 commerce assumptions. New scope changes: multi-category and listing review, SEO/share/feed/related/new releases, baseline qualification/attribution, 12-brand cohort, free marketing campaign/entitlement R2 and paid service R3. Maintain trace links, estimate incremental changes and obtain approval before committing schedule/cost. Do not publish issues or alter historical story statuses.

### 12.1 BRD impact (all 25 confirmed directions)

Historical wording copied from BRD 1.1; dispositions are revision proposals derived from PD/AP.

| ID | BRD 1.1 decision | Original trace | Impact for BRD 1.2 / later |
| --- | --- | --- | --- |
| BRD-D01 | Content, Storefront & Governance only | Scope | Revise R1 Discovery Foundation; R2/R3 marketing only, commerce unassigned |
| BRD-D02 | Guest browse; account for personal features | Foundation/04 | Retain guest and personal account boundary |
| BRD-D03 | Verified sellers self-publish; post-moderation | 01/02 | Revise brand verification and separate listing version approval; retained self-service content within policy |
| BRD-D04 | Taste-first and coffee filters | 04 | Extend category navigation and category-aware taste/filters; related discovery |
| BRD-D05 | Verified external purchase channels and disclaimer | 02/04 | Retain external-only verified links; attribution/privacy |
| BRD-D06 | Operator invitation; seller submits evidence | 01 | Extend 12-brand four-category invitation. Documents are optional (changed 2026-12-31) |
| BRD-D07 | Owner/staff basic delegated rights | Foundation/01 | Retain; sensitive MFA and future marketing capabilities |
| BRD-D08 | Theme, colors, logo, banner, ordered predefined blocks | 02 | Retain theme/block allowlist and governed references |
| BRD-D09 | Product variants weight/grind/price | 03 | Revise variants per category; price semantics pending |
| BRD-D10 | Central taxonomy plus free-text notes | 03/04 | Extend typed category registry and notes |
| BRD-D11 | Four tastes, multiple selection, one primary | 03/04 | Retain coffee-specific model; cross-category classification pending |
| BRD-D12 | Keyword, multi-select, relevance/price/newest | 04 | Extend indexed category filters and qualified discovery |
| BRD-D13 | Favorite coffee and follow roaster only | 11 | Extend from favorites/follow to following feed, new releases; consumer free |
| BRD-D14 | Manual availability; no quantity | 03 | Retain manual availability; no stock |
| BRD-D15 | Operator editorial, featured items and collections | 02/04 | Extend SEO/share/new release/editorial; organic ranking independent |
| BRD-D16 | Guest and registered complaint; guest email verification/tracking | 08 | Retain guest verified complaint access |
| BRD-D17 | Operator-mediated case, evidence, private notes | 08 | Retain; campaign/service reference later |
| BRD-D18 | Proportionate enforcement including urgent suspension | 14 | Extend listing compliance and campaign restrictions by stage |
| BRD-D19 | Portal appeal and reviewed reinstatement | 14 | Retain SR-TD03 appeal ownership and ack |
| BRD-D20 | External transaction complaints, no refund guarantee/execution | 08 | Retain external boundaries; add own service remedy R2/R3 separately |
| BRD-D21 | Platform and own-seller aggregate analytics | 16 | Extend R1 source/qualified metrics, R2 attribution, R3 cohorts |
| BRD-D22 | No follower identities; necessary lawful complaint disclosure only | 08/16 | Retain aggregate privacy; add attribution minimization |
| BRD-D23 | Unified queue, portal and important email notifications | Operations | Extend listing approval queue R1, campaign/entitlement R2, billing R3 |
| BRD-D24 | Five invited roasters private preview, gated public beta | Rollout | Revise cohort approximately 12 across 4; private preview then gated beta |
| BRD-D25 | Outcome-based KPI separate from software acceptance | Evaluation | Revise KPI hypotheses by release/cohort; 30-day review and budget pending |

### 12.2 All 50 historical user stories

Original story IDs, titles, slice/wave and direct dependencies are preserved below for comparison; these are historical, not the recalculated graph. Retain means no new business direction, not approval or unchanged acceptance word-for-word.

| Historical story | Old slice / wave | Old dependencies | Impact | Existing blocker refs |
| --- | --- | --- | --- | --- |
| US-001 — Consumer Registration & Email Verification | R1-S20 / W11 | TF-06, TF-13, TF-05 | Retain — Retain identity/security flow | BRD-VAL-01/05/06 |
| US-002 — Consumer Sign-in & Sign-out | R1-S20 / W12 | US-001 | Retain — Retain identity/security flow | BRD-VAL-01 |
| US-003 — Account Recovery | R1-S20 / W11 | TF-06, TF-13, TF-05 | Retain — Retain identity/security flow | BRD-VAL-01/06; TVAL-04 |
| US-004 — Operator Secure Access & MFA | R1-S04 / W8 | TF-06, TF-05, TF-14 | Retain — Retain identity/security flow | BRD-VAL-01; TVAL-04 |
| US-005 — Roaster Owner Account Activation | R1-S07 / W12 | TF-07, TF-13, US-008 | Extend — Extend brand terminology and evidence scope | BRD-VAL-01/02 |
| US-006 — Roaster Staff Invitation & Delegated Permissions | R1-S08 / W13 | US-005 | Retain — Retain staff delegation; brand scope | BRD-VAL-01; TVAL-04 |
| US-007 — Staff Access Revocation & Sensitive Capability MFA | R1-S08 / W14 | US-006 | Retain — Retain identity/security flow | BRD-VAL-01; TVAL-03/04 |
| US-008 — Operator Invites Roaster | R1-S07 / W11 | US-004, TF-13 | Revise — Revise invite cohort and category | BRD-VAL-01/02/06; VAL-27–29 |
| US-009 — Roaster Submits Business Profile & Verification Evidence | R1-S09 / W13 | US-005, US-008, TF-08, TF-14 | Extend — Extend category/role/premises evidence; no payee | BRD-VAL-02/05; VAL-06/49/52 |
| US-010 — Roaster Accepts Versioned Seller Agreement | R1-S09 / W13 | US-005, TF-14 | Extend — Extend agreement to listing/marketing rights as applicable | BRD-VAL-01/02; TVAL-23; VAL-52 |
| US-011 — Operator Reviews & Approves Roaster | R1-S10 / W14 | US-009, US-010, TF-14, US-004 | Revise — Revise brand approval independent of listing/campaign | BRD-VAL-02; TVAL-19/23 |
| US-012 — Roaster Corrects Rejected Verification Information | R1-S10 / W15 | US-011 | Extend — Extend evidence version correction | BRD-VAL-02/05 |
| US-013 — Verified Seller Profile & Verification Badge | R1-S10 / W15 | US-011 | Extend — Extend badge scope and category-specific verification | BRD-VAL-02/05; TVAL-19/23 |
| US-014 — External Purchase Channel Verification | R1-S10 / W14 | US-009, US-004 | Extend — Extend safe link and source attribution | BRD-VAL-02; TVAL-19/23 |
| US-015 — Operator Manages Coffee Taxonomy | R1-S11 / W9 | US-004 | Revise — Revise category taxonomy / typed attrs | BRD-VAL-03; TVAL-21 |
| US-016 — Roaster Creates & Edits Coffee Product | R1-S11 / W15 | US-011, US-015, TF-08 | Revise — Revise common product and typed profile | BRD-VAL-03/05; TVAL-21 |
| US-017 — Roaster Manages Product Variants & Prices | R1-S12 / W16 | US-016 | Revise — Revise category-aware variant data | BRD-VAL-03; TVAL-21 |
| US-018 — Roaster Classifies Coffee Taste Profile | R1-S11 / W16 | US-016 | Revise — Revise category taste model; coffee group retained | BRD-VAL-03; TVAL-21 |
| US-019 — Roaster Manages Product Availability | R1-S12 / W16 | US-016 | Retain — Retain manual availability; separate compliance | BRD-VAL-03; TVAL-21 |
| US-020 — Roaster Publishes & Unpublishes Product | R1-S16 / W19 | US-017, US-018, US-019, TF-12, US-032, US-033 | Revise — Revise exact listing approval before publish; add review flow | BRD-VAL-03/06; TVAL-05/21 |
| US-021 — Roaster Customizes Storefront Theme | R1-S13 / W15 | US-011, TF-05, TF-11 | Retain — Retain theme; later expiry disables custom theme | BRD-VAL-03; TVAL-02/21 |
| US-022 — Roaster Manages Storefront Content Blocks | R1-S13 / W16 | US-021 | Extend — Extend governed multi-category references | BRD-VAL-03; TVAL-02/21 |
| US-023 — Roaster Previews & Publishes Storefront | R1-S17 / W19 | US-022, TF-12, US-032, US-034 | Extend — Extend versioned eligibility and SEO preview rules | BRD-VAL-03/06; TVAL-02/05/09 |
| US-024 — Consumer Views Public Roaster Storefront | R1-S17 / W20 | US-023, US-013 | Extend — Extend public brand SSR/SEO and share | BRD-VAL-02/03/06; TVAL-05 |
| US-025 — Operator Publishes Editorial Articles | R1-S19 / W19 | US-004, TF-11, TF-12, US-034 | Extend — Extend SEO/canonical editorial and eligible references | BRD-VAL-03/06; TVAL-02/05 |
| US-026 — Operator Manages Featured Coffee, Roasters & Collections | R1-S19 / W21 | US-020, US-024, US-025 | Extend — Extend multi-category editorial; distinguish paid vs organic later | BRD-VAL-03/06; TVAL-05 |
| US-027 — Consumer Discovers Coffee by Taste | R1-S18 / W21 | US-020, TF-15 | Revise — Revise category/taste discovery, related and new releases | BRD-VAL-03/06; TVAL-07 |
| US-028 — Consumer Searches & Filters Coffee | R1-S18 / W22 | US-027 | Revise — Revise category-aware filters/facets/indexes | BRD-VAL-03/06; TVAL-07/21 |
| US-029 — Consumer Views Coffee Product Details | R1-S16 / W20 | US-020 | Extend — Extend approved version, metadata, canonical, related/share | BRD-VAL-03/06; TVAL-05/21 |
| US-030 — Consumer Visits Verified External Purchase Channel | R1-S16 / W21 | US-029, US-014, TSP-09 | Extend — Extend verified outbound event early and redirect safety | BRD-VAL-02/03/05; TVAL-10/19/23 |
| US-031 — Consumer Discovers Roasters & Editorial Collections | R1-S19 / W22 | US-024, US-026 | Extend — Extend category landing/SEO and collections | BRD-VAL-03/06; TVAL-05 |
| US-032 — Operator Suspends or Terminates Seller | R1-S14 / W18 | US-011, TF-12, TF-14, TF-13 | Extend — Extend resource restrictions, no membership bypass | BRD-VAL-04/05; TVAL-19/20/23 |
| US-033 — Operator Suspends Product | R1-S14 / W18 | US-016, TF-12, TF-14, TF-13 | Extend — Extend listing/recall, downstream campaign stop R2 | BRD-VAL-04/05; TVAL-19/20/23 |
| US-034 — Operator Suppresses Storefront or Editorial Content | R1-S15 / W18 | US-004, TF-12, TF-14, TF-13 | Extend — Extend SEO/cached metadata/media takedown | BRD-VAL-04/05; TVAL-05/19/23 |
| US-035 — Operator Issues Warning & Records Enforcement History | R1-S15 / W15 | US-011, TF-14, TF-13 | Extend — Extend compliance and notice facts | BRD-VAL-04/05; TVAL-19/20/23 |
| US-036 — Roaster Submits Enforcement Appeal | R1-S24 / W19 | US-032, US-033, US-034, TF-08 | Retain — Retain appeal; brand/product distinct | BRD-VAL-04/05; TVAL-20/23 |
| US-037 — Operator Reviews Appeal & Executes Reinstatement | R1-S24 / W20 | US-036, TF-10 | Retain — Retain Dispute decision/resource ack; independent restrictions | BRD-VAL-04/05/06; TVAL-20/23 |
| US-038 — Guest Submits Complaint & Verifies Email | R1-S22 / W11 | TF-08, TF-13, TF-05 | Retain — Retain guest case; broaden category and safety | BRD-VAL-04/05/06; VAL-49; TVAL-19/20/23 |
| US-039 — Registered Consumer Submits & Tracks Complaint | R1-S22 / W13 | US-002, US-038 | Retain — Retain all complaints; optional external evidence | BRD-VAL-04/05; TVAL-19/20 |
| US-040 — Operator Triages Complaint & Marks Urgency | R1-S22 / W12 | US-038, US-004 | Retain — Retain urgent triage; food claims/safety | BRD-VAL-04; TVAL-20 |
| US-041 — Operator Requests Evidence & Coordinates Seller Response | R1-S23 / W15 | US-040, US-011 | Retain — Retain private evidence and disclosures | BRD-VAL-04/05; TVAL-20/23 |
| US-042 — Operator Records Complaint Decision & Remedy Outcome | R1-S23 / W16 | US-041, TF-14 | Extend — Extend separate seller vs own service remedy later | BRD-VAL-04/05; VAL-53; TVAL-20/23 |
| US-043 — Operator Monitors SLA, Escalates & Closes Complaint | R1-S23 / W19 | US-042, US-032, US-033, US-034 | Retain — Retain SLA, escalation and actual outcome | BRD-VAL-04/06; TVAL-16/20/23 |
| US-044 — Consumer Favorites Coffee | R1-S21 / W21 | US-002, US-029 | Extend — Extend favorites across categories | BRD-VAL-03/05; TVAL-05 |
| US-045 — Consumer Follows Roaster | R1-S21 / W21 | US-002, US-024 | Extend — Extend follow brands | BRD-VAL-05; TVAL-10 |
| US-046 — Consumer Views & Manages Saved Coffee and Roasters | R1-S21 / W22 | US-044, US-045 | Extend — Extend saved items and following feed (new acceptance or separate slice) | BRD-VAL-03/05; TVAL-05 |
| US-047 — Platform Measures Consumer Engagement & External Purchase Intent | R1-S25 / W23 | US-028, US-030, TF-16, US-024 | Revise — Revise early event collection, qualified pair metric and traffic source | BRD-VAL-05/07; TVAL-10/22 |
| US-048 — Roaster Views Own Aggregate Performance Dashboard | R1-S26 / W24 | US-047, US-044, US-045, US-024 | Extend — Extend own-brand aggregate by category/source, no identities | BRD-VAL-05/07; TVAL-10 |
| US-049 — Operator Views Platform & Governance Statistics | R1-S26 / W24 | US-047, US-043, US-037, US-044, US-045, US-035 | Extend — Extend platform cohort and governance metrics | BRD-VAL-05/07; TVAL-10/20/22 |
| US-050 — Operator Manages Unified Action Queue & Notification Failures | R1-S27 / W21 | US-011, US-037, US-043, TF-13, US-012 | Extend — Extend listing compliance queue; R2 campaign, R3 billing projections later | BRD-VAL-04/05/06; TVAL-11/16/20 |

R1 gap candidates (not new committed story IDs): category registry/types and category-specific label/claim/evidence checks, separate listing approval/version review, public SEO routes/canonical/sitemap/redirect/metadata and sharing, new releases and related products, authenticated Following Feed, early event capture/qualified-pair and referral sources. Split stories by independently testable vertical outcome during cp-to-stories/cp-plan-stories rather than inflate an old story; retain ID and link follow-on if scope exceeds old acceptance. R2 campaign creative/approval/reservation/rotation/allowance/reporting and R3 manual billing/entitlement/remedy require new stories only after detailed stage design. No final revised dependency graph claimed here; old graph is not valid automatically.

### 12.3 All 20 technical foundations

| Historical foundation | Old slice / wave | Old dependencies | Disposition | Existing blocker refs |
| --- | --- | --- | --- | --- |
| TF-01 — Monorepo, Project Structure & Engineering Conventions | R1-S01 / W2 | TSP-01 | Retain: existing acceptance + relevant pivot regression | TVAL-01; BRD-VAL-08 |
| TF-02 — Modular Monolith, Vertical Slice & CQRS Foundation | R1-S02 / W5 | TF-01, TF-17 | Retain: existing acceptance + relevant pivot regression | TVAL-01; TDD §3.3 |
| TF-03 — PostgreSQL, EF Core, Module Schema & Migration | R1-S02 / W6 | TF-02 | Retain: existing acceptance + relevant pivot regression | TVAL-01/12/14; BRD-VAL-08 |
| TF-04 — REST API, Problem Details & Generated Client | R1-S03 / W6 | TF-02, TSP-05 | Retain: existing acceptance + relevant pivot regression | TVAL-06 |
| TF-05 — React/Next.js Frontend Foundation & Design System | R1-S03 / W7 | TF-04 | Retain: existing acceptance + relevant pivot regression | TVAL-01/03/05/18; BRD-VAL-06 |
| TF-06 — Identity, Authentication, Session & MFA Foundation | R1-S04 / W7 | TF-03, TF-04, TSP-03, TSP-14 | Retain: existing acceptance + relevant pivot regression | TVAL-03/04; BRD-VAL-01 |
| TF-07 — Seller Tenant Isolation & Resource Authorization | R1-S07 / W8 | TF-06 | Retain: existing acceptance + relevant pivot regression | TVAL-04/19; BRD-VAL-01 |
| TF-08 — Public Media & Private Evidence Storage | R1-S09 / W9 | TF-07, TSP-15 | Extend: public governed assets, category evidence and campaign assets; TSP-15 | TVAL-15; BRD-VAL-05 |
| TF-09 — Hangfire Worker & Background Processing | R1-S06 / W8 | TF-03, TSP-07, TF-06 | Retain: existing acceptance + relevant pivot regression | TVAL-08 |
| TF-10 — Transactional Outbox & Durable Integration | R1-S06 / W9 | TF-09, TSP-08 | Retain: existing acceptance + relevant pivot regression | TVAL-09 |
| TF-11 — Payload CMS Integration & Version Contract | R1-S13 / W10 | TF-07, TF-08, TF-10, TSP-02 | Now without Payload (2026-12-30, §3.1). Extend: approved listing/creative version references and exact CMS snapshot fallback; TSP-02/08 | TVAL-02/09/21 |
| TF-12 — Authoritative Visibility & Cache Enforcement | R1-S14 / W17 | TF-11, TSP-04, US-011, US-016, US-019 | Revise: all SEO/meta/sitemap/share/related/feed and sponsored/expiry eligibility; TSP-04 + CSP-SEO | TVAL-05/21; VAL-50 |
| TF-13 — Notification & Email Provider Foundation | R1-S06 / W10 | TF-10, TSP-10 | Retain: existing acceptance + relevant pivot regression | TVAL-11; BRD-VAL-06 |
| TF-14 — Audit Trail & Operational Telemetry | R1-S05 / W7 | TF-03, TSP-16 | Extend: approval and later reservation/allowance/service audit and cost telemetry | TVAL-16/19; BRD-VAL-05/06 |
| TF-15 — PostgreSQL Search Foundation | R1-S18 / W20 | TF-03, TSP-06, US-020 | Revise: category-aware typed filters, normalized Thai/English and contextual related; TSP-06 | TVAL-07/21; BRD-VAL-03 |
| TF-16 — Usage Events & Analytics Aggregation | R1-S25 / W10 | TF-10, TSP-09 | Revise: split event contract/capture before instrumented surface, aggregate/dashboard later; TSP-09 | TVAL-10; BRD-VAL-05 |
| TF-17 — CI/CD, Automated Tests & Quality Gates | R1-S01 / W4 | TF-01, TSP-13 | Retain: existing acceptance + relevant pivot regression | TVAL-14; BRD-VAL-08 |
| TF-18 — AWS Staging & Deployment Foundation | R1-S28 / W6 | TF-17, TSP-11, TSP-12 | Retain: existing acceptance + relevant pivot regression | TVAL-12/13/14/22; BRD-VAL-07/08 |
| TF-19 — Backup, Restore & Incident Recovery | R1-S29 / W7 | TF-18 | Retain: existing acceptance + relevant pivot regression | TVAL-12/16/17; BRD-VAL-05/06 |
| TF-20 — Launch Controls & Production Deployment | R1-S30 / W26 | TF-19, TF-12, TF-14, TSP-17, TSP-18, TSP-19 | Revise: independent L1/L2/L3-M/L4 controls, R1 acceptance/public launch; no commerce activation | All applicable launch gates; TVAL-17–23; BRD-VAL-07 |

13 Retain, 3 Extend, 4 Revise. TF-03 module schema ownership retained; typed catalogue and R2 reservation/entitlement transaction are domain additions, not foundation architecture replacement. TF-07 remains server SellerId/capability boundary; future capability checks add specifications, not new identity service.

### 12.4 Incremental sequencing (dependency guidance, not a new plan)

| Step | Prerequisites and delivered evidence | Downstream blocker |
|---|---|---|
| A: baseline feasibility | TSP-01 runtime, TSP-05 contract, TSP-03/14 session/MFA, TSP-07/08 worker/outbox; TF-01/17/02/03/04/05/06/07/09/10 as dependencies permit | runtime/env approval, no provisional production infrastructure |
| B: approved catalogue and governance contracts | TSP-02/15, TF-08/11/14, actual Brand and Catalogue versioned state, category matrix and listing approval; TSP-04 synthetic fixture independent of full app | real data L2 and applicable policy; TF-12 depends on actual authoritative state not final public page |
| C: measurement and discovery scopes | TSP-09 synthetic privacy/fixture proof -> TF-16 event contract before outbound/engagement/public capture -> actual eligible events -> aggregation/dashboard. TSP-06 synthetic typed category search -> actual catalogue publication -> TF-15 eligible search. CSP-SEO after TSP-04 fixture, prior to SEO spec; integrated public tests later | Avoid requiring dashboards before event producers; avoid requiring finished SEO before SEO spike |
| D: R1 integration | approved listing/public eligibility + CMS/public SSR + discovery/SEO/share/feed; complaint/appeal/urgent queue; notification; TSP-17/18/19 final integrated evidence and TF-20 gates | R1 acceptance, actual L1/L2, budget and founder approval before applicable activities |
| E: R2 design | R1 outcomes and current scope approval; CSP-CAM/ENT synthetic proof after PG foundation before R2 slices; test joint transaction against module contracts independently, then integrated campaign/entitlement acceptance | L3-M and R2 gate before free campaign activation |
| F: R3 design | R2 delivery/measurement evidence and approved paid offer/terms, service remedies, manual billing; revalidate expiry/ledger with actual records | L4, applicable L1/L2/L3-M and seller monetization gates |

CP workflow: re-review Product/Architecture -> human approval -> BRD/TDD 1.2 R1 (cp-product-design / cp-architecture-design) -> cp-system-review -> signed baseline -> cp-setup -> update impacted artifacts via cp-to-stories and cp-plan-stories, retain IDs/versions and validate new DAG/no cycles -> cp-to-spec per approved integrated feature slice. No publish, no implementation now. TSP-01 remains first recommended standalone work *after* internal authorization; do not treat the prior plan as current approval.

## 13. Validation and feasibility register (no evidence closure)

### 13.1 Product VAL-01–65 — exact Product 0.7 register
Source columns copied from current PRODUCT §15; original historical wording is not active scope; current disposition/gate controls activation. Pending/blocked/confirmed direction with evidence pending/unvalidated/deferred/superseded are not validation passed. All evidence and gate owners remain proposed: Founder/Legal for legal/commercial decisions, Technical Owner for design/tests, Operator for operational proof, Founder/PM for budget. No status changes in this architecture.

| ID | Original / new question | Original status / new status | Evidence requirement | Current disposition / gate |
| --- | --- | --- | --- | --- |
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

Architecture evidence links: VAL-01/03–07/54–59/62 → §§4–5/7–10 and legal policy; VAL-08–13 deferred commerce; VAL-14–19/25/49–53/57 → §§8/10 TSP-19; VAL-20–24 superseded unchanged; VAL-26–48/63 → §§7/9–11 pilot/cohort and cost evidence as applicable; VAL-60/61 → §6 CSP-CAM; VAL-64/65 → §6 CSP-ENT. VAL-30 external channel trust is a separate experiment, not proof of direct-payment trust. VAL-42/43 deferred. VAL-47 normal operating contingency distinct from reserve. No new Product VAL identifiers added.

### 13.2 BRD and technical validation registers (preserved source + impact)

| ID | Original BRD 1.1 validation | Original due point | Rev 0.6 implication |
| --- | --- | --- | --- |
| BRD-VAL-01 | Staff permissions, sensitive capability MFA enforcement, owner transfer, account recovery | Affected specs | Brand staff and sensitive marketing roles |
| BRD-VAL-02 | Verification documents, badge and external link verification/recheck | Public launch | Category verification, badge, links + claims |
| BRD-VAL-03 | Block inventory, required taxonomy fields, variant availability, price/filter semantics and discontinued visibility | Affected specs | Category taxonomy/approval and SEO/filters |
| BRD-VAL-04 | Complaint evidence completeness, business-day calendar, urgent and appeal targets, escalation/coverage | Complaint specs and launch | External and service cases, urgency and appeal |
| BRD-VAL-05 | Privacy notice, retention, lawful disclosure, analytics definitions and statutory reports | Affected specs and launch | Privacy-safe acquisition/attribution |
| BRD-VAL-06 | Notification matrix, accessibility, performance, recovery and propagation targets | TDD/affected specs | SEO/NFR/restore and notice policy |
| BRD-VAL-07 | KPI thresholds, measurement period, budget and stop/pause criteria | Pilot approval | 12-brand pilot, cost and KPI per release |
| BRD-VAL-08 | CMS tenancy, stack compatibility, hosting and licenses (ADR-01/02/04/08–11/17) | TDD/spikes | Retained stack, category and campaign feasibility |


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

23 technical items historically open; TVAL-24/25 historically deferred. TVAL-25 now relevant in part as above, not closed. BRD-VAL-01–08 remain open. Additional candidate proof areas are linked to existing VAL/TVAL, not new approved validation IDs.

### 13.3 All 19 existing feasibility spikes (planned, not performed)

Preserve the original evidence, fallback, owner and indicative person-days; current extensions are additional review criteria, not evidence or approved estimates. Spikes run by consuming-story dependencies; combine with foundation work if appropriate but retain explicit proof. Synthetic fixtures before production implementation, integrated proof where required.

| ID | Original spike / timebox | Original evidence / fallback | Original owner/consumer | Pivot impact (additional evidence) |
| --- | --- | --- | --- | --- |
| TSP-01 | Runtime/SDK/EF/Npgsql/Node compatibility; 1–2 pd | Supported version/patch/license matrix, container build and real PG integration test; if blocked, seek founder-approved runtime/upgrade alternative | Technical; stack baseline | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-02 | Payload tenancy + delegated auth/version/preview; 2–3 pd | A/B seller and nested/media bypass denied, approved version pinned, draft/private admin not public, block compatibility; if exact version retrieval fails use immutable published snapshot fallback; retest all criteria; other isolation failures require remediation, no unrestricted admin | Technical; Content Integration | Revise: category listing and creative exact version, media and preview; TF-11 before governed publish. R2 revision test only before Campaign |
| TSP-03 | AWS/local same-origin route, cookie, CSRF, key persistence; 1–2 pd | All three hosts sign-in/out, session scope, origin bypass denied, cookies forwarded only appropriate paths, no shared cache; adjust BFF/routing | Technical; Identity | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-04 | Next SSR/cache, suspend/reinstate and race; 2 pd | Warm old caches, disable authority, delay event, direct/list/search/featured/meta/favorite links hidden, old publisher cannot revive, independent product restriction preserved; force more SSR/disable unsafe cache | Technical; Governance | Revise: all SEO/public/metadata/asset/related/feed routes, time and suspension fail closed; synthetic fixture before TF-12 and CSP-SEO; integrated proof before public |
| TSP-05 | OpenAPI → generated TS, Problem Details/version check; 1 pd | Reproducible generated client, field errors and compatibility CI failure proof; refine generation tool | Technical; all apps | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-06 | Thai/English PostgreSQL relevance/filter load; 2 pd | Representative catalogue/query set, expected ranking/filter/facet cases and query plans, agreed benchmark; improve normalization/index or review alternative engine | Technical/Founder; Discovery | Revise: represent 4 categories, typed filters, Thai/English and organic independence; TF-15 before discovery specs |
| TSP-07 | Hangfire + PG storage and worker; 1–2 pd | License/support matrix, durable restart/retry, restricted dashboard, controlled DB connections and storage migrations; simpler durable PG dispatcher alternative requires review | Technical; Worker | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-08 | Outbox crash/replay/duplicate ordering; 2 pd | Atomic change+event evidence, crash after enqueue/external call, duplicate safe effect, version ack, dead-letter/reconcile; correct claim/dedupe design before use | Technical; Integration | Extend: campaign/Membership reservation transaction and durable delivery side effects; TF-10, CSP-CAM/ENT later |
| TSP-09 | Analytics privacy and aggregate accuracy; 1–2 pd | Known fixtures reconcile, seller-only aggregates, no raw identities, late/duplicate/backfill test, approved definitions; reduce dimensions or use minimal manual measures | Technical/Legal/Founder; Reporting | Revise: privacy-safe qualified pairs, source/attribution, event contract before capture then dashboards; R2 delivery fixture |
| TSP-10 | Email adapter, delivery, bounce/retry, notice privacy; 1 pd | Sandbox/domain approval path, version template, bounced/failed delivery visible, no sensitive data; alternate provider/manual follow-up | Technical/Operator; Notification | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-11 | PostgreSQL shared-instance resource/isolation; 1–2 pd | Two DB/role separation, extension/storage support, connection/load budget and backup test; adjust pools/class or separate instances with cost approval | Technical; Infra | Extend: analytics retention, query and later reservation contention |
| TSP-12 | AWS region/network/origins and pricing/operational feasibility; 2 pd | Region/processor review, sandbox architecture/config test, cost model incl. staging and fixed overhead, reviewed security/network paths; simplify topology or seek approved hosting variance | Technical/Founder/Legal; Budget/Infra | Revise: AWS stage cost with crawler/media/events, ~12 brands; before TF-18 provision |
| TSP-13 | GitHub Actions/path dependencies, migration/rollback; 1–2 pd | Contract shared change triggers dependents, Build/staging deploy and manual production gate, expand/contract/rollback rehearsal; fix pipeline before prod | Technical; Delivery | Retain original criteria; run before dependent foundation/spec per existing plan |
| TSP-14 | MFA, owner/staff revocation, recovery; 1–2 pd | Mandatory privileged MFA including sensitive staff access and denial without verified factor; lost factor/owner transfer workflow and incident access test; no bypass; refine recovery/role policy | Technical/Founder; Identity | Extend: sensitive marketing/campaign/billing role and grant actions before relevant feature |
| TSP-15 | S3 private evidence/public media access and file safety; 2 pd | Cross-case/seller denial, token expiry, upload quarantine/type/size/scanning strategy, retention and revocation limits, no CDN leak; proxy private access/simplify accepted types | Technical/Legal; Seller/Dispute | Extend: category food/claims evidence, public governed asset suppression |
| TSP-16 | OTel/redaction/alerts; 1 pd | Correlation across API/worker/CMS, redacted sensitive fields, synthetic alert and cost/retention review; reduce signal volume, adjust pipeline | Technical/Operator; Ops | Extend: booking/ledger reconciliation/reporting freshness when enabled |
| TSP-17 | RDS PITR + CMS/S3/data protection restore; 2–3 pd | Isolated end-to-end drill, actual RPO/RTO with object/version/outbox recon and safe reopen; revise backup/topology or targets explicitly | Technical/Operator; Launch | Extend: restore versioned approvals and future reservation/billing constraints when enabled |
| TSP-18 | Load/accessibility/sizing and staffing; 2–3 pd | Representative p95/availability/load and critical-flow accessibility evidence, cost/memory/DB metrics and operational case workload; calibrate targets/scale with founder | Technical/Operator; Acceptance/Budget | Revise: 4-category workload, crawlers, acquisition/event aggregation and support time; separate R2/R3 load evidence |
| TSP-19 | Governance/security integrated threat and acceptance proof; 2–3 pd | All critical cross-tenant/guest token/private notes/external redirect, agreement, urgent/suspension/appeal/remedy tests, documented legal policy dependencies; fix before opening | Technical/Legal/Operator; Launch | Revise: integrated L1/L2 listing/approval/SEO/complaint/recall checks, later marketing and service acceptance |


### 13.4 Three candidate spikes (not official TSP IDs; estimates proposed)

| Candidate / proposed owner | Stage and dependency / consuming spec | Evidence criterion and safe fallback | Trace / indicative effort |
|---|---|---|---|
| CSP-SEO — Technical | R1 after TSP-04 synthetic visibility fixture and CMS version contract prototype; before SEO/share/sitemap slice specs; final integrated tests after delivery | Warm caches, delayed invalidation, authority outage, suspended brand/listing/meta/OG/redirect/canonical/sitemap/related/feed/media; assert no current unauthorized served data, eligible pages crawlable, no duplicate/indexed private routes; if unsafe force SSR/disable CDN route and retest | AP-D03/08; VAL-50/57/58/62; TVAL-05/18; 1–2 pd proposed |
| CSP-CAM — Technical + Founder/Operator | Before R2 campaign spec; after local PG/transaction/outbox foundations; synthetic inventory and entitlement contract stubs; joint test with CSP-ENT (no requirement to finish R2 feature first) | Concurrent last slot, overlapping multi-bucket/cross-category shared slots, retry/idempotency/cancel/reschedule/expiry/rollback, rotation context and labels, approval and fail-closed; no overbooking or unearned allowance; simplify fixed slots with same checks or stop launch | AP-D05/08; VAL-60/61/65; TVAL-09/18; 2–3 pd proposed |
| CSP-ENT — Technical + Founder/Legal/Accounting | Before R2 allowance spec and R3 billing spec; after PG local contract prototype; pair test with CSP-CAM; re-run R3 receipt/remedy after approved terms | Competing allowance consumes with final slot, no partial commit or negative balance, duplicate request/receipt, UTC period/timezone boundaries, expired grants during job outage, no implicit renewal, cancellation, platform affected entitlement reschedule/refund evidence and limited profile; if unsafe simplify package/slots or keep stage disabled; no bypass | AP-D06/08; VAL-38/39/44/61/64/65; TVAL-09/25; 1–2 pd proposed |

All 19 historical spikes remain planned; three candidates only, no TSP-20–22 assigned, no commitments. No direct merchandise provider spike is reactivated. R2/R3 test extension triggers only when relevant release is planned. Evidence can be collected in a foundation slice but must remain traceable to original exit criteria.



## 14. Traceability and historical decision reconciliation

### 14.1 Original ADR-01–17 retained with explicit disposition

Original decision text/status/rationale copied from ARCHITECTURE 0.5 below; AP/TDD direction updates the active concept, not a retroactive edit of the old decision record.

| ID | Original decision | Original status / rationale / trace (historical) | Active disposition |
| --- | --- | --- | --- |
| ADR-01 | ASP.NET Core / .NET 11 STS | Confirmed direction; Validate patches, hosting, dependencies and upgrade plan | Retain AP-D01; TDD-D01/05/18 compatibility and upgrade pending |
| ADR-02 | Payload CMS | Confirmed direction; Code-first content blocks, Next.js integration; tenant isolation and licensing require validation | **Replaced 2026-12-30** by versioned JSONB in the Content module (§3.1). SR-TD02 stays |
| ADR-03 | Block-based storefront + theme customization | Confirmed direction; Flexible branding without arbitrary HTML or full page-builder complexity | Retain block/theme and tenant scope; expiry and content check AP-D08 |
| ADR-04 | Managed PaaS | Confirmed direction; Lower operational burden; provider, region and cost pending | Refine managed PaaS to AWS TDD-D16/SR-TD04; costs open |
| ADR-05 | Content & Storefront first | Confirmed direction; Foundation independent of Live Commerce; payment, legal, risk and pilot-budget validation in parallel | Revise to Discovery & Marketing-first R1–R3 (PD-20/AP-D10), commerce deferred |
| ADR-06 | Monorepo | Confirmed direction; Coordinated contracts and changes; independent build/deploy pipelines | Retain monorepo/path CI TDD-D17 |
| ADR-07 | React + Vite + shadcn/ui for both portals | Confirmed, supersedes Ant Design; Shared design tokens and components; complex tables/forms require explicit component selection | Retain React/Vite/shadcn/ui TDD-D07/08 |
| ADR-08 | Next.js + TypeScript + Tailwind CSS + shadcn/ui for storefront | Proposed baseline; SEO and hybrid rendering; replaces static-only production stack in PRODUCT.md subject to sign-off | Retain Next.js refined by TDD-D06/10 and AP-D03; safe SSR eligibility |
| ADR-09 | Modular monolith + vertical slices, selective DDD | Proposed baseline; One business codebase/database, API + worker processes; simplifies transactional order management | Retain AP-D01, TDD-D01/13; Campaign/Membership by stage |
| ADR-10 | PostgreSQL, separate Commerce/CMS databases on one managed instance initially | Proposed baseline; Low operational cost with ownership boundaries; shared instance failure domain | Revise name Commerce to Business; one DB per environment since 2026-12-30 (§3.1); no new commerce schema |
| ADR-11 | PostgreSQL-backed jobs and search first | Proposed baseline; Avoid Redis, broker and dedicated search until measured need | Retain PostgreSQL; own dispatcher TDD-D12, search TDD-D11; typed catalogue and analytics AP-D02/07 |
| ADR-12 | Direct transfer + one Slip Verification adapter + seller actual-receipt confirmation | Avoid handling funds; manual-only slip review is weaker and PSP payment deferred; API cannot independently prove all required attributes until validated; D01,D08; FEAT-05 | Defer entire merchandise payment/slip/payee implementation (PD-04), L3-C/Payment only |
| ADR-13 | Verified seller/payee and seller governance | No capacity engine; versioned agreement and contractual enforcement; FEAT-01/03/14; D27/29, SR-D04 | Extend brand/listing/campaign approvals and governance AP-D08; payee deferred |
| ADR-14 | Broad complaint and seller remedy workflow | No company payout; separate complaint closure from actual remedy; FEAT-08; D26–30, SR-D01/05 | Extend all complaints including external and own service, independent remedy; SR-TD03 |
| ADR-15 | Meter pilot usage/cost now; defer paid billing and quota purchases | Test pricing before building subscriptions; no hardcoded plans or automatic overage; D16–25; FEAT-09 | Revise usage baseline R1; manual free entitlement R2, paid own service R3; order quota superseded |
| ADR-16 | Server-enforced live-commerce and risk pause controls | Separate foundation from launch/financial approval; preserve existing order and claim handling; D15 (superseded; manual pause only),D21–22; §12 PRODUCT | Revise capability controls by activity L1/L2/L3-M/L4; L3-C dormant, pause preserved |
| ADR-17 | Basic PostgreSQL usage/governance reporting | Proposed; metric definitions and legal requirements pending; FEAT-16; VAL-51 | Extend first-party marketing/cohort analytics AP-D07; no GMV or sales inference |

### 14.2 TDD-D01–20 (original decisions retained)

| ID | Original confirmed technical direction | Rationale | Original trace | Pivot disposition |
| --- | --- | --- | --- | --- |
| TDD-D01 | Modular Monolith + Vertical Slice + CQRS command/query separation; selective DDD | One business deployment boundary; complex governance invariants isolated; avoid generic frameworks and service overhead | ADR-09; FEAT-01/03/08/14 | Retain; R2 new modules only |
| TDD-D02 | ASP.NET Core Identity authority; secure HttpOnly cookies; same-origin API/BFF | Central access control without browser bearer-token storage; session and CSRF discipline | ADR-07/09; BRD-D02/06/07/16 | Retain direction; evidence still pending |
| TDD-D03 | Shared database/shared tenant schema; SellerId, server authorization, DB constraints | Low per-seller overhead, mandatory cross-tenant tests | ADR-10/13; BR-R1-02 | Retain SellerId; brand semantics |
| TDD-D04 | .NET owns business data/authorization; ~~Payload owns content/theme/blocks~~ the Content module owns content/theme/blocks (2026-12-30, §3.1); seller edits through Portal; ~~restricted CMS Admin~~ | Avoid competing business masters; integration and delegated-access complexity | ADR-02/03; BRD-D03/08/15 | Extend versioned approval and typed category refs |
| TDD-D05 | One managed PostgreSQL instance initially per environment, ~~separate Business DB and CMS DB~~ one Business DB (2026-12-30, §3.1); module schema/DbContext | Ownership and cost simplicity; shared failure/resource domain | ADR-10; BRD-VAL-08 | Retain direction; evidence still pending |
| TDD-D06 | Next.js hybrid rendering; SSR governed/mutable data; static/ISR safe content only | SEO and timely governance; less CDN caching for catalogue | ADR-08; BR-R1-01/03/06 | Extend SEO/campaign/feed eligibility SSR |
| TDD-D07 | TypeScript, TanStack Query, React Hook Form, Zod, shadcn/ui; local state default | Shared typed conventions; no global store by default | ADR-07/08; BRD-D08/12/23 | Retain direction; evidence still pending |
| TDD-D08 | REST, OpenAPI, generated TS client, RFC 9457 Problem Details, API versioning | Contract consistency and compatibility; generation/check in CI | ADR-06/09; cross-feature | Retain direction; evidence still pending |
| TDD-D09 | .NET controls business publication; ~~Payload draft/published versions~~ immutable content versions in the `content` schema (2026-12-30, §3.1); version reference, Outbox, retry/reconcile | Eventual integration consistency; no distributed transaction | ADR-02/13; BRD-D03/08 | Extend approved exact version, no latest-draft bypass |
| TDD-D10 | Selective cache, authoritative visibility, event invalidation, fail-closed when cannot verify | Prevent stale public exposure; restricted availability when authority fails | ADR-08/13/16; BR-R1-01/03 | Extend all public paths and time/entitlement |
| TDD-D11 | PostgreSQL indexed filters, pg_trgm, normalized search; Thai spike; search interface | No extra search deployment until measured need | ADR-11; BRD-D04/10/11/12 | Extend category-aware search and organic ranking |
| TDD-D12 | ~~Hangfire + PostgreSQL storage, separate worker, restricted dashboard~~ Changed 2026-12-28: our own PostgreSQL outbox dispatcher in a separate worker, with no dashboard. Operators list and replay failed work in the admin portal | Durable work/retry without message broker or a third-party job library | ADR-11; BRD-D23; [R1-FS03 §§5.2, 5.3, 8](specs/slice-r1-fs03.md) | Changed; local evidence accepted, AWS and production load untested |
| TDD-D13 | In-process module contracts; PostgreSQL transactional outbox, idempotent handlers | Keep local invariants synchronous; durable side effects, at-least-once | ADR-09/11; BRD-D17/18/23 | Retain; joint local transaction + durable effects |
| TDD-D14 | First-party usage events in PostgreSQL; scheduled aggregation and server-side business facts, Reporting module ownership | Aggregate-only seller data; explainable counters; no warehouse | ADR-17; BRD-D21/22/25 | Extend acquisition/attribution/cohorts |
| TDD-D15 | Notification module, durable jobs, email adapter, versioned templates; portal polling/refetch | Reliable important notices without websocket service | ADR-09/11; BRD-D23 | Retain direction; evidence still pending |
| TDD-D16 | AWS Managed Services: ECS Fargate, RDS, S3, CloudFront | Managed infrastructure and familiar ecosystem; fixed cost/network/ops must be validated | ADR-04; BRD-VAL-08 | Retain AWS stage profile approval |
| TDD-D17 | Local + Staging + Production; GitHub Actions, Docker images, path-based CI, manual prod approval | Isolated testing and controlled promotion; multiple deployment costs | ADR-06; BRD-D24 | Retain direction; evidence still pending |
| TDD-D18 | Mandatory MFA for Operator, Roaster Owner and staff with sensitive capabilities (SR-TD05); host-only sessions, CSRF, rate limits, private evidence, secrets, audit | Reduce takeover, cross-tenant exposure and abuse; recovery procedures required | ADR-13/14; BRD-D07/16–19/22 | Extend sensitive marketing permissions and evidence |
| TDD-D19 | Risk-based xUnit, Testcontainers, Vitest, Playwright, architecture tests, contract checks, mandatory CI gates | Prioritize actual correctness and security, not coverage numbers alone | BRD §§6–7/11; ADR-09 | Extend campaign/entitlement risk tests |
| TDD-D20 | OpenTelemetry, structured logs, managed monitoring, automated backup/PITR, restore drill; preliminary RPO 1h/RTO 4h | Measure recoverability; targets not guaranteed | BRD §7; ARCHITECTURE §§9/11/12 | Retain proposed RPO/RTO; verify stage workload |

### 14.3 Historical System Review decisions

| ID | Original direction | Current disposition |
| --- | --- | --- |
| SR-D01 | Credible evidence review without seller confirmation | Retain complaint review; paid-state mechanics deferred |
| SR-D02 | Reserve outside system plus compensation record/summary (superseded by D26) | Superseded; no compensation or protection reserve |
| SR-D03 | Review 3 business days after complete evidence, payout within 3 after approval (historical) | Retain review SLA D30; payout SLA superseded. Own service remedy policy independent. |
| SR-D04 | Verified bank account matching seller identity; no third party | Defer L3-C; preserve original policy if revived |
| SR-D05 | Seller/Risk and Dispute/Compensation grouping; unified queue | Retain Seller governance and Dispute, no Risk or Compensation module; queue reads owners |
| SR-TD01 | Pin 0.5 product + architecture, check newer revisions before sign-off | Preserved for BRD/TDD 1.1; this draft checks newer PRODUCT 0.7; repin only via formal rebaseline |
| SR-TD02 | Published Version Reference; immutable snapshot fallback if spike fails | Retain exact version and fallback tests §5 / TSP-02/04/08 |
| SR-TD03 | Dispute owns appeal and decision; resource module owns enforcement | Retain §8; include Campaign later, acknowledgement |
| SR-TD04 | AWS stage-based infra profile; cost approval before provision | Retain §9, TSP-11/12/18 |
| SR-TD05 | Mandatory privileged MFA by role and sensitive capability | Retain and extend §8, TSP-14/19 |
| SR-TD06 | Spike by story dependencies; combine foundations if evidence retained | Retain §§12–13, no closure |

### 14.4 PD-01–28 product direction mapping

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
| PD-22 | Separate brand/listing/campaign approval | 10,11 | §4 |
| PD-23 | Unused allowance expires; platform failure reschedule/remedy | 5 | §6.2/6.3 |
| PD-24 | Reschedule or refund platform service failure under terms/law | 5,10 | §6.3 |
| PD-25 | Limited profile; hide unconfirmed active listings | 5 | §6.2 |
| PD-26 | R1 basic analytics, R2 campaign attribution, qualified consumer–brand engagements | 12 | §7 |
| PD-27 | KPI hypotheses by release/cohort; budget/threshold pending | 6,12 | §11 |
| PD-28 | Retain FEAT-01–16 and VAL-01–58; add FEAT-17–19 and VAL-59–65 | 8,15 | §13/14 |

### 14.5 Feature, journey and rule traceability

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
| JRN-03 | Discover → view eligible listing → brand's external purchase link with off-platform disclosure | Outbound intent only; historical internal order deferred | PD-04,06,13; D01 deferred | §5/7 |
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

PR-01 verification (§4; payee deferred); PR-02 preserve existing obligations (§8/10); PR-03 slip vs actual receipt (deferred L3-C); PR-04 independent complaint access (§8); PR-05 remedy evidence/no duplicates (§6.3/8); PR-06 transparency (§5/8); PR-07 pilot review (§11). Historical BR-R1-01–10 remain in BRD/TDD 1.1: review against §§4–8/10 at rebaseline; no renumbering.
### 14.6 Historical product and legal directions
Original decisions and current Product 0.7 disposition preserved below.

| ID | Historical confirmed wording | Historical trace | Current Product disposition |
| --- | --- | --- | --- |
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
| LG-D07 | ตรวจสอบเอกสารตามประเภทโรงคั่วและสินค้า ก่อนอนุญาตให้ขาย | FEAT-01/03/14; BR-01; VAL-54; L2/L3 | Extend listing and campaign checks PD-22 |
| LG-D08 | แบ่ง Legal Gate เป็น L0–L4 ตามกิจกรรมที่เปิดใช้งาน | §12.2; VAL-03/06/55/56 | Retain L0–L4; split L3 PD-21 |
| LG-D09 | บังคับใช้สัญญา ระงับผู้ขาย และแจ้งช่องทางใช้สิทธิเมื่อผู้ขายไม่คืนเงินจริง โดย Platform ไม่จ่ายแทน | FEAT-08/14; BR-02/06/07; VAL-04/25/50/53 | Retain seller enforcement; service liability separate |
| LG-D10 | รองรับ Take Down และประสานแจ้งผู้ซื้อที่ได้รับผลกระทบผ่าน Existing Modules | FEAT-03/06/08/14; BR-05; VAL-57 | Retain recall without order data |
| LG-D11 | แยก Complaint Status ออกจาก Remedy Status | FEAT-08/16; BR-03/05; VAL-53 | Retain separate status |


## 15. Architecture Impact Findings and consistency review

The AI-F01–12 topics below are reconstructed from the confirmed impact-review direction and carried-forward findings context; no standalone prior impact-review file was available in the checked folder. Disposition means addressed in the design document, not verified implementation or closed validation.

| Finding | Design resolution | Remaining evidence / stage |
|---|---|---|
| AI-F01 | R1 analytics baseline and event contract before producers; dashboards later (§7/12) | TSP-09/VAL-62, definitions/privacy, no revised DAG yet |
| AI-F02 | Common fields + typed category-specific attributes, reviewed version and filters (§4) | VAL-54/59, TSP-06, category dictionary |
| AI-F03 | SSR/hybrid authoritative eligibility on all SEO/cache/redirect/asset paths (§5) | TSP-04/CSP-SEO/TVAL-05; no stale leak proof yet |
| AI-F04 | Fixed capacity transactional reservation with common pool constraints and no oversell (§6.1) | CSP-CAM, VAL-61 |
| AI-F05 | Request-time expiry, independent of background work (§6.1/6.2) | CSP-ENT/CAM; VAL-64 |
| AI-F06 | Local same-PG atomic reservation + allowance, owner contracts, retries/rollback (§6.2) | CSP-CAM/ENT; TVAL-09; exact transaction implementation |
| AI-F07 | Independent verification/compliance/publish/enforcement/expiry/availability; limited profile (§4/5/6) | VAL-50/64 and approved freshness policy |
| AI-F08 | L3-M/L3-C split; L4 no commerce dependency (§10) | Written applicable legal and commercial evidence |
| AI-F09 | Source-separated qualified engagement, valid impression vs response, no purchase claim (§7) | VAL-06/51/62, TSP-09 |
| AI-F10 | Version-specific approvals; Payload published ref or immutable tested fallback (§4/5) | SR-TD02, TSP-02/04/08 |
| AI-F11 | Stage AWS quote, SEO/crawler/media, event/storage/operator/sizing cost drivers (§9/11) | TSP-11/12/18, approved budget |
| AI-F12 | BRD/TDD 1.1 pinned, incremental R1 1.2, impacted 50/20/19 + 3 candidates (§12/13) | Formal rebaseline and graph review pending |

Product FR-01–12 dispositions mapped: FR-01 §7; FR-02 §1.1; FR-03 §10; FR-04 §4; FR-05 §6.3; FR-06 §8; FR-07 §6.2/7; FR-08 §6.2/6.3; FR-09 §6.2; FR-10 §11; FR-11 §7/11; FR-12 §7. Historical System Review SR-01/03/04/06 payment-specific evidence deferred L3-C, complaint evidence remains SR-01; SR-02/07 seller-default scheme remains superseded (operating contingency/actual seller remedy retained); SR-05/08/09/10/18/19/20 remain open for SLA, workload, legal review, compatibility, seller non-remedy, complaints, authorization/cache/privacy.

### 15.1 Design consistency checklist

- [x] Scope is coherent with PD-01–28/AP-D01–10; no active commerce in R1–R3; FEAT-15 excluded.
- [x] R1 has no dependency on Membership/Campaign or L3-C; R2 free; R3 own paid service only.
- [x] Brand/listing/campaign approval separate; exact version and current eligibility at every serving boundary.
- [x] No overbooking/non-atomic allowance consumption in proposed rules; expiry not job-dependent.
- [x] Organic results independent of payment; sponsor label and attribution, not sales.
- [x] Complaint access remains available after expiry/pause; seller vs platform service remedies separate; no seller-default payment/reserve/caps.
- [x] Legal gate split L3-M/C while retaining L3 and all other launch/monetization gates; no actual activity approved.
- [x] R1 baseline analytics early; cohort outcome vs software acceptance separated.
- [x] Original ADR/PD/SR-TD/TDD-D/feature/journey/rule/VAL/BRD-VAL/TVAL/story/foundation/spike IDs retained.
- [x] BRD/TDD 1.1, old plan and sources remain unchanged; no tracker publication.
- [ ] Actual evidence, legal/food/tax review, architecture/BRD/TDD sign-off, feasibility tests, pricing, budget, production security, acceptance and founder launch approvals — all pending.

### 15.2 Design review score (advisory, not release readiness)

Equally weighted 10 dimensions, 0–10 each. Scores are judgment of documented design consistency, NOT measured security, legal compliance, business viability, implemented software or approval. Prior review reference 8.8/10 (rounded); score below from this concept re-review, not independent second reviewer. Differences reflect clarified controls, not proof.

| Dimension | Rev 0.6 | Why / remaining gap |
|---|---:|---|
| Product alignment and boundaries | 9.5 | Clear R1–R3 and commerce deferral; detailed policy pending |
| Simplicity / reuse | 9.5 | Existing stack and deployables, two marketing modules only; workload unknown |
| Catalogue extensibility | 9.0 | Typed schema direction; category dictionary open |
| SEO/eligibility | 9.5 | All key serving paths and fallback explicit; CSP-SEO not run |
| Campaign consistency | 9.2 | Fixed transactional inventory and rotation; concurrency proof pending |
| Entitlement and service remedy | 9.1 | Separate typed grants and billing/remedy; commercial terms and atomic prototype pending |
| Analytics/privacy | 9.0 | Source separation and qualified pairs; definitions and legal basis not approved |
| Governance/legal gates | 9.4 | Versioned approvals, separate remedies and activity gates; written legal evidence pending |
| Delivery/operations/cost | 8.8 | Stage profile, restore/quality and cost drivers; quote and actual benchmarks pending |
| Traceability / incremental handoff | 9.5 | Historical IDs and downstream impact; new graph/BRD/TDD rebaseline pending |

Total 92.5/100 = **9.25/10 (9.3 rounded)**. Design draft suitable for Founder Review; **NO GO for public/real-data operations or paid service without applicable gates**, and no implementation authorization implied. Remaining risks: cold-start demand, category/claims compliance and operator workload, CMS exact-version and suppression race, PG capacity/allowance coupling, SEO cost and analytics privacy, pricing and cost, restore/security evidence. No unresolved founder-level architecture direction prevents drafting; unresolved business rules and technical proof block affected specs/activities.

## 16. Source provenance and review handoff

Source files reviewed with exact identifiers; same Product bytes verified. BRD/TDD 1.1 and integrated plan are historical downstream inputs, not edited. No actual source repository, provider pricing, independent external legal evidence or deployment was inspected for this revision.


| Source name / revision | Backing file | Library ID | Bytes | SHA-256 |
| --- | --- | --- | --- | --- |
| PRODUCT(10).md — PRODUCT Rev 0.7 latest supplied copy | file_00000000c4509211a0207524ea64de82 | libfile_906788a0b6788191a14195f0ccbdc53c | 133109 | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| PRODUCT(2).md — PRODUCT Rev 0.7 requested pinned copy | file_00000000d19c9211afc35d91a57c4e4e | libfile_89c69568dfa08191aa390e18c67b1e5c | 133109 | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| ARCHITECTURE(5).md — ARCHITECTURE Rev 0.5 | file_00000000790c9211a1f22be281290153 | libfile_9df68c43066481919986e100a4e58a3e | 39789 | adf4611e4ee8c921f3fe1e10222f790ff859dfe1a68fcd97e6e6284c689e8076 |
| BRD.md — BRD Rev 1.1 | file_00000000d3649211920c71189a7f6f98 | libfile_ac384a5be8b081918472a97c6cee6757 | 28257 | 9c66800b7fdb3f46307b687a82f803734c497f2c151644f68292fc9d69647f73 |
| TDD(2).md — TDD Rev 1.1 | file_000000004e249211b4a53c017dc8f80d | libfile_81d47c913e008191aa8f19f17eeae97b | 94439 | 8e9c4904a2464d091f21f0f0712fe0f7d6f7cd54d0e7eb2e9999b2d15f5a5b0c |
| Coffee-Collective-R1-Integrated-Feature-Slice-Plan.md — Integrated R1 plan | file_0000000030149211a4a45230b59b7851 | libfile_2025681dd6ec8191a06572fca0b9cb7c | 67043 | da832e92bb440294a2ab055957148fdc4638403a293500e70f49f1946a09c65e |

Latest folder inventory checked before drafting: PRODUCT(10).md Rev 0.7 matches pinned input byte-for-byte; ARCHITECTURE(5).md Rev 0.5 is latest available architecture in Coffee Collective folder; BRD Rev 1.1 (Library version 2) and TDD(2).md Rev 1.1 remain unchanged. PD and AP directions are confirmed in conversation. Prior impact finding text is reconstructed as noted in §15. cp-architecture-design concept mode applied: constraints, options, ownership, deployment/security, feasibility, cost drivers, confirmed vs proposed decisions, unresolved evidence and handoff. Do not treat draft as signed architecture or permission to provision.

Next decision: Founder review of this revision and cross-document rebaseline scope; technical owner and legal/financial owners confirm proposed shared rules/validation plan; only separately authorized internal synthetic feasibility work; then BRD/TDD 1.2 for R1 and revised integrated slice planning. No validation or launch gate closed.
