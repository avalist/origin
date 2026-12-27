# Coffee Collective — Release 1 Integrated Feature Slice Plan
**Revision:** 2.1 — feature-oriented regrouping  
**Date:** 2026-12-27 (Asia/Bangkok)  
**Status:** Draft for Founder Review — planning proposal only; no approved registry, READY, publication, implementation or launch authorization  
**Workflow:** cp-plan-stories (targeted replan of Revision 2.0 following founder request; no rewriting stories)  
**Scope:** R1 — Discovery & Marketing Foundation

## 1. Executive summary, provenance and scope

Group by a coherent delivered feature outcome, not technical vs business type. Every prior work item remains individually traceable, with its original title, source trace, acceptance/evidence and blocker cell preserved verbatim. A slice contains ordered implementation work items; subsequent unified cp-to-spec determines concrete chunks, design, sizing and verification. This is a review snapshot, not a competing registry. All identifiers in the new R1-FS namespace are proposed planning IDs, not tracker IDs.


| Inventory | Revision 2.0 | Revision 2.1 | Disposition |
| --- | --- | --- | --- |
| Business stories | 63 | 63 | US-001–063 unchanged |
| Technical tasks | 24 | 24 | TF-01–24 unchanged |
| Spikes | 20 | 20 | TSP-01–19 + CSP-SEO candidate; standalone for independent evidence |
| Total items | 107 | 107 | No add/delete/renumber |
| Feature/foundation/release slices | 40 | 21 | 19 fewer; 47.5% reduction |
| Standalone evidence units | 20 | 20 | No forced absorption of unresolved spikes |
| Total delivery units | 60 | 41 | 31.7% reduction |
| Direct item edges | 212 | 213 | One added missing release-acceptance link; none removed |



**Primary source:** Coffee-Collective-R1-Integrated-Feature-Slice-Plan(1).md, Revision 2.0, file_0000000051c09211b0918801550450ad / libfile_4e140312575c8191a620b212335b59b0; local saved copy byte size 74,970 and SHA-256 `3723a3a070f05da046e3b7909ffed8e71a27ead2c551c45e8a16d9bc0fa678c0` matched the previous delivery receipt/hash. Entire document read; input parsed directly, not reconstructed from an earlier conversation roster. BRD/TDD local snapshots also match the pinned source hashes below. No edits to the source files.


| Verified local source snapshot | Revision / Library ID | SHA-256 |
| --- | --- | --- |
| BRD(2).md | 1.3 / libfile_1bac48c004f881918ee5aa4a83bbedab | c2eee33083db4f1d0bfc8747a5b366b2706ad89d529778c9897229d7542ac59c |
| TDD(4).md | 1.3 / libfile_319a9c515a188191960c9de20a0f8cc3 | dc2a0cd07d9eb6090503c22601ff15425cb39633095cdae898301fbc3c6acdb2 |
| PRODUCT(10).md | 0.7 / libfile_906788a0b6788191a14195f0ccbdc53c | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| ARCHITECTURE(6).md | 0.6 / libfile_17ce61fc0618819181ddba2252539079 | c58195398ebf6f89617f7d637cbd827c2de0f35364793812c9b64899651f37dd |
| Previous integrated feature slice plan | 1.0 / libfile_2025681dd6ec8191a06572fca0b9cb7c | da832e92bb440294a2ab055957148fdc4638403a293500e70f49f1946a09c65e |


Source precedence: current BRD 1.3 business rules (including canonical R1 metric from BRD 1.2), TDD 1.3 implementation constraints, then PRODUCT 0.7 / ARCHITECTURE 0.6 strategic boundaries. Earlier plan is ID history, not a live registry. Historical decisions remain in source; PD-01–28, AP-D01–10, BRD-PD01–10, TDD-PD01–05 and SR-PD01–06 govern this rebaseline alongside prior BRD/TDD/SR-TD decisions where not superseded. No source changes made. No authoritative tracker, approved registry, core-rules, implementation commits or spec pins were verified; reconcile existing IDs, pins, delivery status and ownership before publication or implementation. All entries are proposed; no priority implies confirmed readiness.

### 1.1 Release boundary
- R1: invited verified brands across Coffee, Tea, Matcha, Craft Chocolate; category-specific catalogue; independent brand/listing approval; immutable approved revision + version-bound commercial facts; freshness; public discovery, SEO, organic editorial, external purchase intent, favorites/follow, following feed; complaint, appeal, enforcement, recall; privacy-safe basic aggregate analytics; staged activity control.
- Approximately 12 invited brands spanning four categories subject to approved cash/time and cohort; private preview then Public Beta only when their applicable gates pass. Free outcome-based pilot with 30-day evidence review, not a fixed-duration promotion or automatic conversion. Proposed KPI/thresholds remain open.
- R2: free trial of campaign lifecycle, operator allocation, reserved inventory/contextual rotation, sponsored disclosure, allowance/entitlement and campaign attribution; separate L3-M and stage authorization. No runtime implementation here.
- R3: paid brand membership, optional campaign package, manual entitlement/billing, expiration/limited profile and own-service remedy subject to L4; no automation commitment. CSP-CAM and CSP-ENT remain later candidates, excluded from R1 graph.
- Commerce/order/fulfilment/stock quantity/slips/PSP/direct payment/internal refunds are deferred with L3-C/Payment Gate. Platform seller-default guarantee, reserve/exposure limits and company-funded compensation are superseded. Seller obligations and statutory rights preserved; platform coordinates complaints/enforces agreement, does not process external transactions. R1 consumer free; no paid rank, paid subscription runtime, campaign engine, recommendations based on personal profiling, fanout feed, advanced analytics or inferred sales.

### 1.2 Planning decision and limits

Requested direction: reduce narrowly split technical work and Business Slices, preserve 107 work items and original criteria, retain source boundaries. The detailed new membership and one dependency addition below are proposed, not owner-confirmed. No active tracker, target branch, actual delivery state, project profile/core-rules or authoritative _index.yaml was verified in this workspace; no utility against the real registry was run and the actual READY state is unknown. Reconcile approved membership, tracker IDs, existing shared specs/pins and affected consumer states before any publication or spec approval. Do not recast existing source IDs as tracker IDs. No estimates of project delivery duration or budget authorization.

## 2. Grouping and dependency rules

- Each slice has one cohesive outcome and may include both US and TF. Shared cross-feature bootstrap (FS01), stage/worker operation (FS03), privacy event contract (FS11), infrastructure/recovery setup (FS20) and final launch handoff (FS21) remain deliberately separate because their outputs serve multiple feature consumers or require distinct approval.
- Slice direct prerequisites = union of external dependencies of its member items. An item retains its exact direct dependency list except the one explicit delta in §2.2. Internal edges determine chunk order; no requirement to finish every slice before independent work. The conservative whole-slice wave may intentionally wait longer than an item-level wave. Do not start/approve whole-slice specification with unresolved design-blocking inputs. Safe, separately authorized research or unrelated work may continue.
- No arbitrary maximum number of stories is a project estimate. The 6–7-member groups are review candidates for a single Unified Spec with bounded chunks. Split if implementation cost, independent acceptance or authorization makes the outcome disproportionate; don't force exactly 20. For early-stage bootstrapping, no domain-specific broad framework or preemptive payment/campaign implementation. 
- Keep original acceptance and blockers per item. Source gate approvals are separate from graph edges. Current eligibility, consent/privacy, real onboarding, external channel, incident pause and lawful complaint access remain constrained by source policy and actual authorizations. No evidence inferred by grouping.

### 2.1 Why 21 rather than exactly 20

- FS08 (CMS editing) and FS12 (public storefront/product pages) remain separate: their actual path passes through FS09 authoritative visibility/media. A merged storefront spec spanning both before resolving FS09 would leave and re-enter the same slice.
- FS07 independently reviews exact listing revisions; FS09 depends on approved revision, with CSP-SEO evidence. FS10 publishes only after FS09; does not expose drafts or let freshness bypass compliance.
- FS02 includes privileged access and audit; FS15 consumer account lifecycle depends on notification/worker FS03, which already requires privileged foundation FS02. A single identity slice would create an external leave/re-enter path.
- FS11 is a separate producer-side contract; FS19 is consumer-side aggregation and reporting after actual event-producing features. Combining would create a dependency cycle.
- FS17 joins complaint intake and investigation, with entire group waiting for governed enforcement and account prerequisites. Safe complaint access remains separate from launch and stage revocation; do not treat whole-slice approval as permission to collect real data. FS18 joins appeal/recall/queue after complaint and publication, using resource-owned enforcement state. FS19 reporting waits for outcome evidence, not a prerequisite for complaint handling.
- FS20 can share infrastructure/recovery context, but paid staging requires explicit budget approval and fail-closed recovery configuration needs FS03. Reconsider separating staging if independently approved staging must be delivered earlier; do not start whole slice while blockers remain.
- FS09 and FS05 contain 6 and 7 items respectively; keep as one reviewable outcome each and order internal approval/review and delivery chunks rather than code in one pass. FS01 has 6 shared foundation tasks, FS17 has 6 complaint items. No implementation effort assumed.

### 2.2 Direct dependency change (only one)

| Consumer | Added prerequisite | Reason | Status |
|---|---|---|---|
| TSP-19 | US-053 | Revision 2.0 had no item-level dependency path from listing correction/resubmission to TF-20 final acceptance. TSP-19's existing integrated governance/security evidence must include correction tracking, rejected draft exclusion, no overwrite of approved revision and no self-approval. Add the missing predecessor, not a new acceptance criterion or missing story. | Proposed; no validation closed |

All other 212 direct item dependencies retained exactly as sets. No source acceptance changes. Contracted group dependencies are newly derived, not manually invented. For an actual plan approval, reconcile this one new edge and all regrouped IDs with owner/current specs; stale any affected shared spec as a unit only with authorization.

### 2.3 Spike disposition

All prior TSPs have an unverified design decision, operational proof or independent launch-acceptance role. No spike can currently be established nonblocking with the evidence supplied. Keep the 20 distinct standalone units for now (including CSP-SEO candidate); this is not a blanket spike-first phase. 


| Spike(s) | Consuming feature / disposition | Why independently retained |
| --- | --- | --- |
| TSP-01/05/13 | FS01 | Runtime/tooling and CI generated-contract choices change bootstrap; TSP-05 also feeds TSP-13 outside any foundation execution. |
| TSP-03/14/16 | FS02 | Routing, MFA/revocation and safe redaction/telemetry proof shape security/audit contracts; TSP-16 is plausible to absorb later only after no redesign is needed. |
| TSP-07/08/10 | FS03 | Worker/outbox/license and notice delivery/failure fallback may materially change durable behavior; TSP-10 candidate to combine only with already validated adapter/notice policy. |
| TSP-15 | FS05, FS08, CSP-SEO chain | Private evidence security/retention and origin isolation design; separate permission proof. |
| TSP-06 | FS06/FS13 | Thai search, typed category schema and benchmark may change persistence/query approach. |
| TSP-02 | FS08/FS09 | CMS version/delegation fallback might change publication design. |
| TSP-04/CSP-SEO | FS09/FS14 | Authoritative delivery/SEO/media prototype; unacceptable cache/origin behavior requires design change. CSP-SEO remains a candidate, not new official TSP. |
| TSP-09 | FS11/FS19 | Privacy/metric contract and lawful event semantics prior to collecting identity or designing aggregation. |
| TSP-11/12 | FS20 | Resource isolation and cost/network/region can alter topology; no spend before approval. |
| TSP-17 | FS21, TSP-19 | Independent integrated restore proof after material features; may change RPO/RTO or safe recovery design. |
| TSP-18/19 | FS21 | Independent integrated performance, staffing and governance/security acceptance evidence; remediation/fallback may block launch. Do not absorb simply for count reduction. |



If owner subsequently proves a spike nonblocking, it can become a distinct evidence chunk under its consuming slice with its ID/criteria/timebox intact, after graph recheck and approval. Do not execute a design-blocking spike as an afterthought to an approved spec. See §6 for original evidence, caps and blockers.


## 3. Feature slices — topological delivery order
Every row is proposed. Internal member order is valid topological order, not necessarily execution sequence for independent chunks. All per-item criteria in §§4–6 and historical exit criteria in §8.1 apply.

| New slice / outcome | Members in dependency order | Type mix | Wave | External prerequisite units | Integrated acceptance |
| --- | --- | --- | --- | --- | --- |
| R1-FS01 — Engineering foundation | TF-01, TF-17, TF-02, TF-03, TF-04, TF-05 | 6 TF | 4 | TSP-01, TSP-13 | Build, test, migrate and boot local application shells; generated client and error contract. |
| R1-FS02 — Privileged access & audit | TF-06, TF-14, US-004 | 1 US/2 TF | 5 | R1-FS01, TSP-14, TSP-16 | Operator secure access and auditable privileged changes; audit/redaction before MFA workflow. |
| R1-FS03 — Platform operations & stage controls | TF-09, TF-22, TF-10, US-062, TF-13 | 1 US/4 TF | 6 | R1-FS02, TSP-07, TSP-08, TSP-10 | Durable jobs and notices, permissioned stage record and pause; synthetic operation only. |
| R1-FS04 — Brand onboarding & team access | TF-07, US-008, US-005, US-006, US-007 | 4 US/1 TF | 7 | R1-FS02, R1-FS03 | Operator invitation, owner activation, staff delegation/revocation; tenant isolation. |
| R1-FS11 — Privacy-safe marketing events | TF-16 | 1 TF | 7 | R1-FS03, TSP-09 | Approved event contract before producers; synthetic ingestion and no raw personal exports. |
| R1-FS15 — Consumer account lifecycle | US-001, US-003, US-002 | 3 US | 7 | R1-FS01, R1-FS03 | Registration, verification, sign-in/out and safe recovery; guest access stays open. |
| R1-FS20 — Cost-approved infrastructure & recovery | TF-18, TF-19 | 2 TF | 7 | R1-FS01, R1-FS03, TSP-12 | Cost-approved isolated AWS staging and fail-closed recovery hold/reconcile foundation; integrated restore drill separate. |
| R1-FS05 — Brand verification & external channel | TF-08, US-009, US-010, US-011, US-014, US-012, US-013 | 6 US/1 TF | 8 | R1-FS04, TSP-15 | Submission, private evidence, agreement, review, correction and verified public-safe channel. |
| R1-FS06 — Multi-category product catalogue | US-015, US-016, US-017, US-018, US-019 | 5 US | 9 | R1-FS02, R1-FS05, TSP-06 | Operator category/taste dictionary; brand draft variants, pricing, availability; no public draft. |
| R1-FS08 — Storefront CMS editing | TF-11, US-021, US-022 | 2 US/1 TF | 9 | R1-FS03, R1-FS05, TSP-02 | Brand theme and blocks, secure private preview with CMS version contract. |
| R1-FS07 — Product listing approval | US-051, US-052, US-053 | 3 US | 10 | R1-FS06 | Independent review and immutable approved revision; corrections preserve prior safe version. |
| R1-FS09 — Governed visibility, moderation & media | US-035, TF-12, TF-21, US-032, US-033, US-034 | 4 US/2 TF | 11 | CSP-SEO, R1-FS05, R1-FS07, R1-FS08, TSP-04 | Current eligible version, independent restrictions, warning/moderation and controlled media; cache/origin never bypass authority. |
| R1-FS10 — Product publishing & freshness | US-020, US-054, US-055, US-063 | 4 US | 12 | R1-FS09 | Exact acknowledgement, version-specific confirm/stale hiding and safe approved commercial changes. |
| R1-FS17 — Complaint intake, investigation & remedy | US-038, US-040, US-039, US-041, US-042, US-043 | 6 US | 12 | R1-FS01, R1-FS02, R1-FS03, R1-FS05, R1-FS09, R1-FS15 | Guest/registered complaint intake and triage, case communication, evidence, resolution and actual remedy/evidence status separately. |
| R1-FS12 — Public storefront & product detail | US-023, US-024, US-029, US-030 | 4 US | 13 | R1-FS05, R1-FS08, R1-FS09, R1-FS10, R1-FS11 | Guest sees eligible brand/product and verified off-platform purchase channel with safe, permitted event instrumentation. |
| R1-FS18 — Appeal, safety recall & operator work queue | US-036, US-061, US-037, US-050 | 4 US | 13 | R1-FS05, R1-FS09, R1-FS10, R1-FS17 | Appeal/disposition, urgent safety recall and actionable queue across workflows with authoritative ownership and evidence. |
| R1-FS13 — Search, related products & new releases | TF-15, US-027, US-028, US-056, US-057 | 4 US/1 TF | 14 | R1-FS10, R1-FS11, R1-FS12 | Category/taste filters and relevance, related products and first-public New Releases with current eligibility. |
| R1-FS14 — Editorial content & SEO | US-025, US-026, US-031, TF-24, US-060 | 4 US/1 TF | 14 | R1-FS09, R1-FS10, R1-FS12 | Organic curated/editorial content and shareable canonical eligible pages; guarded sitemap and metadata. |
| R1-FS16 — Consumer engagement & following feed | US-045, US-044, US-058, US-046, US-059 | 5 US | 15 | R1-FS10, R1-FS12, R1-FS13, R1-FS15 | Favorites/follow, brand updates/restock and chronological eligible feed, private relationship data. |
| R1-FS19 — Marketing measurement & dashboards | TF-23, US-047, US-048, US-049 | 3 US/1 TF | 16 | R1-FS03, R1-FS09, R1-FS12, R1-FS13, R1-FS16, R1-FS17, R1-FS18 | Approved monthly qualified pairs, aggregate brand/operator reporting and privacy/coverage labels. |
| R1-FS21 — Release readiness & gated launch handoff | TF-20 | 1 TF | 19 | TSP-18, TSP-19 | Consume independent integrated acceptance, restore, security and performance evidence; never imply real launch approval. |



### 3.1 Slice blocker index
Unique **item** blocker references remain in §§4–6; below are the high-level review focus, not substitute checks.

| Slice | Key open blocker focus (consult item-level criteria) |
| --- | --- |
| R1-FS01 | TVAL-01/14; BRD-VAL-08; stack/license/CI evidence and L0. |
| R1-FS02 | TVAL-03/04/16; role-sensitive MFA, secure recovery & redaction approval. |
| R1-FS03 | TVAL-08/09/11/19/23; L0 and scoped stage/notice policy; real authority separate. |
| R1-FS04 | BRD-VAL-01/02/06/07; L2 before actual onboarding; tenant/role scope. |
| R1-FS05 | BRD-VAL-02/04/06; TSP-15; lawful evidence/retention, agreement/channel and approval policy. |
| R1-FS06 | BRD-VAL-03; VAL-54/59; TSP-06; four-category dictionary/variant/claims classification. |
| R1-FS07 | BRD-VAL-02/03; VAL-54/59; TVAL-21; compliance review and exact revision policy. |
| R1-FS08 | BRD-VAL-03/08; TSP-02; approved CMS version/tenancy proof and content rights. |
| R1-FS09 | TVAL-05/15/18/21; CSP-SEO/TSP-04; exact approval, cache/media restrictive authority and enforcement scope. |
| R1-FS10 | BRD-VAL-03/06; VAL-64; version-bound confirmation, commercial whitelist and thresholds. |
| R1-FS11 | BRD-VAL-05; VAL-62; TVAL-10/22; TSP-09 privacy/legal definitions (guest blocked without approval). |
| R1-FS12 | L1/L2, BRD-VAL-03/05/06; verified channel, eligibility and approved event facts. |
| R1-FS13 | BRD-VAL-03/05; TVAL-07/21; relevance, Thai fixture, search and related eligibility. |
| R1-FS14 | L1/L2; VAL-58/59; BRD-VAL-06; TVAL-05; current canonical/media eligibility and organic content rights. |
| R1-FS15 | BRD-VAL-01/05/06; TVAL-04; verification/recovery, privacy and actual activity approval. |
| R1-FS16 | BRD-VAL-03/05/06; feed semantics, current eligibility, valid favorite/follow privacy. |
| R1-FS17 | BRD-VAL-04/05/06; VAL-53; lawful disclosures, scope/SLA/urgent policy and identity restrictions. |
| R1-FS18 | BRD-VAL-04/05/06; VAL-57; TVAL-19/20; appeal, recall, lawful notices & queue access. |
| R1-FS19 | BRD-VAL-05/07; TVAL-10/22; approved metric windows/validity, aggregate-only and coverage. |
| R1-FS20 | TVAL-12/13/17/22; explicit stage cost & budget approval; independently fail-closed recovery. |
| R1-FS21 | All applicable legal, governance, financial, pilot budget and acceptance gates; TSP-17/18/19 actual evidence. |



## 4. User stories — original acceptance (63)
Original title, trace, criteria and blocker strings retained exactly; only slice membership changed. US/TF types remain distinct within combined slices.


| Work item / objective | New slice | Direct dependencies | Trace | Original acceptance / evidence | Original blockers |
| --- | --- | --- | --- | --- | --- |
| US-001 — Consumer Registration & Email Verification | R1-FS15 | TF-05, TF-13 | Foundation; BRD-D02; BR-R1-04 | Guest can register and verify own email; invalid/expired/replayed token rejected; no personal action until authenticated. | BRD-VAL-01/05/06 |
| US-002 — Consumer Sign-in & Sign-out | R1-FS15 | US-001 | Foundation; BRD-D02; BR-R1-04 | Verified consumer signs in/out; invalid credentials denied and logout clears private session/cache; guest browsing stays available. | BRD-VAL-01 |
| US-003 — Account Recovery | R1-FS15 | TF-05, TF-13 | Foundation; BRD-D02/07; SR-TD05 | Single-use, time-limited recovery and safe response; revoked sessions invalid; privileged recovery never bypasses MFA; policy decision recorded. | BRD-VAL-01/06; TVAL-04 |
| US-004 — Operator Secure Access & MFA | R1-FS02 | TF-05, TF-06, TF-14 | Foundation; BRD-D07/23; SR-TD05 | Authorized operator with MFA reaches admin; seller/consumer and operator without verified factor denied; privilege/recovery audited. | BRD-VAL-01; TVAL-04 |
| US-005 — Brand Owner Account Activation | R1-FS04 | TF-07, US-008 | FEAT-01; BRD-D06/07; BR-R1-02 | Valid invitation activates correct owner membership once; expired/replayed/wrong-seller invitation denied; mandatory owner MFA. | BRD-VAL-01/02 |
| US-006 — Brand Staff Invitation & Delegated Permissions | R1-FS04 | US-005 | Foundation/FEAT-01; BRD-D07; BR-R1-02 | Owner invites individual staff and assigns approved basic rights; unauthorized owner-only/cross-seller action denied. | BRD-VAL-01; TVAL-04 |
| US-007 — Staff Access Revocation & Sensitive Capability MFA | R1-FS04 | US-006 | Foundation/FEAT-01; BRD-D07/22; SR-TD05 | Owner revokes access; old session loses active membership/capability; sensitive evidence permission requires verified MFA regardless of staff role. | BRD-VAL-01; TVAL-03/04 |
| US-008 — Operator Invites Brand | R1-FS04 | TF-13, TF-22, US-004 | FEAT-01; PD-11; BRD-D06/24; SR-PD04; BR-R1-10 | Authorized operator creates scoped brand invitation with expiry, status and failure notice; acceptance only once by intended owner; no open seller signup; cohort approximately 12 across four categories within approved budget, not hard quota. | BRD-VAL-01/02/06; VAL-27–29 |
| US-009 — Brand Submits Business Profile & Verification Evidence | R1-FS05 | TF-08, US-005 | FEAT-01; PD-02/22; BRD-D06; VAL-54/59; BR-01 | Owner submits applicable identity/location/role/category/premises/contact and evidence; only authorized reviewers see proof, missing/expired evidence detected, recorded scope and review status; no bank/payee. Real collection only after authorized L2. | BRD-VAL-02/05; VAL-06/49/52 |
| US-010 — Brand Accepts Versioned Seller Agreement | R1-FS05 | US-005 | FEAT-01/14; BRD-D03/06; BR-01 | Authorized owner accepts exact reviewed agreement version, timestamp and actor retained; no silent acceptance; staff cannot accept on behalf without approved policy. | BRD-VAL-01/02; TVAL-23; VAL-52 |
| US-011 — Operator Reviews & Approves Brand | R1-FS05 | US-009, US-010 | FEAT-01; PD-22; BRD-PD02; BR-01; BR-R1-01 | Operator approves/rejects/requests correction of brand identity, scope, evidence validity and exact agreement with reasons/notice; unapproved brand cannot publish; approval alone never authorizes a product listing; category scope changes rechecked. | BRD-VAL-02; TVAL-19/23 |
| US-012 — Brand Corrects Rejected Verification Information | R1-FS05 | US-011 | FEAT-01; BRD-D06 | Owner sees authorized correction/rejection feedback, resubmits versioned information; approval not self-granted; operator history preserved. | BRD-VAL-02/05 |
| US-013 — Verified Seller Profile & Verification Badge | R1-FS05 | US-011 | FEAT-01; BRD-D03/05; BR-01/02 | Approved profile exposes only approved identity/location/contact fields and reviewed badge meaning; no private evidence, quality/refund guarantee; public rendering later US-024. | BRD-VAL-02/05; TVAL-19/23 |
| US-014 — External Purchase Channel Verification | R1-FS05 | US-009 | FEAT-01/04; BRD-D05; BR-R1-06 | Operator verifies seller-owned channel and records version/evidence; changed/revoked channel not verified until rechecked; no bank instructions; redirect implemented in US-030. | BRD-VAL-02; TVAL-19/23 |
| US-015 — Operator Manages Category Taxonomy | R1-FS06 | US-004 | FEAT-03/04; BRD-PD01/06; BR-R1-11; SR-PV07 | Operator manages approved Coffee/Tea/Matcha/Craft Chocolate taxonomy and allowed tags for the system-defined category schema; retired/invalid values not selectable, no silent mutation of approved records; notes do not create taxonomy. Category dictionary and allowed units/claims policy agreed before affected spec. | BRD-VAL-03; TVAL-21 |
| US-016 — Brand Creates & Edits Product | R1-FS06 | TSP-06, US-011, US-015 | FEAT-03; BRD-PD01/02/06/07; BR-R1-11/12; SR-PD01 | Brand creates/edits its own category-appropriate draft, common fields, claims/media and validated required attributes; invalid category values/rights blocked, cannot access other brand or expose draft; reviewed version distinct from mutable draft. | BRD-VAL-03/05; TVAL-21 |
| US-017 — Brand Manages Product Variants & Prices | R1-FS06 | US-016 | FEAT-03; BRD-D09; BRD-PD01/07; BR-R1-12 | Brand defines valid draft variant structure and price/units/format for applicable category; invalid values rejected, no stock quantity. Approved commercial changes are separately handled in US-063. | BRD-VAL-03; TVAL-21 |
| US-018 — Brand Classifies Product Taste Profile | R1-FS06 | US-016 | FEAT-03/04; BRD-PD03/06; BR-R1-11 | Brand selects applicable taste groups and one primary from selected groups where applicable; uses category tags and free notes without inventing taxonomy or forced coffee-only fields. | BRD-VAL-03; TVAL-21 |
| US-019 — Brand Manages Product Availability | R1-FS06 | US-016 | FEAT-03; BRD-D14; BRD-PD07/08; BR-R1-03/06 | Brand declares draft/initial availability (Available, Coming Soon, Sold Out, Discontinued); independent of approval/freshness/suspension; no quantity; live version-bound changes under US-063. | BRD-VAL-03; TVAL-21 |
| US-020 — Brand Publishes & Unpublishes Product | R1-FS10 | TF-21, US-032, US-033 | FEAT-03; BRD-PD02/07/08; SR-PD01/02; BR-R1-01/12/13 | Authorized brand publishes exact approved listing revision; publication acknowledgement distinct from publicly eligible state, no draft or pending version exposed; safe prior version only while truthful/eligible. Brand unpublishes; restriction remains effective against old state. New current acknowledged version may remain hidden pending version-specific confirmation (US-054); no automatic freshness transfer. | BRD-VAL-03/06; TVAL-05/21 |
| US-021 — Brand Customizes Storefront Theme | R1-FS08 | TF-11, US-011 | FEAT-02; BRD-D08 | Owner/staff chooses approved theme/colors/logo/banner; responsive preview is scoped; no arbitrary HTML/JS/CSS or other seller assets. | BRD-VAL-03; TVAL-02/21 |
| US-022 — Brand Manages Storefront Content Blocks | R1-FS08 | US-021 | FEAT-02; BRD-D08 | Seller adds/reorders predefined validated blocks, safe content/media and scoped refs; draft remains private; invalid schema/foreign refs cannot publish. | BRD-VAL-03; TVAL-02/21 |
| US-023 — Brand Previews & Publishes Storefront | R1-FS12 | US-022, US-032, US-034 | FEAT-02; PD-13/22; BRD-D03/08/18; BR-R1-01/15 | Private preview accessible only by authorized actor; verified brand publishes exact eligible storefront version; no draft or restricted references; pending/error not represented as published, restriction wins; no need for an active paid membership. | BRD-VAL-03/06; TVAL-02/05/09 |
| US-024 — Consumer Views Public Brand Storefront | R1-FS12 | TF-16, TF-21, US-013, US-023 | FEAT-02/04; BRD-D02/03/05; PD-13; BR-R1-01/15 | Guest views eligible brand storefront and verified identity/links, approved content/metadata and images; product references current and eligible; hidden/private or uncertain content not exposed; no login or sale guarantee. | BRD-VAL-02/03/06; TVAL-05 |
| US-025 — Operator Publishes Editorial Articles | R1-FS14 | TF-21, US-034 | FEAT-17/02; PD-13; BRD-D15; BR-R1-15 | Authorized operator authors and publishes eligible editorial content; draft/restricted article not visible; approved rights, claims and linked product/brand references; organic editorial, no paid sponsored content. | BRD-VAL-03/06; TVAL-02/05 |
| US-026 — Operator Manages Featured Products, Brands & Collections | R1-FS14 | US-024, US-025, US-055 | FEAT-17; BRD-D15; PD-13; BR-R1-15 | Operator curates featured products, brands and collections, only eligible references visible including metadata; suppressed or stale listing removed from presentation; editorial does not change organic ranking for money. | BRD-VAL-03/06; TVAL-05 |
| US-027 — Consumer Discovers Products by Taste | R1-FS13 | TF-15, TF-16 | FEAT-04; BRD-PD03; BRD-D04/11; BR-R1-14 | Guest discovers by applicable taste group and category tags across four supported categories; eligible matches and clear empty/reset, no hidden items/counts; no forced registration. | BRD-VAL-03/06; TVAL-07 |
| US-028 — Consumer Searches & Filters Products | R1-FS13 | US-027 | FEAT-04; BRD-PD01/03/06; BRD-D12; BR-R1-14 | Guest searches Thai/English, multi-selects category-aware filters, price/brand/taste and sorts relevance/price/newest; approved semantics and eligible results/facets only; no forced coffee attributes or paid rank. | BRD-VAL-03/06; TVAL-07/21 |
| US-029 — Consumer Views Product Details | R1-FS12 | TF-16, US-055 | FEAT-03/04; SR-PD01/02; BR-R1-01/12/13/15 | Guest sees exact approved listing with compatible version-bound variant prices and current availability/freshness, approved image/metadata; title/claims from pending draft never leak; stale/suspended detail blocked; no checkout. | BRD-VAL-03/06; TVAL-05/21 |
| US-030 — Consumer Visits Verified External Purchase Channel | R1-FS12 | US-014, US-029 | FEAT-04/16; PD-04/26; BR-R1-06/17; SR-PD05 | Guest sees external transaction disclaimer and navigates only current verified channel for eligible available listing; revoked/arbitrary URL denied; valid permitted outbound intent measured separately, not sale, no login or dependency on successful analytics. | BRD-VAL-02/03/05; TVAL-10/19/23 |
| US-031 — Consumer Discovers Brands & Editorial Collections | R1-FS14 | US-026 | FEAT-04/17; PD-13; BRD-D04/15 | Guest browses eligible brands, category landing content, editorial and collections; no suspended/stale refs, counts or misleading paid placements; clear navigation and safe links. | BRD-VAL-03/06; TVAL-05 |
| US-032 — Operator Suspends or Terminates Seller | R1-FS09 | TF-12 | FEAT-14; D29; SR-PD04; BR-R1-08/10 | Authorized operator suspends/terminates brand, records reason/evidence/time/notice; brand cannot override; public/store/listing/media/outbound restrictions honored; case/appeal independent. | BRD-VAL-04/05; TVAL-19/20/23 |
| US-033 — Operator Suspends Product | R1-FS09 | TF-12 | FEAT-03/14; LG-D10; BR-R1-08/19 | Operator restricts product independently with reason/evidence/notice; brand restoration, confirmation or edit cannot clear product restriction; all public surfaces and media hide ineligible product. | BRD-VAL-04/05; TVAL-19/20/23 |
| US-034 — Operator Suppresses Storefront or Editorial Content | R1-FS09 | TF-12 | FEAT-02/14/17; BR-R1-08/15; BRD-PD09 | Operator suppresses content, including misleading update/editorial; direct/public metadata/media/feed cannot expose suppressed content even if previously published; action/notice history preserved. | BRD-VAL-04/05; TVAL-05/19/23 |
| US-035 — Operator Issues Warning & Records Enforcement History | R1-FS09 | US-011 | FEAT-14; BRD-D18/19 | Operator warns proportionately; record history with actor, reason, evidence, notice/outcome; no automatic penalty or financial compensation; restricted history access. | BRD-VAL-04/05; TVAL-19/20/23 |
| US-036 — Brand Submits Enforcement Appeal | R1-FS18 | US-032, US-033, US-034 | FEAT-14; BRD-D19; SR-TD03 | Suspended seller retains authorized portal appeal; scoped explanation/evidence, Dispute owns single Appeal Case; no access to other seller evidence. | BRD-VAL-04/05; TVAL-20/23 |
| US-037 — Operator Reviews Appeal & Executes Reinstatement | R1-FS18 | US-036 | FEAT-14; SR-TD03; BR-R1-08/19 | Operator reviews appeal in case, records decision; resource owner confirms restriction execution before reinstatement represented; failed execution visible, independent recall/expiry/freshness constraints remain. | BRD-VAL-04/05/06; TVAL-20/23 |
| US-038 — Guest Submits Complaint & Verifies Email | R1-FS17 | TF-05, TF-08, TF-13, TF-22 | FEAT-08; BRD-D16/20; SR-PD04; BR-03/06 | Guest submits any complaint incl non-order, optional seller/product/external reference and evidence; verify email to securely track own case, no blanket 7-day cutoff; authorized safe complaint path remains during pause or approved alternative channel, no order/payment required. | BRD-VAL-04/05/06; VAL-49; TVAL-19/20/23 |
| US-039 — Registered Consumer Submits & Tracks Complaint | R1-FS17 | US-002, US-038 | FEAT-08; BRD-D16/20 | Authenticated consumer submits own case with same broad access; tracks only own case, not other consumers/notes; no order prerequisite. | BRD-VAL-04/05; TVAL-19/20 |
| US-040 — Operator Triages Complaint & Marks Urgency | R1-FS17 | US-004, US-038 | FEAT-08; BRD-D17/18; BR-R1-07 | Operator triages categories including non-order and urgent; incomplete evidence does not start review clock; urgent action can be routed immediately without waiting for decision. | BRD-VAL-04; TVAL-20 |
| US-041 — Operator Requests Evidence & Coordinates Seller Response | R1-FS17 | US-011, US-040 | FEAT-08; BRD-D17/20 | Case records authorized messages/requests and optional seller response; internal notes separate, necessary lawful disclosure only; seller absent/nonresponse does not prevent review. | BRD-VAL-04/05; TVAL-20/23 |
| US-042 — Operator Records Complaint Decision & Remedy Outcome | R1-FS17 | US-041 | FEAT-08; LG-D09/11; BR-R1-09; VAL-53 | Operator records evidence, decision and applicable seller remedy separately; actual proof determines Fulfilled/Unfulfilled, no fake refund confirmation or platform payout; unresolved outcome preserved even if case closes. | BRD-VAL-04/05; VAL-53; TVAL-20/23 |
| US-043 — Operator Monitors SLA, Escalates & Closes Complaint | R1-FS17 | US-032, US-033, US-034, US-042 | FEAT-08/14; D30; BR-R1-07/09 | Operator monitors review SLA 3 business days after evidence complete and seller remedy 3 business days as applicable; legal/urgent precedence, nonresponse escalated; closure with Unfulfilled possible after documented recourse, no automatic refund. | BRD-VAL-04/06; TVAL-16/20/23 |
| US-044 — Consumer Favorites Product | R1-FS16 | US-002, US-029 | FEAT-11/16; BRD-PD05/10; BR-R1-04/17 | Authenticated consumer adds/removes eligible product favorite, repeated add no duplicate; hidden details not exposed and relationship removable; valid addition may qualify under approved privacy policy, no current-state auto-count. | BRD-VAL-03/05; TVAL-05 |
| US-045 — Consumer Follows Brand | R1-FS16 | US-002, US-024 | FEAT-11/16; BRD-PD04/05/10; BR-R1-04/05/17 | Consumer follows/unfollows brand once, no other account access; brand sees aggregates only; eligible committed follow addition distinct from unchanged relationship; feed consumption in US-059. | BRD-VAL-05; TVAL-10 |
| US-046 — Consumer Views & Manages Saved Products and Brands | R1-FS16 | US-044, US-045 | FEAT-11; BRD-D13; PD-14 | Consumer views own products and followed brands, removes hidden relationships without seeing suppressed details; no identity exposure; following feed dealt with separately, no reorder/reviews. | BRD-VAL-03/05; TVAL-05 |
| US-047 — Operator Measures Qualified Consumer–Brand Engagement & External Intent | R1-FS19 | TF-23 | FEAT-16; PD-26; BRD-PD05/10; SR-PD05; BR-R1-17/18 | For approved reporting month, valid favorite addition, follow addition or outbound click counts consumer–brand pair once; same consumer another brand counts separately; views/search and current relationships alone not qualifying. Guest lawful dedup only, eligible raw guest clicks separately if allowed; bot/self/retry excluded per policy, coverage labeled. No sales claim; known fixtures reconcile. | BRD-VAL-05/07; TVAL-10/22 |
| US-048 — Brand Views Own Aggregate Performance Dashboard | R1-FS19 | US-047 | FEAT-16; BRD-D21/22; BRD-PD05/10; BR-R1-05/18 | Brand views own privacy-approved aggregate views, favorites/follows, outbound intent and qualified pair count with period/definition/coverage/as-of; no other brand, named followers, raw identity or GMV. | BRD-VAL-05/07; TVAL-10 |
| US-049 — Operator Views Platform & Governance Statistics | R1-FS19 | US-035, US-037, US-043, US-047, US-061, US-062 | FEAT-16; PD-26/27; BRD-D25; BR-R1-17/18; VAL-51 | Operator overall reporting shows activation/listings/category/source/return/cross-brand, engagement, complaint SLA, actual remedy separate and enforcement/recall facts with cohort/coverage, approved exports/reporting calendar and cost/workload as applicable; no inferred sales. | BRD-VAL-05/07; TVAL-10/20/22 |
| US-050 — Operator Manages Unified Action Queue & Notification Failures | R1-FS18 | US-012, US-037, US-043, US-055, US-061 | BRD-D23; FEAT-03/08/14/16; SR-PD02/04 | Operator queue includes brand/listing reviews, correction, freshness due/stale, urgent safety/complaint, appeal, overdue and failed notices; owner module rechecks permission, show stale/degraded/failure; no independent case authority. | BRD-VAL-04/05/06; TVAL-11/16/20 |
| US-051 — Brand Submits Product Listing for Review | R1-FS07 | US-017, US-018, US-019 | FEAT-03; PD-22; BRD-PD02/07; BR-R1-12 | Authorized brand submits exact draft revision plus applicable product/claim/rights evidence; invalid/incomplete requirements prevent submission or request correction; no self-approval or public exposure. | BRD-VAL-02/03; VAL-54/59 |
| US-052 — Operator Reviews & Approves Listing Revision | R1-FS07 | US-051 | FEAT-03/14; PD-22; BRD-PD02/07; SR-PD01 | Operator approves/rejects/requests correction with exact revision/evidence/validity, reason and notice; brand approval alone insufficient, unsafe earlier revision removed; approved candidate alone not public. | BRD-VAL-02/03; VAL-54/59; TVAL-21 |
| US-053 — Brand Corrects Listing & Tracks Review | R1-FS07 | US-052 | FEAT-03; BRD-PD02/07; BR-R1-12 | Brand sees review reason/status, corrects new draft and resubmits; old truthful eligible version may remain, rejected/unsafe draft not visible; no overwrite of previous approval or self-approval. | BRD-VAL-03; VAL-54/59 |
| US-054 — Brand Confirms Current Listing Freshness & Bulk Confirms | R1-FS10 | US-020 | FEAT-03; BRD-PD08; SR-PD02; BR-R1-13 | Confirm current acknowledged approved version even when hidden pending freshness; bulk reports per-item outcome, changed version rejected, old confirmation not transferred; no bypass of evidence expiry/suspension. Exact threshold/policy pending. | BRD-VAL-03; VAL-64 |
| US-055 — Brand Receives Freshness Reminders & Stale Listings Hide | R1-FS10 | US-054 | FEAT-03/14; BRD-PD08; SR-PD02; BR-R1-13 | Brand sees confirmation status/reminder and stale reason; stale listing no public/CTA despite reminder failure; operator sees due/stale, reconfirm restores only if all checks pass. 30/60 proposed not hardcoded. | BRD-VAL-03/06; VAL-64 |
| US-056 — Consumer Discovers Related Products | R1-FS13 | US-028, US-029 | FEAT-04; BRD-PD03; BR-R1-14 | Guest sees contextual eligible related products using category/taste/tags; target not repeated, no paid rank or personal profile, restricted product never shown. | BRD-VAL-03/06; TVAL-07 |
| US-057 — Consumer Discovers New Releases | R1-FS13 | US-028, US-029 | FEAT-17; PD-13/14; BRD-PD04/09; BR-R1-16 | Eligible first published products chronological; draft/restricted/stale hidden, edits and republish do not bump date, current state shown. | BRD-VAL-03/06; TVAL-05 |
| US-058 — Brand Publishes Short Brand Updates & Restock Announcements | R1-FS16 | US-023, US-063 | FEAT-11/17; BRD-PD04/09; SR-PD05 | Authorized brand publishes reviewed one-way updates/restock announcement, date and scope clear, no fabricated restock or duplicate edit bump; claims/rights/suppression honored. Actual restock transition from approved availability; operator moderation supported. | BRD-VAL-03/06; VAL-59 |
| US-059 — Consumer Reads Following Feed | R1-FS16 | US-045, US-057, US-058 | FEAT-11; BRD-PD04/09; TDD-PD04; SR-PD05; BR-R1-16 | Authenticated consumer sees chronological eligible release/restock/update from followed brands, no stale/restricted details, unfollow removes, edit no timestamp bump; historical restock plus Sold Out shows current state and no buy CTA; no comments/DM/push. | BRD-VAL-03/05/06; TVAL-05/18 |
| US-060 — Brand Shares Eligible Discoverable Product & Brand Pages | R1-FS14 | TF-24 | FEAT-17; PD-13; BR-R1-15; TDD-PD03 | Brand shares stable eligible public URL and truthful preview; guest and crawler see current approved facts only, revoked/hidden link or old slug never exposes listing, no SEO traffic guarantee. | BRD-VAL-06; VAL-58; TVAL-05 |
| US-061 — Operator Coordinates Product Safety Take-down & Recall | R1-FS18 | TF-21, US-033, US-041 | FEAT-14/08; LG-D10; BR-R1-19; SR-PD03 | Urgent safety action hides affected product/related media/links; record affected scope, evidence, seller contact, notice and authority route as applicable; notify only lawful identifiable users, no internal orders/complete-buyer claim; preserve case and recourse. | BRD-VAL-04/05; VAL-57; TVAL-19/20 |
| US-062 — Operator Controls Authorized Stage Activities & Incident Pause | R1-FS03 | TF-22, US-004 | Cross-feature; SR-PD04; BR-R1-10; AP-D08 | Authorized operator records approved activity scope/evidence/version and pause status, missing/revoked/wrong-scope authority blocks real actions; safe case/appeal access and existing obligations retained; separate applicable founder reopening authorization. R1 campaign/payment absent. | Applicable L0/L1/L2; BRD-VAL-01/02/04/05/07; TVAL-19/23 |
| US-063 — Brand Updates Approved Listing Price & Availability | R1-FS10 | US-055 | FEAT-03; BRD-PD07/08; SR-PD01/02; BR-R1-03/12/13 | Brand changes only approved non-sensitive commercial facts for current acknowledged product/variant revision; mismatched/changed revision rejected; sensitive edits require new review; no draft/common-field leakage, unavailable item no CTA, freshness not silently extended. | BRD-VAL-03; VAL-54/59/64 |



## 5. Technical tasks — original acceptance (24)
Original title, trace, criteria and blocker strings retained exactly; only slice membership changed. US/TF types remain distinct within combined slices.


| Work item / objective | New slice | Direct dependencies | Trace | Original acceptance / evidence | Original blockers |
| --- | --- | --- | --- | --- | --- |
| TF-01 — Monorepo, Project Structure & Engineering Conventions | R1-FS01 | TSP-01 | TDD §§2/11; D01/07/17/19 | Pinned compatible tooling, project boundaries, profile/core-rules and repeatable local synthetic bootstrap; no commerce stubs; approved runtime/upgrade decision. | TVAL-01; BRD-VAL-08 |
| TF-02 — Modular Monolith, Vertical Slice & CQRS Foundation | R1-FS01 | TF-17 | TDD §§3/11; D01/13 | Buildable owning-module boundaries, application contracts, command/query separation and architecture tests; no cyclic project references or foreign DbContext writes. | TVAL-01; TDD §3.3 |
| TF-03 — PostgreSQL, EF Core, Module Schema & Migration | R1-FS01 | TF-02 | TDD §§3/4/9; D05 | Business/CMS logical DB/role separation in synthetic local baseline, module schema/DbContext and controlled migrations, real PG constraints/rollback compatibility proof; managed topology later. | TVAL-01/12/14; BRD-VAL-08 |
| TF-04 — REST API, Problem Details & Generated Client | R1-FS01 | TF-02 | TDD §6.1; D08 | Versioned REST, safe RFC9457 field/trace errors, reproducible OpenAPI generated TS client and compatibility check; validate server-side; no hidden PII in errors. | TVAL-06 |
| TF-05 — React/Next.js Frontend Foundation & Design System | R1-FS01 | TF-04 | TDD §§5/11; D06/07/08 | Next public SSR shell and React/Vite admin/portal shells with TypeScript, TanStack Query, RHF/Zod, shadcn/ui; shared generated client and accessible error/loading states; no role authority in UI. | TVAL-01/03/05/18; BRD-VAL-06 |
| TF-06 — Identity, Authentication, Session & MFA Foundation | R1-FS02 | TF-03, TF-04, TSP-14 | TDD §7.1; D02/18; SR-TD05 | ASP.NET Identity, host-only secure cookies, CSRF, protected persistent key/session revocation and deny sensitive capability absent verified MFA; recovery/throttle policy and negative tests. | TVAL-03/04; BRD-VAL-01 |
| TF-07 — Seller Tenant Isolation & Resource Authorization | R1-FS04 | TF-06 | TDD §§3/4/7; D03/18 | Seller module owns membership/capability; server-derived SellerId scope and tenant-consistent constraints; A/B and revoked actor negative tests; no UI trust. | TVAL-04/19; BRD-VAL-01 |
| TF-08 — Public Media & Private Evidence Storage | R1-FS05 | TF-07, TSP-15 | TDD 1.3 §4.4/7; TDD-PD03; TVAL-15 | Separate private evidence and governed media origins/safe storage classification, quarantine/type/size/scan strategy, current scoped private access and denial tests; no direct governed S3/public CDN bypass; delivery authority in TF-21. | TVAL-15; BRD-VAL-05 |
| TF-09 — Hangfire Worker & Background Processing | R1-FS03 | TF-06, TSP-07 | TDD §6.2; D12 | Separate worker, durable retry/restart, PG storage migration/role, bounded concurrency, private MFA-restricted dashboard; no duplicate server or arbitrary replay. | TVAL-08 |
| TF-10 — Transactional Outbox & Durable Integration | R1-FS03 | TF-09, TSP-08 | TDD §§3.3/6.2; D13 | Owning transaction records outbox, idempotent receipts/leases/retry/dead-letter and conditional version ack; crash/replay proof; no cross-DB atomicity or exactly-once claim. | TVAL-09 |
| TF-11 — Payload CMS Integration & Version Contract | R1-FS08 | TF-08, TF-10, TSP-02 | TDD 1.3 §5.2; SR-TD02; TDD-PD02 | Scoped CMS delegation/preview, exact ack version/ref or tested immutable fallback; catalogue approval remains independent; conditional intent/ack, reconciliation, nested/media isolation, no draft bypass. | TVAL-02/09/21 |
| TF-12 — Authoritative Visibility & Cache Enforcement | R1-FS09 | TF-11, TSP-04, US-052 | TDD 1.3 §4.3/5.1; SR-PD01/02/04; TSP-04 | Authority checks current approved acknowledged revision, version-bound commercial whitelist, live evidence/freshness, independent restriction and stage authority; coherent composition, no unsafe cache/late ack. Validate synthetic new pointer/confirmation race; actual workflows by US-020/054/063. | TVAL-05/21; VAL-50 |
| TF-13 — Notification & Email Provider Foundation | R1-FS03 | TF-10, TSP-10 | TDD §6.3; D15 | Durable versioned templates/inbox with polling/refetch, idempotent notice attempt and failure facts, safe sandbox email, no sensitive payload; failure not business rollback. | TVAL-11; BRD-VAL-06 |
| TF-14 — Audit Trail & Operational Telemetry | R1-FS02 | TF-03, TSP-16 | TDD §§3.3/7.3/9.3; D18/20 | Owning-transaction audit append contract and restricted reads; correlated redacted telemetry and alert fixture; no secrets/notes/token in logs; actual stage monitoring proof later. | TVAL-16/19; BRD-VAL-05/06 |
| TF-15 — PostgreSQL Search Foundation | R1-FS13 | US-055 | TDD 1.3 §4.2/5.4; TDD-PD01; SR-PV07 | Category-aware validated typed/normalized projections, pg_trgm candidate, bounded deterministic filters/rank and eligibility before counts/facets; Thai fixture and query/load proof. Product category dictionary approved before spec. | TVAL-07/21; BRD-VAL-03 |
| TF-16 — First-party Usage Event & Qualified Metric Contract Foundation | R1-FS11 | TF-10, TF-22, TSP-09 | TDD 1.3 §8; BRD-PD05/10; TDD-PD05; SR-PD05; BRD-VAL-05 | Versioned permitted event and server business fact definitions, minimal ingestion/dedupe and synthetic fixture; collection gate, identity/guest privacy and missing coverage; committed favorite/follow additions, valid outbound intent, views separately. Contract precedes producers; no dashboard/late rollup dependency. Scheduled aggregation is TF-23 split from original scope. | TVAL-10; BRD-VAL-05 |
| TF-17 — CI/CD, Automated Tests & Quality Gates | R1-FS01 | TF-01, TSP-13 | TDD §§9.2/10; D17/19 | Path-based CI with dependency-triggered checks, mandatory build/test/contract/architecture/secret checks; manual production gate; synthetic local reproduction, no production provision. | TVAL-14; BRD-VAL-08 |
| TF-18 — AWS Staging & Deployment Foundation | R1-FS20 | TF-17, TSP-12 | TDD §9.1/9.2; D16/17; SR-TD04 | Approved cost/stage profile before any provision; isolated staging credentials/synthetic data, ECS/RDS/S3/CloudFront paths and private origin, manual promotion/rollback smoke; actual service verification pending. | TVAL-12/13/14/22; BRD-VAL-07/08 |
| TF-19 — Backup, Restore & Incident Recovery | R1-FS20 | TF-18, TF-22 | TDD 1.3 §9.3/9.4; SR-PD03; D20 | Review backup/PITR/object/key/config lineage and fail-closed restore hold independent of restored data; runbook for post-checkpoint suspension/revoke/deletion/case/gate reconciliation, unresolved suppression and authorized reopen; isolated rehearsal; full TSP-17 integrated drill later. | TVAL-12/16/17; BRD-VAL-05/06 |
| TF-20 — Launch Controls & Production Deployment | R1-FS21 | TSP-18, TSP-19 | TDD 1.3 §13.5/13.6; BRD §10; SR-PD03/04 | Final synthetic gate/acceptance and release promotion checklist; existing runtime gate controls TF-22, no late creation of shared gate foundation. Verify cost/legal/governance and founder scope authorization before any actual preview/beta or deployment; preserve safe case/appeal; no real launch from task completion alone. | All applicable launch gates; TVAL-17–23; BRD-VAL-07 |
| TF-21 — Authoritative Governed Media Delivery | R1-FS09 | CSP-SEO, TF-12 | TDD 1.3 §5.3/9.4; TDD-PD03; SR-PV08 | Guarded private origin/scoped asset route, exact version/current eligibility; no CDN direct/range/thumbnail/redirect/old URL bypass, warm cache and authority outage deny; only independently safe static assets cache. Measure proof; cost production gate later. | TVAL-05/15/18; BRD-VAL-06/08 |
| TF-22 — Stage Capability & Approval Record Foundation | R1-FS03 | TF-06, TF-14 | TDD 1.3 §13.6; BRD §10.1; SR-PD04 | Explicit scoped/versioned approval record and current API/job/public capability checks, missing/revoked/wrong environment/pause denies, separately scoped case/appeal access, recovery hold; no generic policy engine or commerce routes. Synthetic test/negative fixtures; actual activity authorization separate. | BRD-VAL-01/02/04/05/07; TVAL-19/23 |
| TF-23 — Qualified Pair & Reporting Aggregation | R1-FS19 | US-028, US-030, US-044, US-045 | TDD 1.3 §8.1; TDD-PD05; SR-PD05; split original TF-16 | Versioned aggregate/dedup monthly pair, raw vs qualified, valid privacy-approved guest handling only, bot/self/late/correction/recompute, watermark/coverage fixture, no personal seller exports or sales. Uses committed sources, no producer depends on rollup. | BRD-VAL-05/07; TVAL-10; VAL-62 |
| TF-24 — SEO Visibility, Canonical & Sitemap Contracts | R1-FS14 | US-029, US-031 | TDD 1.3 §5.3; AP-D03/08; TDD-PD03; FEAT-17 | Eligible canonical, redirects, dynamic sitemap, truthful structured/meta/OG and noindex private/faceted policy; current exact composition, deny revoked/unknown, crawler/media visibility proof. No third-party cache deletion/ranking promise. | BRD-VAL-06; TVAL-05/18; VAL-58 |



## 6. Standalone spikes — original acceptance/evidence (19 + 1 candidate)
Wave is newly derived. Original title, owner/cap, evidence/fallback and blocker cells retained. Only TSP-19 predecessor list changes (see §2.2).

| Spike / proposed cap | Unit wave | Direct item prerequisites | Owner / source trace | Original evidence / fallback | Original blockers |
| --- | --- | --- | --- | --- | --- |
| CSP-SEO — Governed SEO/media prototype; 1–2 pd proposed | 5 | TSP-04 | TDD 1.3 §13.4; AP-D03/08; Technical Owner; before TF-21/24 | Synthetic current authority + CMS version fixture: warm caches, delayed invalidation/outage, hidden listing/meta/OG/redirect/canonical/sitemap/related/feed/media, direct origin/range, no private index and eligible crawl. Measure candidate streaming cost/latency; if unsafe force dynamic/disable route and retest. Integrated evidence repeated TSP-18/19. | TVAL-05/15/18; VAL-50/57/58/62; proposed candidate not authorized |
| TSP-01 — Runtime/SDK/EF/Npgsql/Node compatibility; 1–2 pd | 1 | — | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; stack baseline | Supported version/patch/license matrix, container build and real PG integration test; if blocked, seek founder-approved runtime/upgrade alternative | TVAL-01; Include .NET 11 STS lifecycle/upgrade plan; do not infer release/support or package compatibility from a version number. |
| TSP-02 — Payload tenancy + delegated auth/version/preview; 2–3 pd | 3 | TSP-03, TSP-15 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Content Integration | A/B seller and nested/media bypass denied, approved version pinned, draft/private admin not public, block compatibility; if exact version retrieval fails use immutable published snapshot fallback; retest all criteria; other isolation failures require remediation, no unrestricted admin Add version-matched draft/listing/CMS and pending safe prior, no stale approval. | TVAL-01, TVAL-02, TVAL-21; Prototype two synthetic sellers; exact Version Reference first; immutable snapshot only if reference retrieval fails, with same isolation and visibility criteria. |
| TSP-03 — AWS/local same-origin route, cookie, CSRF, key persistence; 1–2 pd | 2 | TSP-01 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Identity | All three hosts sign-in/out, session scope, origin bypass denied, cookies forwarded only appropriate paths, no shared cache; adjust BFF/routing | TVAL-03; Local/mock route proof can precede paid staging; actual AWS origin/session proof remains required later. |
| TSP-04 — Next SSR/cache, suspend/reinstate and race; 2 pd | 4 | TSP-02, TSP-08 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Governance | Warm old caches, disable authority, delay event, direct/list/search/featured/meta/favorite links hidden, old publisher cannot revive, independent product restriction preserved; force more SSR/disable unsafe cache Add mismatched commercial facts, A/B revision confirmation, expiry without worker, restrictive media and candidate authority fixture. | TVAL-05; Use representative synthetic authority/content/search/favorite states now; repeat scenario on delivered surfaces in TSP-19. |
| TSP-05 — OpenAPI → generated TS, Problem Details/version check; 1 pd | 2 | TSP-01 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; all apps | Reproducible generated client, field errors and compatibility CI failure proof; refine generation tool | TVAL-06; Use a disposable minimal contract and generated client; no frozen domain API design here. |
| TSP-06 — Thai/English PostgreSQL relevance/filter load; 2 pd | 2 | TSP-01 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Founder; Discovery | Representative catalogue/query set, expected ranking/filter/facet cases and query plans, agreed benchmark; improve normalization/index or review alternative engine Four category typed JSONB/schema versions, minimum dictionary and Thai related/facet fixture. | TVAL-07, TVAL-21; Founder-approved Thai corpus, ranking expectations and load threshold needed before evidence can pass. |
| TSP-07 — Hangfire + PG storage and worker; 1–2 pd | 2 | TSP-01 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Worker | License/support matrix, durable restart/retry, restricted dashboard, controlled DB connections and storage migrations; simpler durable PG dispatcher alternative requires review | TVAL-08; Use isolated PG/worker trial with license review; trial is not production worker foundation. |
| TSP-08 — Outbox crash/replay/duplicate ordering; 2 pd | 3 | TSP-07 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Integration | Atomic change+event evidence, crash after enqueue/external call, duplicate safe effect, version ack, dead-letter/reconcile; correct claim/dedupe design before use Exact revision/ack and stale generation race, first release/restock event dedup. | TVAL-09; Prototype crash/ordering/conditional ack on disposable records; production implementation in TF-10. |
| TSP-09 — Analytics privacy and aggregate accuracy; 1–2 pd | 4 | TSP-08 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Legal/Founder; Reporting | Known fixtures reconcile, seller-only aggregates, no raw identities, late/duplicate/backfill test, approved definitions; reduce dimensions or use minimal manual measures Pair synthetic fixtures (same pair once/month, two brands two pairs, view-only zero), guest lawful approval and raw separation, late/deletion/coverage. | TVAL-10; Obtain approved privacy/metric definition; synthetic fixtures only until privacy/retention policy approved; hard prerequisite for external click evidence and report design. |
| TSP-10 — Email adapter, delivery, bounce/retry, notice privacy; 1 pd | 4 | TSP-08 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Operator; Notification | Sandbox/domain approval path, version template, bounced/failed delivery visible, no sensitive data; alternate provider/manual follow-up | TVAL-11; Sandbox email and failure proof; domain/recipient policy and production provider approval remain separate. |
| TSP-11 — PostgreSQL shared-instance resource/isolation; 1–2 pd | 4 | TSP-02, TSP-07 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Infra | Two DB/role separation, extension/storage support, connection/load budget and backup test; adjust pools/class or separate instances with cost approval Include category indexes, governed media and events/retention load estimates. | TVAL-08, TVAL-12; Local logical DB role/extension proof and sizing model; actual managed-resource budget approval later. |
| TSP-12 — AWS region/network/origins and pricing/operational feasibility; 2 pd | 5 | TSP-11 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Founder/Legal; Budget/Infra | Region/processor review, sandbox architecture/config test, cost model incl. staging and fixed overhead, reviewed security/network paths; simplify topology or seek approved hosting variance ~12 brand stage profile, guarded origin/media/crawler costs; no paid provision before cost approval. | TVAL-13, TVAL-22; Price and region/processor proposal first; use existing authorized sandbox or configuration tests only; paid resources need approval before provisioning. |
| TSP-13 — GitHub Actions/path dependencies, migration/rollback; 1–2 pd | 3 | TSP-05 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical; Delivery | Contract shared change triggers dependents, Build/staging deploy and manual production gate, expand/contract/rollback rehearsal; fix pipeline before prod | TVAL-14; Disposable CI/path and migration rehearsal allowed; production deployment gate is simulated, not deployment. |
| TSP-14 — MFA, owner/staff revocation, recovery; 1–2 pd | 3 | TSP-03 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Founder; Identity | Mandatory privileged MFA including sensitive staff access and denial without verified factor; lost factor/owner transfer workflow and incident access test; no bypass; refine recovery/role policy | TVAL-03, TVAL-04; Technical/Founder approve role-sensitive MFA and recovery/owner-transfer decisions without an MFA bypass. |
| TSP-15 — S3 private evidence/public media access and file safety; 2 pd | 2 | TSP-01 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Legal; Seller/Dispute | Cross-case/seller denial, token expiry, upload quarantine/type/size/scanning strategy, retention and revocation limits, no CDN leak; proxy private access/simplify accepted types Separate private evidence vs governed media, current authority/direct origin/revocation; candidate route evidence. | TVAL-15; Synthetic evidence only; obtain retention/legal hold/scanning policy; no private object exposed by CMS or CDN. |
| TSP-16 — OTel/redaction/alerts; 1 pd | 4 | TSP-08 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Operator; Ops | Correlation across API/worker/CMS, redacted sensitive fields, synthetic alert and cost/retention review; reduce signal volume, adjust pipeline | TVAL-16; Use synthetic payloads, trace correlation and redaction; actual alerts and operating cost review later. |
| TSP-17 — RDS PITR + CMS/S3/data protection restore; 2–3 pd | 17 | TF-19, US-037, US-043, US-047, US-059, US-060, US-061, US-062 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Operator; Launch | Isolated end-to-end drill, actual RPO/RTO with object/version/outbox recon and safe reopen; revise backup/topology or targets explicitly Restore checkpoint predates recall/staff revoke/deletion/gate pause, hold fail-closed independently, reconcile evidence, uncertain scopes remain hidden, Operator approval and applicable Founder authorization. | TVAL-12, TVAL-17; Test end-to-end staging recovery after material features delivered. RPO 1h/RTO 4h preliminary targets, measure actual and obtain approved target/variance. |
| TSP-18 — Load/accessibility/sizing and staffing; 2–3 pd | 17 | TF-18, US-007, US-046, US-048, US-049, US-050, US-056, US-059, US-060 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Operator; Acceptance/Budget | Representative p95/availability/load and critical-flow accessibility evidence, cost/memory/DB metrics and operational case workload; calibrate targets/scale with founder Include crawler/media load/guarded origin cost, four categories, feed size, privacy aggregation; compare cost forecast to approved stage profile. | TVAL-12, TVAL-16, TVAL-18, TVAL-22; Use representative delivered journeys, staged synthetic data and measured staffing/cost; quantitative targets need approval. |
| TSP-19 — Governance/security integrated threat and acceptance proof; 2–3 pd | 18 | TSP-17, US-003, US-007, US-039, US-046, US-048, US-049, US-050, US-053 | TDD 1.1 §13.2 / TDD 1.3 §13.3; Technical/Legal/Operator; Launch | All critical cross-tenant/guest token/private notes/external redirect, agreement, urgent/suspension/appeal/remedy tests, documented legal policy dependencies; fix before opening Add exact listing/price revision, bulk confirmation stale pointer, stage record deny/pause, recall without order, current eligibility all public/media/SEO/feed and safe case/appeal. | TVAL-04, TVAL-19, TVAL-20, TVAL-23; Run against integrated staging; include recovery, registered as well as guest complaint, and all critical original TDD cases; record legal policy evidence and re-test after failures. |



CSP-CAM (2–3 person-days proposed) and CSP-ENT (1–2 person-days proposed) are retained as future candidate references only (TDD 1.3 §13.4). After local PG/outbox contracts, synthetic concurrent last-slot / monthly entitlement / expiry / retry / cancellation tests jointly before R2 specs; R3 billing, pricing and service remedy need separate approval and evidence. Not TSP-20/21; not part of the R1 work-item graph. No spike result is claimed.

## 7. Dependency verification and advisory execution waves


| Check | Result |
| --- | --- |
| Exact source work item IDs and acceptance/evidence | PASS — 107 IDs (63 US, 24 TF, 19 TSP, 1 candidate); all original title, trace, acceptance and blocker cells unchanged |
| Membership | PASS — 107 distinct members assigned exactly once; 21 slices + 20 singleton evidence units; original 40 mapped once |
| Item DAG | PASS — 107 nodes, 213 direct edges; missing refs 0; self-loop 0; cycles 0 |
| Unit DAG | PASS — 41 nodes, 108 direct unit edges; missing refs 0; self-loop 0; cycles 0 |
| External leave/re-enter path | PASS — 0; full transitive predecessor closure checked for every external dependency and internal member |
| Final acceptance closure | PASS — TF-20 reaches all 106 other items; US-053 link corrected |
| Item and unit waves | 31 item levels, 19 conservative unit levels; advisory, not sprint dates |
| Slice sizes | Maximum 7 members, 1 minimum; no effort estimates |
| Validation/launch/implementation evidence | NOT RUN — structural check only; actual tracker/registry/branch not verified |



Algorithm: parse full original source; verify unique known IDs and one membership; compute item topological levels; check transitive predecessor closure; contract group memberships and validate unit graph independently; reject external path back into same group; compare immutable cells against original after rendering. No real registry changes or spec pins.


| Wave | Unit candidates after verified dependencies and approval |
| --- | --- |
| 1 | TSP-01 |
| 2 | TSP-03, TSP-05, TSP-06, TSP-07, TSP-15 |
| 3 | TSP-02, TSP-08, TSP-13, TSP-14 |
| 4 | R1-FS01, TSP-04, TSP-09, TSP-10, TSP-11, TSP-16 |
| 5 | CSP-SEO, R1-FS02, TSP-12 |
| 6 | R1-FS03 |
| 7 | R1-FS04, R1-FS11, R1-FS15, R1-FS20 |
| 8 | R1-FS05 |
| 9 | R1-FS06, R1-FS08 |
| 10 | R1-FS07 |
| 11 | R1-FS09 |
| 12 | R1-FS10, R1-FS17 |
| 13 | R1-FS12, R1-FS18 |
| 14 | R1-FS13, R1-FS14 |
| 15 | R1-FS16 |
| 16 | R1-FS19 |
| 17 | TSP-17, TSP-18 |
| 18 | TSP-19 |
| 19 | R1-FS21 |



### 7.1 Illustrative major paths (not extra dependency edges)

- Foundation: TSP-01 → TSP-05 → TSP-13 → FS01 → FS02 → FS03. Other relevant design spikes run when their own prerequisites are satisfied.
- Brand/catalogue: FS03 → FS04 → FS05 → FS06 → FS07 → FS09 → FS10. FS08 (CMS draft) also precedes FS09; FS11 precedes producer features.
- Consumer value: FS10 + FS11 + FS08/09 → FS12; FS13 and FS14 follow FS12; FS15 independently follows shared foundation/operations, then FS16 uses existing discovery/relationship contracts.
- Governance: FS05/09 & FS15 → FS17 → FS18 (also FS10). FS19 requires metrics from actual producer features and governance reports; this prevents dashboard dependency from flowing back to producers.
- AWS and recovery: FS20 can run separately after FS01/03, TSP-12 and cost approval. TSP-17 after material features, with TSP-18 and TSP-19 proving integrated readiness, before FS21; all applicable launch gates remain unapproved.

The complete direct graph is in §§3–6. Numbering is stable proposal identity, not sequential execution order. Wave progression is a conservative whole-unit ordering, not a commitment to wait all previous waves or proof of staffing capacity.

## 8. Traceability and migration map
### 8.1 Revision 2.0 → Revision 2.1 slice mapping

All 40 former slice IDs map one-to-one to one destination (many former slices can share destination); no unrelated reuse. Original slice exit criteria preserved as review floor in addition to original per-item criteria; references inside these historical cells refer to Revision 2.0 IDs. Old slice IDs are historical aliases only; do not create duplicate tracker items.


| Original slice / objective | New slice | Original members | Original integrated exit (historical wording) |
| --- | --- | --- | --- |
| R1-S01 — Repo & quality foundation | R1-FS01 | TF-01, TF-17 | Single reproducible local scaffold and first mandatory CI checkpoint; no product feature or cloud spend. |
| R1-S02 — Business module & persistence foundation | R1-FS01 | TF-02, TF-03 | Module boundaries and real-PG migration/invariant tests on local fixtures. |
| R1-S03 — API contract & application shells | R1-FS01 | TF-04, TF-05 | One generated contract through public/admin/roaster shells; baseline typed, accessible error paths. |
| R1-S04 — Secure identity & operator access | R1-FS02 | TF-06, US-004 | End-to-end admin sign-in/out, privileged MFA and secure session; tenant authorization comes in S07. |
| R1-S05 — Audit and telemetry foundation | R1-FS02 | TF-14 | Shared append and redaction contract usable by governed changes before product actions; no raw audit feed. |
| R1-S06 — Durable worker, outbox & notices | R1-FS03 | TF-09, TF-10, TF-13 | One crash/retry/notice loop with isolated sandbox; no business workflow authority. |
| R1-S07 — Invited brand activation & tenant boundary | R1-FS04 | TF-07, US-008, US-005 | Operator/owner synthetic scoped invite and MFA, wrong tenant/replay denied; real onboarding L2 and approved scope. |
| R1-S08 — Staff delegation & revocation | R1-FS04 | US-006, US-007 | Owner grants bounded capability and revokes active permissions; sensitive staff MFA. |
| R1-S09 — Verification submission & agreement evidence | R1-FS05 | TF-08, US-009, US-010 | Private files and versioned agreement recorded, owner authorized; no publication or bank instructions. |
| R1-S10 — Verification review, verified profile & channel | R1-FS05 | US-011, US-014, US-012, US-013 | Review/correction cycle, approved public-safe projection and verified channel version; not public UI yet. |
| R1-S11 — Multi-category taxonomy, draft & taste | R1-FS06 | US-015, US-016, US-018 | Four approved dictionary categories and typed draft, no public draft. |
| R1-S12 — Draft variants, price & initial availability | R1-FS06 | US-017, US-019 | Valid category variant and price, no quantity; live changes in S40. |
| R1-S13 — CMS and branded storefront draft | R1-FS08 | TF-11, US-021, US-022 | Scoped theme/block editing and private preview with version contract; no public publication. |
| R1-S14 — Authoritative visibility & enforcement | R1-FS09 | TF-12, US-032, US-033 | Exact approved composition restrictions, stale and suspend races, brand/product restriction actions. |
| R1-S15 — Content moderation & warning history | R1-FS09 | US-035, US-034 | Authorized suppression and proportionate warnings, independent history/notice, no financial penalty. |
| R1-S16 — Public product detail & verified outbound | R1-FS12 | US-029, US-030 | Eligible acknowledged+confirmed product view, safe external link, valid minimal intent or coverage gap. |
| R1-S17 — Storefront publish & public profile | R1-FS12 | US-023, US-024 | Exact-version self-publication and guest storefront with current eligible refs; no draft or private data. |
| R1-S18 — Category/taste search & filters | R1-FS13 | TF-15, US-027, US-028 | Eligible Thai/English search and category-aware facets, no paid rank. |
| R1-S19 — Editorial & curated brand/category discovery | R1-FS14 | US-025, US-026, US-031 | Organic editorials/featured references current eligible; no paid placements. |
| R1-S20 — Consumer account lifecycle | R1-FS15 | US-001, US-003, US-002 | Registration/email, sign-in/out and safe recovery; guests browse independently. |
| R1-S21 — Favorites, Follow & saved lists | R1-FS16 | US-045, US-044, US-046 | Own relationships and no identity disclosure; producer events defined before use. |
| R1-S22 — Complaint intake & triage | R1-FS17 | US-038, US-040, US-039 | Guest verified tracking and registered intake, broad non-order scope, urgency and privacy. |
| R1-S23 — Case investigation, outcome & SLA | R1-FS17 | US-041, US-042, US-043 | Operator communication, evidence, decision and actual remedy separate; escalation/closure preserve history. |
| R1-S24 — Appeal & reinstatement | R1-FS18 | US-036, US-037 | Dispute appeal decision, resource-owned enforcement execution/ack; independent restrictions persist. |
| R1-S25 — Qualified engagement aggregation | R1-FS19 | TF-23, US-047 | TF-23 and US-047 consume actual permitted committed sources; known fixture reconciliation, no guest assumption or sales. |
| R1-S26 — Brand & platform aggregate dashboards | R1-FS19 | US-048, US-049 | Own-brand and operator reports, metric coverage, governance and privacy, no raw identities or inferred sales. |
| R1-S27 — Unified action queue & failure handling | R1-FS18 | US-050 | Read-only operational projection, owner-module deep links and degraded/failure visibility. |
| R1-S28 — Cost-approved AWS staging | R1-FS20 | TF-18 | Deploy isolated synthetic staging only after profile/cost approval; route security and migration smoke. |
| R1-S29 — Governance-safe recovery foundation | R1-FS20 | TF-19 | Fail-closed independent hold, post-checkpoint reconciliation runbook, isolated rehearsal. |
| R1-S30 — Final release controls & gated handoff | R1-FS21 | TF-20 | Integrate final proof from TSP-17/18/19; no new runtime gate contract; founder/legal/budget actual approvals separate. |
| R1-S31 — Independent listing review & correction | R1-FS07 | US-051, US-052, US-053 | Submission, operator approved immutable revision and correction; no automatic public activation. |
| R1-S32 — Approved publication & version-bound freshness | R1-FS10 | US-020, US-054, US-055 | Exact acknowledgement, per-revision confirm and stale hiding; first-public checks not cyclic. |
| R1-S33 — SEO, canonical and shareable pages | R1-FS14 | TF-24, US-060 | Guarded eligible SEO metadata/sitemap/redirect and shareable truthful public pages. |
| R1-S34 — Brand updates, restock & Following Feed | R1-FS16 | US-058, US-059 | Eligible historical activity and current availability, chronological query-time follow feed; no edit bump. |
| R1-S35 — Related Products & New Releases | R1-FS13 | US-056, US-057 | Contextual eligible related products, first-published ordering and current state. |
| R1-S36 — Safety take-down & recall coordination | R1-FS18 | US-061 | Urgent product suppression all surfaces, evidence/notice and legitimate recourse without internal order data. |
| R1-S37 — Stage capability controls & Operator approval | R1-FS03 | TF-22, US-062 | Explicit gate record/authority, scoped pause and safe complaint/appeal; no actual activation. |
| R1-S38 — Marketing event contract foundation | R1-FS11 | TF-16 | Privacy-approved event contract and synthetic ingestion first; all producers use it, no dashboard dependency. |
| R1-S39 — Governed media delivery foundation | R1-FS09 | TF-21 | Private controlled origin and current authoritative asset route, no bypass; independent CSP-SEO evidence. |
| R1-S40 — Approved commercial changes | R1-FS10 | US-063 | Whitelisted version-bound live price/availability, no draft/freshness/enforcement bypass. |



### 8.2 Historical title and ID trace from Revision 2.0
| Historical ID | Prior plan title | Current proposed title |
| --- | --- | --- |
| TF-16 | Usage Events & Analytics Aggregation | First-party Usage Event & Qualified Metric Contract Foundation |
| US-005 | Roaster Owner Account Activation | Brand Owner Account Activation |
| US-006 | Roaster Staff Invitation & Delegated Permissions | Brand Staff Invitation & Delegated Permissions |
| US-008 | Operator Invites Roaster | Operator Invites Brand |
| US-009 | Roaster Submits Business Profile & Verification Evidence | Brand Submits Business Profile & Verification Evidence |
| US-010 | Roaster Accepts Versioned Seller Agreement | Brand Accepts Versioned Seller Agreement |
| US-011 | Operator Reviews & Approves Roaster | Operator Reviews & Approves Brand |
| US-012 | Roaster Corrects Rejected Verification Information | Brand Corrects Rejected Verification Information |
| US-015 | Operator Manages Coffee Taxonomy | Operator Manages Category Taxonomy |
| US-016 | Roaster Creates & Edits Coffee Product | Brand Creates & Edits Product |
| US-017 | Roaster Manages Product Variants & Prices | Brand Manages Product Variants & Prices |
| US-018 | Roaster Classifies Coffee Taste Profile | Brand Classifies Product Taste Profile |
| US-019 | Roaster Manages Product Availability | Brand Manages Product Availability |
| US-020 | Roaster Publishes & Unpublishes Product | Brand Publishes & Unpublishes Product |
| US-021 | Roaster Customizes Storefront Theme | Brand Customizes Storefront Theme |
| US-022 | Roaster Manages Storefront Content Blocks | Brand Manages Storefront Content Blocks |
| US-023 | Roaster Previews & Publishes Storefront | Brand Previews & Publishes Storefront |
| US-024 | Consumer Views Public Roaster Storefront | Consumer Views Public Brand Storefront |
| US-026 | Operator Manages Featured Coffee, Roasters & Collections | Operator Manages Featured Products, Brands & Collections |
| US-027 | Consumer Discovers Coffee by Taste | Consumer Discovers Products by Taste |
| US-028 | Consumer Searches & Filters Coffee | Consumer Searches & Filters Products |
| US-029 | Consumer Views Coffee Product Details | Consumer Views Product Details |
| US-031 | Consumer Discovers Roasters & Editorial Collections | Consumer Discovers Brands & Editorial Collections |
| US-036 | Roaster Submits Enforcement Appeal | Brand Submits Enforcement Appeal |
| US-044 | Consumer Favorites Coffee | Consumer Favorites Product |
| US-045 | Consumer Follows Roaster | Consumer Follows Brand |
| US-046 | Consumer Views & Manages Saved Coffee and Roasters | Consumer Views & Manages Saved Products and Brands |
| US-047 | Platform Measures Consumer Engagement & External Purchase Intent | Operator Measures Qualified Consumer–Brand Engagement & External Intent |
| US-048 | Roaster Views Own Aggregate Performance Dashboard | Brand Views Own Aggregate Performance Dashboard |

All other prior titles retained. Historical US-020 and TF-16 moves were recorded in Revision 2.0 §1.2. All 107 work item IDs remain unchanged. Revision 2.0 slice IDs are historical aliases mapped in §8.1; confirm migration and registry mapping before any tracker change.

## 9. Requirements, validation and launch control
### 9.1 Feature coverage — new slice mapping

These slice references are navigation aids derived from preserved source trace and the old coverage table, not new requirements. FEAT/JRN/BRD/TDD/rule/decision IDs are unchanged.


| R1 feature | Primary new slices | Boundary |
| --- | --- | --- |
| FEAT-01/14 | R1-FS02, R1-FS03, R1-FS04, R1-FS05, R1-FS09, R1-FS17, R1-FS18 | Brand verification/staff and governance, not paid membership |
| FEAT-02 | R1-FS08, R1-FS09, R1-FS12, R1-FS14 | Storefront/theme and content approval |
| FEAT-03 | R1-FS06, R1-FS07, R1-FS10, R1-FS18 | Common + typed category attributes, approval/availability/freshness |
| FEAT-04 | R1-FS12, R1-FS13 | Organic search, category/taste, related and verified external channel |
| FEAT-08 | R1-FS17, R1-FS18 | All complaints, independent remedy and recourse; no platform payout |
| FEAT-11 | R1-FS15, R1-FS16 | Free personal features; no profile inference |
| FEAT-16 | R1-FS11, R1-FS19 | Basic analytics, monthly qualified pairs; raw/coverage separate, producer items in applicable slices |
| FEAT-17 | R1-FS09, R1-FS13, R1-FS14, R1-FS16 | Organic editorial, SEO, feed and new releases |
| Cross-feature | R1-FS01, R1-FS02, R1-FS03, R1-FS20, R1-FS21 | Identity, infra, release, stage gates |
| FEAT-05–07/09–10/12–13/15/18–19 | Not in R1 runtime scope | Retain deferred/superseded/R2–R3 status; no activation |



JRN-01–08 and BR-R1-01–19 remain unchanged; JRN-06/08 future marketing/payment portions are not activated. SR-PV01–08 overlays still apply: composition/freshness FS07/09/10; recovery FS20/TSP-17; stage FS03; metric FS11/19; current feed FS16; category dictionary FS06/TSP-06; media FS09/CSP-SEO. All source rows and validation statuses unchanged.

### 9.2 Original blocker register and gates (retained for exact trace)
Historical Sxx references below are Revision 2.0; resolve via §8.1, and use §3.1 and preserved per-item blocker cells for current navigation. No register is duplicated as live state.
| Blocking point | Open evidence / dependency | Owner role proposed | Impacted work |
| --- | --- | --- | --- |
| Before any execution | L0 internal authorization, owner and timebox; synthetic-only local data | Founder/Technical | TSP-01 and every executable unit |
| Before environment/stack pin | Runtime/support/upgrade & packages, license; CI/tooling proof | Technical/Founder | TSP-01/05/13 → S01; TVAL-01/14, BRD-VAL-08 |
| Before affected seller/catalogue specs | Four-category minimum dictionary, required fields/claims evidence, safe edit classification, exact variants, approved-version and freshness/threshold policies; not guessed 30/60 | Product/Legal/Operator/Technical | BRD-VAL-02/03, VAL-54/59/64; TSP-02/04/06/08; S09–14, S31/32/40 |
| Before visibility/media/SEO specs and public delivery | Exact acknowledged revision, current scope/restrictions, cache/media origin proof, canonical/index rules, fail closed; fallback re-test | Technical/Operator | TSP-02/04/15, CSP-SEO; TVAL-05/18/21; S14/33/39 |
| Before telemetry implementation collecting actual identity | Permitted event schema, monthly timezone/window, bot/self duplicate validity, lawful guest basis/retention, coverage & deletion, no identity export | Founder/Legal/Technical | BRD-VAL-05, VAL-62, TVAL-10/22, TSP-09; S38 then producers and S25/26 |
| Before real identity/onboarding/public activity | Written applicable terms, legal/data/food/claims/IP, agreement, retention and authorization scope; explicit stage records; no personal data in prototypes | Founder/Legal/Operator | L1/L2; S04/07–14/22/37 and all public surfaces |
| Before complaint/appeal/recall operational acceptance | Evidence completeness, business-day calendar, urgency, lawful disclosure, appeal/recourse and coverage/staffing; 3-day targets subject to approved operating rules | Operator/Legal | BRD-VAL-04/06, VAL-53/57; S22–24/27/36, TSP-19 |
| Before real cloud provision | Stage topology, cost model, approved cash/time ceiling, acceptable region/processors | Founder/Technical/Legal | TSP-11/12/18, S28; Pilot Budget and Financial Risk |
| Before safe reopen / preview / public beta | Integrated tests, independent recovery hold and reconcile, actual restore RPO/RTO proof (targets 1h/4h proposed), governed scope and operator approval, pilot/legal readiness | Founder/Technical/Legal/Operator | TSP-17/18/19, S29/30; all applicable gates |

All VAL-01–65, BRD-VAL-01–08, TVAL-01–25, TSP-01–19 and candidate spike evidence remain in the source registers. This is a blocker index, not a duplicate register; consult current source blocking point and owner, do not close a validation by accepting this plan.

### 9.3 Launch gates (all remain unapproved)

| Gate | Effect on this plan |
| --- | --- |
| L0 | Internal synthetic-only activity after explicit work authorization; no real data or launch. |
| L1 | Public discovery, visitor data and content/claims/complaint obligations; approval before applicable activity. |
| L2 | Actual onboarding/contracting/verification and brand/listing publication; applicable reviewed documents before actual data collection. |
| L3-M | Free or paid Campaign activity (R2+); out of R1. R1 organic content remains subject to applicable L1/L2 rules. |
| L3-C / Payment | Commerce separately deferred and blocking; no order or funds flow; not prerequisite for L4. |
| L4 | Paid marketing membership/package and own service billing/remedy, R3; gated independently of commerce. |
| Financial Risk | Approve abuse/operating contingency and own service obligations; no seller reserve/exposure engine. |
| Pilot Budget | Explicit Founder cash/time ceiling before spend, cohort and decision thresholds, 30-day review and stop-loss. |
| Governance Readiness / software acceptance | Demonstrated moderation, enforcement/appeal/recall, safe access, operational staffing, critical regression, restore and restricted capability controls. Separate from market outcome validation. |

## 10. Recommended next work

**Next independently executable candidate: TSP-01** — only zero-item-predecessor node. First verify L0/synthetic scope authorization, owner, proposed 1–2 person-day cap, source revision and current registry/branch. No actual compatibility claimed. If blocked, seek decision on runtime/upgrade alternative; do not approve consumer design. After TSP-01, TSP-03, 05, 06, 07 and 15 may be investigated separately when authorized.
 
**First integrated candidate: R1-FS01** (TF-01, TF-17, TF-02, TF-03, TF-04, TF-05, in topological order as shown in §3). Required accepted design evidence: TSP-01, TSP-05 and TSP-13 (TSP-05 is upstream of TSP-13). Before unified spec approval also verify owner/registry alignment, approved stack/CI policy, TVAL and L0 blockers; no implementation until approved spec/chunks and human authorization. No actual next-to-implement or delivered status verified. 
Suggested spec request after these prerequisites: “ใช้ cp-to-spec วาง Unified Spec สำหรับ R1-FS01 ตาม Revision 2.1, BRD/TDD 1.3; รักษา TF-01/02/03/04/05/17 และ evidence TSP-01/05/13; ตรวจ blockers/approved membership ก่อน spec approval; แบ่ง verified implementation chunks ไม่เขียน code ไม่อนุมัติ launch.”

## 11. Review disposition

- Revision 2.0 input matched prior saved hash; all 107 IDs, titles/trace/acceptance/blockers retained; no item renumber or scope creep. Proposed 21 feature slices + 20 independent evidence units. One explicit added direct edge; structural checks passed.
- This is a new draft replan snapshot; no existing plan or registry overwritten. No tracker published, no approved source revision or pin modified, no source BRD/TDD/PRODUCT/ARCHITECTURE edits; no validation closed, no claim of spike result or implementation/launch approval.
- Review remaining grouping trade-offs, proposed added edge, actual approved work state and source decisions before any implementation. Reconcile authoritative registry membership and existing shared specs with human owner when permitted; never create duplicate live dependency sources.

