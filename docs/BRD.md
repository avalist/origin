# Coffee Collective — Business Requirements Document

**Revision:** 1.3 | **Status:** Draft for Founder Review | **Date:** 2026-12-27  
**Release 1:** Discovery Foundation | **Owner:** Founder  
**Mode:** cp-product-design — Detailed Design, incremental refinement from BRD 1.2 (previously rebased from 1.1).  
**Authority:** PRODUCT 0.7 and ARCHITECTURE 0.6, confirmed PD-01–28, AP-D01–10, BRD-PD01–10 and SR-PD01–06. Founder direction is confirmed; formal BRD/TDD sign-off, budget, legal evidence, implementation and launch approval are not granted. No approved commercial proposal exists; prior cp-pm skip is not approval.

## 1. Objectives, sources and final discovery review

The product is shifting from coffee commerce to a Thai-first discovery and marketing platform for independent Coffee, Tea, Matcha and Craft Chocolate brands. R1 proves audience discovery, repeat engagement, brand activation and measurable external purchase intent, not order volume. Consumer access remains free. Build the useful always-on organic experience before marketing inventory or paid service. Seller-reported Facebook dependence is qualitative input, not validated market evidence.

Source precedence: active PRODUCT 0.7 and ARCHITECTURE 0.6, then confirmed BRD-PD01–10 and SR-PD01–06 for R1 detail; retain unaffected BRD-D01–25. BRD 1.1 and PRODUCT 0.6 historical appendix preserve rationale only; conflicting former R2 commerce, five-roaster and order quota rules are not active. SR-TD01's original 0.5 pin remains historical for BRD/TDD 1.1; this is a proposed successor, not automatic repinning of TDD. Source identity and revision check in §15.

**Final discovery decision:** no unresolved founder-level business direction prevents drafting R1. Questions that affect specification readiness and real-world activation remain open in §§9–10. The choices confirmed by founder are not evidence that legal, affordability, demand, feasibility or acceptance tests pass. All unapproved concrete values/examples are labeled proposed; do not convert them into automatic platform policies.

| Outcome | R1 observable value |
|---|---|
| Consumer | Discover relevant products across categories, browse without registration, learn, revisit favorites and following feed; reach the brands' external channels |
| Brand | Establish verified presence, publish accurate products, share pages, announce new releases/restocks and view aggregate interest |
| Operator | Govern identity, listings, claims, safety, complaint and appeal actions; measure pilot and workload |
| Founder | Evidence for marketing value and future subscription; controlled costs and decision to graduate, iterate or pause |

## 2. Scope, release boundaries and variance

| Stage | Committed direction for design | Not in this BRD's implementable R1 scope |
|---|---|---|
| R1 Discovery Foundation | Invitation-only pilot approximately 12 brands across four categories; organic discovery, governance, retention and basic reporting; gated private preview then public beta | No campaign/runtime entitlement or billing, no commerce |
| R2 Marketing Pilot | Free manual membership entitlement, one standard campaign request/month subject to capacity and separate approval, reserved inventory, contextual rotation, sponsored label, campaign attribution | Campaign rules decided 2027-01-01 in the [Release 2 campaign stories](plans/release-2-business-stories.md), without membership or rotation at first. Otherwise future detailed BRD; no collection or guaranteed impression |
| R3 Paid Membership Pilot | Manual own-service billing, one membership and optional campaign packages, voluntary renewal/cancellation, limited profile and service remedies | Future detailed BRD; no automated charge |
| R4/R5 | Automation/audience expansion candidates | Separate approval; no automatic schedule |
| Deferred | Internal order, direct transfer/slips/payees, PSP, tracking; consumer paid, personalization, partner benefits | No assigned commerce release; L3-C/Payment if revived; FEAT-15 permanently superseded |

Business MVP = R1–R3; R1 independent of R2/R3 and L3-C. R1 eligibility uses approval, publishing, pilot participation and enforcement, not paid membership. No consumer fee, wallet, merchandise custody, platform seller-default compensation/reserve/exposure limit, stock quantity, reviews, reorders, UGC community, chat/social comments, newsletter, AI recommendation, automated ad auction or paid boosts. External seller controls purchase/delivery. Platform's independent liability and consumer rights are not waived.

### 2.1 Canonical feature catalogue (PRODUCT 0.7 / ARCHITECTURE 0.6 trace)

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

R1 detail covers all nine included identifiers (FEAT-01/02/03/04/08/11/14/16/17), with 08/14/16 limited to R1 portions. FEAT-09/18/19 future service boundaries only. FEAT-05/06/07/10/12/13 deferred or optional later; FEAT-15 superseded. Editorial formerly under FEAT-02/04 is now traced also to FEAT-17; no duplicate capability. Rule-based related products is discovery, not FEAT-12 personal profiling.

### 2.2 Incremental scope variance register

Historical SV-01–08 stay canonical in TDD 1.1 §12.4; no change to that file or reuse of its former commerce assumptions. They cover release deferral, expanded R1 stories, governance, AWS, cache, DB/module naming, numerical NFRs and approval respectively. Current draft changes below are founder-confirmed directions against PRODUCT 0.7, not claims of approved cost or scope against a signed proposal.

| Change | Classification against BRD 1.1 | Source / impact |
|---|---|---|
| Multi-category brand and catalogue | Scope expansion confirmed in pivot; new category-specific attributes, taxonomies, UX and validation | PD-02; AP-D02; BRD-PD01/06; FEAT-01–04 |
| Listing review and freshness (approval of every listing removed 2026-12-31) | Expanded governance, version and validity rules; retains brand self-publishing within eligible boundaries | PD-22/25; AP-D08; BRD-PD02/07/08; FEAT-03/14 |
| Related products, SEO, sharing, new releases and following feed | Expanded organic discovery and retention, not personalization | PD-13/14, BRD-PD03/04/09; FEAT-04/11/17 |
| Qualified-pair baseline and sources | Expanded measurement and privacy; not conversion attribution | PD-26, BRD-PD05/10; FEAT-16 |
| Pilot cohort and cadence | Five-roaster basis superseded by approximately 12 brands / four categories and 30-day review | PD-11/19/27; budget/cap/thresholds open |
| Marketing revenue and legal gate split | Strategic reallocation R2/R3; commerce deferred without date; no new R1 paid capability | PD-03–05/07–12/15–25; FEAT-09/18/19; L3-M/C |
| Product/advertising, safety and IP controls | Refinement of governance from newer legal baseline | LG-D07–11; VAL-54–59; launch checklist pending |
| Unchanged identity, portal, complaint/appeal and operational basics | Retained, terminology updated; privileged MFA, ownership and queue remain | BRD-D02/06/07/08/16–23, SR-TD03/05 |

Any additional material feature, new legal mandate or scope/cost change requires founder decision and cp-pm impact review before commitment. No story or implementation plan in this BRD.

## 3. Actors, permissions and terminology

| Actor | Allowed | Prohibited / exception |
|---|---|---|
| Guest | Browse/search, share, external links, guest complaint, verify email and securely track own case | No personal lists/feed or other people's cases |
| Registered consumer | Guest capabilities plus own favorite/follow/feed and own complaints | No other accounts' personal data; no paid feature |
| Brand Owner (historical Roaster Owner; SellerId unchanged conceptually) | Own identity/external channels, agreement, catalogue/storefront, invite staff, permissions, own cases/appeal and aggregate reports | No self-verification of the brand, no passing its own reviews and no governance override; no other brands |
| Brand Staff | Own brand actions only within delegated capability | Owner-only agreement/permission/ownership actions excluded pending final matrix; private evidence requires explicit capability and MFA |
| Operator | Invite, verify, approve/review listing, taxonomy/editorial, urgent moderation, complaints, appeal decisions, action queue and aggregate reporting | No unlogged overrides or unnecessary evidence disclosure; decisions separate from executing restriction |

Mandatory MFA for Operator, Brand Owner and staff with sensitive capabilities (SR-TD05); no sensitive access absent verified MFA. Invalid/expired invitations, revoked staff and unauthorized requests denied. Suspension/termination does not remove authorized case/appeal access or obligations. Recovery, owner transfer, permission granularity and operational separation of roles require BRD-VAL-01.

Terminology: brand = historically seller/roaster; product listing = versioned public facts and variants, not sale contract; available = seller-declared, not live inventory; verified badge = review of the information that the brand gave, not proof of identity or location and not a product/seller guarantee (changed 2026-12-31); external link = channel that the seller added, not checked for ownership and not transaction integration; editorial feature = organic operator selection, not sponsored; qualified pair = privacy-permitted unique consumer–brand engagement in a monthly window; complaint closure ≠ remedy fulfillment.

## 4. Shared business rules

### 4.1 Canonical product rules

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

PR-01–07 retained: brand reviewed by an operator, documents optional (changed 2026-12-31) (payee deferred); preserve obligations on suspension; slip vs actual receipt deferred; independent complaint access; proof/no duplicate remedy; transparency; periodic review. Marketing rules preserved below; R1 implements only eligibility/organic/non-guarantee principles, not Campaign workflow.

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

### 4.2 Detailed R1 rules (stable IDs, revised in place)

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
| BR-R1-13 | A published listing stays up until the brand takes it down. After 90 days without a sign-in by the brand, all its listings are hidden until someone who manages products confirms that the information is current. Confirming never publishes a version or bypasses a review or restriction (changed 2026-12-31, [R1-FS10 §3](specs/slice-r1-fs10.md)) | BRD-PD08; VAL-64; SR-PD02 |
| BR-R1-14 | Organic result relevance independent of money; contextual category/taste related products only; no personalized profiling | PD-09; BRD-PD03 |
| BR-R1-15 | Eligible public products, category and brand pages shareable/indexable; draft/private/ineligible content excluded from all delivery including metadata/assets | PD-13; AP-D03/08; SR-PD06 |
| BR-R1-16 | Chronological new release/restock/update activity, immutable original occurrence; current eligible product and availability for rendered view; no misleading CTA, edit bump, community/chat | BRD-PD04/09; SR-PD05 |
| BR-R1-17 | Canonical R1 (BRD 1.2 §6 FEAT-16) monthly distinct permitted consumer–brand pair from valid favorite addition, follow addition or outbound click; views/raw metrics separate; guest dedup subject to privacy approval | PD-26; BRD-PD05/10; SR-PD05 |
| BR-R1-18 | No inference of sales, guarantee of traffic or conversion; raw metrics and qualified pairs labeled by window, validity, coverage and cohort | PD-06/26/27; SR-PD05 |
| BR-R1-19 | Urgent product safety take-down and recall coordination via existing workflows; no assumption of external purchaser identity | LG-D10; VAL-57; SR-PD03 |

BR-R1-01–19 remain stable identifiers. SR-PD01–06 refine BR-R1-01/08/10/11/12/13/15/16/17/18/19; additional business policy detail remains open. No new feature or commercial scope.

## 5. Journeys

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

R1 adaptations: JRN-01 requires L2 before actual seller data; invited owner → submit business details, terms and any documents → brand approval → independent listing review. JRN-02 approved brand drafts storefront/product → validation and listing decision → exact eligible publish → share → maintain freshness; rejection/correction does not expose draft. JRN-03 guest discovers → detail → external disclaimer/verified destination → intent metric only; ineligible destination blocks safely. JRN-05 guest/consumer complaint including no-order cases → triage/urgent action → evidence and seller response → decision → separate remedy and enforcement → appeal/closure as applicable. JRN-07 discover → authenticate for save/follow → profile/list/feed and new releases → return; unfollow/removal works even if restricted content disappears. JRN-04 deferred; JRN-06 R2/R3 (R1 free pilot participation only, not entitlement), JRN-08 R2/R3 only.

## 6. Detailed R1 product requirements

All acceptance conditions are observable requirements for later testing, not passed tests. Exact policy gaps in §9 block affected specs/launch. Where proposed state/field names are used, final wording and semantics must be validated; no physical data schema, endpoints or implementation chunks are defined.

### Foundation — Identity and access
**Source:** BRD-D02/06/07/16/22/23; SR-TD05; ARCH §8; BR-R1-02/04.  
**Outcome/actors:** Guest can discover; authenticated consumer personal actions; invited owner and authorized staff act for one brand; Operator restricted.
- Trigger: consumer requests personal action or receives verified case access; owner accepts invitation; owner adds/revokes staff. Verify required account/contact and MFA; grant only intended role and brand. Brand owner/staff are not platform operators.
- Exceptions: expired/used/revoked invite, unverifiable email, disabled session, missing MFA, expired guest tracking, staff removal and unauthorized brand access all deny without exposing private data. Preserve case access where independently authorized; no shared seller login.
- Logical data: account/contact verification, invitation and status, organization membership, capabilities, MFA and revocation/audit facts. Recovery and owner transfer pending.
- Acceptance: guest has full eligible browsing; favorite/follow requires own account; one brand cannot access another's data or private media; revoked staff and non-MFA privileged session denied, including direct requests; verified guest sees only own case.

### FEAT-01 — Brand onboarding and verification
**Sources:** D03/16/27/29, LG-D07/08, PD-02/11/22, BRD-D03/06/07/24; ARCH §§4/8/10; JRN-01.
- Operator invites approximately 12 brands across 4 categories within separately approved budget, not open signup. Before actual seller data, applicable L2/privacy/security approved. Owner accepts invite, submits legal entity/owner identity, location/premises and real social/web/contact channels, confirms content rights and accepts versioned seller agreement. Identity, premises and food permit documents are optional, and their expiry is not tracked (changed 2026-12-31). Operator reviews details and scope; approve/request correction/reject with reason, and can ask for a document through a correction; recheck material changes. An approval has no end date and lasts until an operator withdraws it (changed 2026-12-31).
- Brand approval authorizes eligible participation only. A brand may offer more than one category within its approved scope; product listing review is independent. Badge says that the brand's own information was reviewed and when, and that this confirms no identity or location (changed 2026-12-31); no product quality, regulatory certification or refund guarantee. Private legal documents not published. Bank/payee/slip checks deferred L3-C.
- States: Invited, Submitted, Under Review, Correction Required, Approved, Rejected (proposed names); agreement validity and restriction independent. Verified channel changes remain unverified until reviewed; no arbitrary link bypass, remove invalid link promptly. If brand loses required eligibility, suppress affected capabilities/public content; maintain case access.
- Logical data: brand identity/display name, owner membership, verification scope, reference to any documents, official links, reviewed public fields, agreement version/time, decision/reason/audit.
- Acceptance: uninvited/unapproved brand not public; business details, content rights confirmation and accepted agreement required, documents optional (changed 2026-12-31); approval does not approve any listing; only approved public fields and verified current links visible; cross-brand access denied; changed/invalid link cannot be displayed as verified. Documents that the law requires, badge, channel ownership proof/recheck and business classification pending BRD-VAL-02/VAL-54/59.

### FEAT-02 — Brand storefront and content
**Sources:** BRD-D03/08/15, PD-06/13/17/25, AP-D03/08, SR-TD02; ARCH §§4–5; JRN-02.
- Approved owner/delegated staff chooses a ready-made template and colors, sets logo/banner and greeting, fills in or hides predefined parts (story, media, product selection, verified contacts, announcement), sees the page while editing, and publishes an eligible version. Platform defines block inventory (hero/story/gallery/selection/contact illustrative). Non-compliance-sensitive eligible content may self-publish; claims/rights and listing changes governed by reviewed material-edit policy. Operator moderates after publication; independent product/brand restrictions constrain each embedded reference.
- Draft, preview, pending/acknowledged publication and suppressed state distinct; incomplete/unsafe content blocked. Publishing must correspond to exact eligible version, not mutable draft; no public preview or fallback to unapproved content. If publishing integration fails, show last still eligible version or hide, never claim success prematurely.
- Logical data: brand/theme, block content/order, media rights, content revision/publication acknowledgement, governance flags. Limited profile after paid expiry is future R3, not an R1 membership state.
- Acceptance: independent themes and content for two brands; preview private; publish acknowledged version only; suspended item absent including in featured block/direct/share; seller cannot override restriction; inaccessible content fails closed. No arbitrary page builder, paid promotion or unrestricted CMS access.

### FEAT-03 — Multi-category catalogue, variants, approval and freshness
**Sources:** BRD-D09/10/11/14, BRD-PD01/02/03/06/07/08, PD-02/22/25, AP-D02/08, LG-D07/10; ARCH §4; JRN-02/05.
**Common logical data:** brand, product title/slug, category, description/images and rights, taste grouping/tags/notes where applicable, variants and displayed price, availability, approved revision, approval/validity and publication, confirmation time + confirmed revision reference, restrictions. One product has multiple variants (weight/format/grind where applicable); no quantity or stock ledger. Category is selected from four supported classes per product; brand can offer several. Operator owns governed taxonomy; schema defined by system, not ad hoc per seller. Seller selects standardized values with free-text tasting notes; notes do not silently create filter values or evade claims review.
| Category | Illustrative category-specific fields — not final mandatory schema |
|---|---|
| Coffee | origin, process, roast level, format/grind |
| Tea | tea type, origin, processing, format |
| Matcha | origin, grade/use (review permissible labeling), format |
| Craft Chocolate | cacao origin, percentage, chocolate type |
Four primary taste groups สดชื่น, หอมหวาน, นุ่มนวล, เข้มข้น; multiple selected where applicable, one primary among selected. Category-specific tags complement groups; do not force inappropriate roast/coffee taxonomy. Required fields, allowed values, synonyms, units, category/taste mapping and label/claim evidence need approved dictionary and policy. Validate positive valid price/weight where applicable, required evidence/fields, selected primary membership and category compatibility. Price/rounding, filter and variant availability rules pending.
**Normal flow:** eligible owner/staff creates draft → category validation → publishes the exact version at once → maintains availability/freshness. The brand's first listing, a listing after an open or failed review, and any listing an operator selects go to review: the operator passes or refuses the exact version, and it is hidden until it passes. Changes to claims, category or labels are not reviewed by themselves (changed 2026-12-31; whether real listings need more stays open in BRD-VAL-02/03 and VAL-54/59). Non-sensitive price/availability updates self-managed only within approved policy and cannot accidentally expose pending sensitive fields. External channels follow BR-R1-06. Taxonomy retirement/version change must not silently invalidate or misrepresent approved listing; affected records reviewed/mapped or hidden if unverified.
**Public composition (SR-PD01):** Public title, description, category, approved variant structure, claims, tasting notes, images and other review-sensitive facts are sourced from the exact acknowledged published listing revision (called Approved Listing Revision before 2026-12-31), regardless of whether they are common fields or category-specific fields. A stable ProductId/brand association is not a mutable public content source. The only independently editable public facts are reviewed non-sensitive whitelist fields, such as permitted price and availability, bound to that approved revision and variant identity. No direct reading mutable draft/common-field text into public cards, detail, SEO, media, related results or feed. Verify compatibility with the current published version; changes outside the whitelist need a new published version. Price/availability edits never publish a draft.

**Minimum viable category dictionary (SR-PD06 / SR-PV07):** Before the dependent Catalogue/Product Approval spec, approve for all four categories the required/optional attributes, allowed types/values/units, taxonomy/taste mapping, variant shape, sensitive-field whitelist/review matrix and applicable food/claims/evidence/expiry policy. Keep dictionary minimal; examples above are not approved mandatory schema. Subsequent search/filter/feed slices refine only their relevant semantics. Unresolved field or legal classifications fail closed for real listings; synthetic development subject to separate authority. BRD-VAL-03/02 and VAL-54/59 remain open.

**Changed 2026-12-31.** Freshness no longer applies to each listing. A brand without a sign-in for 90 days has all its listings hidden until it confirms once. [R1-FS10 §3](specs/slice-r1-fs10.md) has the rules. Text in this document that describes periodic or bulk confirmation, a confirmation for each revision, or 30 and 60 days no longer applies.

Technical publication acknowledgement establishes which approved revision is current even if it is not yet publicly eligible. The authorized brand can explicitly confirm that current acknowledged revision while it is hidden for missing freshness; confirmation never itself confers eligibility. This avoids a circular prerequisite between first confirmation and publication. Exact initial confirmation operation/timing remains part of the approved freshness policy.
**Independent states:**
| Dimension | Business behavior |
|---|---|
| Review | Draft → Submitted → Under Review → Approved / Correction Required / Rejected; approval tied to reviewed version and evidence validity |
| Publication | unpublished / pending / published; only acknowledged approved eligible version served |
| Availability | Available: external link if eligible; Coming Soon / Sold Out: public eligible info without purchase CTA; Discontinued: removed from normal discovery and no purchase link (historic direct page policy pending) |
| Freshness | Belongs to the brand, not to each listing: active → warned 14 days before the limit → all listings hidden after 90 days without a sign-in → confirmed once and shown again (changed 2026-12-31) |
| Enforcement | independent suspension/termination/recall; seller cannot reset via edits, bulk confirmation or republish |
**Exception rules:** Prior approved version may remain only while still safe, accurate, rights-valid, fresh and eligible; if erroneous, evidence expires, dangerous or materially misleading, hide immediately, even if new review pending. Correction/rejection of draft does not automatically revoke safe prior version. Bulk confirmation validates each product and explicit currently acknowledged Approved Listing Revision; show per-item success/failure and reasons. If public version changes before confirmation completes, reject/reload affected item, never confirm the replacement or a pending draft. Confirmation of version A does not automatically transfer to B; B requires its own confirmation under the approved publication/freshness policy. Never extend validity of required evidence, bypass safety restriction or auto-approve/reinstate. Reconfirmation of hidden stale listing only restores visibility after all independent checks and approved policy. Safety actions override any confirmation. Maintain version and decision history. No membership expiry engine in R1; VAL-64 future expiry remains plus R1 freshness evidence.
**Acceptance:** four categories can be represented with appropriate fields; invalid primary/attribute/variant rejected; new listing unavailable publicly before approval and publication; sensitive edit cannot leak into prior version, and unsafe prior version hidden; safe approved version remains during pending review only under review policy; rejected draft cannot publish; own-availability change works without bypassing review; stale and suspended listing absent from browse/search/direct purchase/feed/share, bulk confirmation cannot override restrictions or silently confirm changed/draft version, new revision cannot inherit old confirmation, common title/claim edits and mismatched variant facts cannot leak; sold out/coming soon cannot navigate purchase CTA; no quantity required. Acceptance of taxonomy/filter/freshness depends BRD-VAL-03, VAL-54/59/64.

### FEAT-04 — Discovery, related products and external purchase
**Sources:** BRD-D02/04/05/11/12/15, BRD-PD03, PD-04/06/09/13, AP-D02/03; ARCH §§4–5; JRN-03.
- Guest uses Discover, category and taste landing, keyword search, multi-select filters and relevance/price/newest sorting. Category-aware filters show relevant origin/process/roast/etc and shared price/brand/taste; no forced coffee attributes. Related products simple rule-based contextual relevance (category, taste/tag similarity; exact weights/tie-breaks proposed, not personalized), eligible products only. Support exploration across brands; do not substitute paid ranking, duplicate item or fabricated recommendation.
- Proposed filter semantics OR within a facet, AND across facets; price matching eligible variant and display honest range, exact sort/variant semantics and Thai search synonyms pending. Empty state provides reset; no results or counts derived from revoked items. Current approved detail presents brand, product, variant price/availability, accurate notes and the brand's live channels.
- External CTA visible only for eligible available listing with verified link; explain transaction/fulfillment/remedy outside platform, seller identity, no guarantee and complaint access without waiver of rights. Guest need not log in. Record valid outbound intent if privacy-permitted; analytics failure should not prevent lawful navigation. Unverified/onward changed link cannot be substituted; safe unavailable state if current eligibility cannot be established.
- Logical data: eligible searchable fields/filters, curated references, category/taste context, verified destination, click fact with permitted brand/product context. No order state or conversion feedback.
- Acceptance: category-aware search/filter/sort and relevant results; no suspended/stale/unauthorized listing in search, facets, direct link or related; guest can view and follow verified external purchase link without login; URL and disclosure clear; no order creation, payment, sale count or guaranteed result.

### FEAT-17 — Editorial, SEO, sharing and New Releases
**Sources:** PD-06/13/14, BRD-D15, BRD-PD04/09, AP-D03/08; ARCH §5; JRN-02/03/07.
- Operator creates/edits reviewed articles, collections, Featured Product/Brand content and category landing pages. Editorial selection is organic, distinct from future sponsored placements. Brand can share its eligible storefront/product/new-release URL to existing audience. Thai-first navigation Discover, New Releases, Brands, Journal, category pages, search and personal lists/feed. Brand Portal includes profile/catalogue/content/links/analytics; Admin verification/listing, taxonomy/editorial, complaints/appeals/reporting/queue.
- New Releases displays newly published eligible products by first publication time (not edit time), with clear dates; exact lookback and pagination pending. Restock/updates for FEAT-11 feed, not artificial new-release reposts. Operators may remove misleading/unsafe content, correct editorial and respect rights.
- SEO: stable eligible canonical product/category/brand URLs and share metadata, sitemap, eligible redirects, structured facts consistent with shown content, useful titles and internal links. All public surfaces (direct detail, search/facets, collections, metadata/OG, sitemap, redirects, feed, outbound links and revocable governed media) check current eligibility. No draft/preview/private evidence indexed. Public suppression authoritative; no promise that third-party cache/crawler copies disappear instantly; request removal as applicable. Exact propagation target and asset removal behavior pending.
- Logical data: articles/collection order, curated references, publication date/version, slug/redirects, metadata and media rights; no campaign reservation or sponsored editorial service.
- Acceptance: eligible URL share preview and metadata reflect approved content, sitemap only eligible; slug redirect cannot expose ineligible target; private preview never public; on suppression every platform-controlled path denies or omits content even when cache/CMS/eligibility is unavailable; editorial references do not bypass rules; first publication timestamp not reset by edits; no traffic/ranking promise.

### FEAT-11 — Favorites, Follow, Following Feed and Brand Updates
**Sources:** BRD-D02/13, PD-10/14, BRD-PD04/09, AP-D03; JRN-07.
- Signed-in consumer adds/removes favorite product, follows/unfollows brand, views own lists and chronological Following Feed. Duplicate actions idempotent in business effect; no duplicate relationships. Guest prompted to sign in only for personal actions. Feed includes first-published new listings, eligible restock announcements and short published brand updates (one-way text, changed 2027-01-02 as below). Authorized brand staff publish eligible updates subject to applicable claims/rights and moderation. No user comments/reactions/DM, user-generated posts or push notification. New Release discovery on public page is FEAT-17.
- Feed order chronological by immutable historical publication/restock/update occurrence, not last edit; no re-announcing same publication by editing. Render current eligible product/availability from the authoritative public view, not historical event content: a restock followed by Sold Out is a historical restock with current Sold Out status and no buy CTA; safe approved revision updates do not create a new-release event. Hide revoked activity content or ineligible resources; do not obscure or invent the current seller-declared state. Restock safeguards were decided on 2027-01-02, as below. On unfollow, feed no longer includes brand; preserve other follows. Unavailable but eligible info may remain, no buy CTA; suspended/stale/ineligible content no longer exposed. Proposed private unavailable placeholder for saved reference with remove action, no restricted details. Consumer can remove own favorite/follow even if target hidden.
- **Decided 2027-01-02** ([R1-FS16 §3](specs/slice-r1-fs16.md)):
  - An update is live at once, without a review. An operator can hide each one. It has 1 to 500 characters of plain text and can name one published product. It has no images. A brand writes at most 3 on one day, deleted ones included, and editing keeps the date. The owner, or staff with the right for the storefront, can write.
  - Restock news is automatic: a product was on sale, had no available size for at least 24 hours, and is available again. At most once for a product in 7 days.
  - The feed covers 90 days, also from before the consumer followed the brand. Updates appear only there.
  - An account has at most 500 favorites and 200 follows. Adding stops while consumer accounts are paused. Reading and removing go on.
- Logical data: consumer-owned relationships, published update/date/type/reference, feed eligibility, brand update rights. Seller receives aggregate counts only, no named follower lists.
- Acceptance: favorite/follow adds/removes reliably without duplicates; own lists private; followed eligible new releases/restocks/updates appear in chronological order; unfollow and moderation promptly honored; editing old item does not create new feed event; restock then sold out shows current state and no CTA; safe update preserves original occurrence; hidden item cannot leak via private list/feed; no social/community or personal profiling.

### FEAT-08 — Complaint and independent remedy tracking
**Sources:** D26–30, LG-D09–11, SR-D01/03, BRD-D16/17/20, PD-24; ARCH §8; JRN-05.
- Guest or registered person can submit complaint without order, optional brand/product/external reference; category, description, contact and optional private evidence; guest verifies email and receives secure case-scoped tracking; registered accesses own cases. Accept all categories incl non-delivery/lost, wrong/damaged/quality, misleading claims, IP, safety, payment/refund, seller conduct, platform/access/privacy and other. No blanket 7-day cutoff.
- Operator triages urgency and completeness, requests missing information, shares legally necessary details with authorized seller, obtains response, evaluates evidence without needing seller confirmation if credible, records decision/grounds and applicable remedy, follows up and escalates. Internal notes separate from disclosed messages; evidence role-limited. Urgent take-down/recall may precede final decision. D30 review 3 business days after operator-confirmed complete evidence; seller remedy 3 business days as applicable under terms/law; urgent and shorter statutory deadlines prevail. Business-day calendar, start/pause/incomplete evidence and escalation handling pending BRD-VAL-04.
- Proposed complaint states Submitted, Triage, Awaiting Information, Under Investigation, Decision Issued, Closed. Independent remedy status Not Applicable, Pending, Fulfilled, Unfulfilled (partial/uncertain proof remains pending/unfulfilled with explanation; exact matrix pending). Closed + Unfulfilled valid only with documented escalation/recourse; not a refund assertion. Seller responsible for applicable actual remedy; follow evidence, no double counting. Seller non-response may lead to enforcement and recourse communication, not platform payout.
- No internal order, refund execution, slip verification or guarantee; platform's own liability preserved. R1 accepts complaints about platform itself; R2/R3 own service rescheduling/refund workflow is future, no seller-default compensation. Complaint access continues regardless of suspension/termination/pilot pause.
- Logical data: case/contact/reference, evidence completeness/urgency, communications and visibility, decision/time/grounds, remedy obligation and actual proof/status, escalation, notices and appeal links. Exact evidence formats, retention, legal disclosure and guest access expiry pending.
- Acceptance: guest securely tracks only own case; no order required; all categories accepted; incomplete evidence handled without false SLA or automatic rejection; urgent case prioritized; seller non-response does not block operator decision; unauthorized evidence/notes denied; closed+unfulfilled possible with documented recourse, no claim of refund from decision alone; no platform payment action.

### FEAT-14 — Governance, safety, enforcement and appeal
**Sources:** D27–29, LG-D07/09/10/11, SR-D05, SR-TD03, BRD-D18/19, PD-22, BRD-PD02/07; ARCH §§4–5/8; JRN-01/02/05.
- Operator reviews brand and product independently, monitors published content, receives safety/complaint notices. Proportionate warning, content/product suspension, seller suspension or termination with approved agreement grounds; urgent temporary suspension immediately with reason/evidence/notice and follow-up review. Preserve rights, evidence and case access. No automated punitive scoring or financial admission limits.
- Product safety/recall: promptly suppress affected items and associated references/links/media; coordinate seller-led corrective notice/recall and authority route as applicable; identify potentially affected users only where lawful and actually identifiable, no internal order data/complete buyer list; record scope, notice, action, response and remaining risks. Operator can escalate even without buyer complaint.
- Seller receives notice and may submit explanation/appeal through portal, including while restricted. Dispute owns appeal case and decision; affected Seller/Catalogue (or applicable content owner) owns restriction execution. Record execution acknowledgment before representing rights restored; failed/partial execution stays visible and retries/escalates; independent restrictions and current evidence remain. No automatic restore solely from successful appeal or reconfirmation.
- Logical data: agreement version, resource/action, reason/evidence, notice, effective restriction, case/appeal decision and execution acknowledgment, recall facts. Exact contractual grounds, appeal/notice timing, urgent targets and retention pending.
- Acceptance: an item in review, refused or revoked is not shown; urgent suspension suppresses all platform-controlled paths including media; no seller can override; appeal works while suspended; reversal of brand restriction does not clear product recall; failed execution recorded; recall coordination works without order data; audits preserve reason/evidence and notice. Separate campaign approval/enforcement R2 only.

### FEAT-16 — R1 basic analytics and governance statistics
**Sources:** BRD-D21/22/25, PD-26/27, BRD-PD05/10, AP-D07; ARCH §7; JRN-03/05/07; VAL-51/62/63.
- Operator overall dashboard: invited/verified/active brand counts, approved eligible listings by category, eligible views/search, traffic source, favorites/follows, new releases/return and cross-brand discovery, external click intent, complaints/SLA/remedy/enforcement, costs/workload (manual where needed) and applicable regulatory reporting. Brand sees own aggregate storefront/product views, favorites/follows, valid outbound clicks and own qualified engagement counts; no consumer names or personal histories. Source/referral metrics disclosed only in privacy-approved aggregate.
- Monthly Qualified Consumer–Brand Engagements = count of distinct (permitted consumer identity, brand) pairs with at least one valid **favorite addition**, **follow addition** or **valid outbound click** in the reporting month. Multiple products/events/actions for same pair count once; same consumer engaging two brands counts two pairs; month resets; existing unchanged favorite/follow relationships do not auto-count. Removing a relation does not manufacture new qualifying events; abuse/repeated toggles excluded per validated policy. Plain views/search alone not qualified. Raw counts separately labeled (views, clicks, current relationships vs additions); favorite/follow source is committed business action, click is valid external intent, not sale. Calendar month in Asia/Bangkok per proposed reporting detail to confirm.
- Guest measurement: no forced login for outbound; use only approved privacy-safe identifier/dedup/consent or other lawful basis. If guest identity cannot lawfully/reliably deduplicate, report valid guest raw clicks separately, exclude from qualified pair count; do not silently merge anonymous/registered counts, fingerprint or fabricate unique users. Bot/internal/self traffic and duplicate/invalid actions excluded according to approved definitions; no cross-site tracker or purchase attribution. Guest-to-registered merge, small-cohort suppression, retention/deletion/recompute, source windows, valid clicks and completeness rules remain open.
- Report period, cohort/denominator, metric definition/version, data coverage/staleness and missing events clearly. Analytics failure must not deny lawful browse/complaint or approved outbound; report incomplete data rather than substitute fabricated figures. Event definition/privacy approval before real measurement; instrumented feature acceptance precedes dashboard acceptance. R2 campaign attribution/impressions and R3 paid cohorts deferred.
- Logical data: permitted event type/time/source/brand and product context, dedup facts, aggregate window/metric version, business state facts and reporting coverage. Restricted raw data, lawful exports only.
- Acceptance: synthetic example consumer A favorites product X and follows same brand and clicks twice → one pair; A clicks another brand → second pair; B views only → no pair; B has unchanged prior follow → no new pair; invalid/self/duplicate traffic excluded; guest without lawful dedup counted only in valid raw channel if collection approved; report totals reconcile and note coverage; own brand cannot see another or identify followers; complaint closed and remedy fulfilled separately counted; no GMV/conversion claim.

**Changed 2026-12-31.** The Founder agreed to keep totals only, so past months cannot be recalculated. A brand's visits to its own page are counted, and so is a favorite or follow that is added again after removal, and every repeated click. None of these adds a second pair in a month. Guests get no identifier, so unique and returning visitors cannot be measured. [R1-FS11 §3](specs/issue-79.md) has the rules. Text in this section that excludes self traffic, repeated toggles or duplicate actions from the totals, or that mentions recomputing, no longer applies.

**Canonical R1 definition (SR-PD05):** BRD 1.2 §6 FEAT-16, preserved here, is normative for R1. PRODUCT 0.7 §12 “qualified product discovery” is high-level wording, not a fourth qualifying event. BRD-PD05/10 specify favorite addition, follow addition or valid outbound click only; browsing alone is not qualification. Keep raw views separate and clearly label lawful measured cohort and coverage. No change to PRODUCT file or approved target.

### Cross-feature — Unified operations and notifications
**Sources:** BRD-D23, SR-D05, SR-TD03, ARCH §8. Operator queue projects pending brand/listing review, missing evidence, complaints, urgent/overdue enforcement, appeal and failed notifications from owning workflow. No independent decision authority or duplicate case state; authorized action routes to owner. Portal notices and email for important invites, decisions, corrections, freshness due/hidden, case requests/decisions, enforcement, appeals and required safety notices; proposed exact matrix and cadence pending. Email does not expose private evidence; delivery failures surfaced for follow-up, not silently marked delivered. Acceptance: queue reflects underlying status, urgent/overdue distinct, action permission rechecked; notifications identify relevant action and never leak case details; failure doesn't erase underlying decision; acknowledged resource execution recorded.

### Cross-feature — Governance-safe recovery (SR-PD03)
A backup restore must not revive a listing, privilege, case disclosure, revoked channel, permission or deleted personal data merely because the restored checkpoint predates a governing action. Hold public publishing and unsafe side effects fail-closed, preserve independently safe complaint/appeal handling. Operator reconciles post-checkpoint suspension/recall, identity/channel revocation, case permissions, deletion/retention obligations, stage approvals and action history from surviving lawful evidence. Uncertain items remain suppressed/restricted; do not claim completeness if records were lost. Operator explicitly records affected scope, evidence, unresolved items and approval before applicable Founder reopening; missing applicable gate prevents reopen. RPO/RTO remain preliminary; restore drill and TSP-17 are pending. No separate distributed ledger or new service mandated.

### Cross-feature — Stage capability contract (SR-PD04)
Activity authorization is independent of release naming and user role. Apply required gates and explicit scoped approval records (see §10.1); role permission alone cannot enable actual visitor collection, real seller onboarding or public publishing. Pause only unsafe/affected capability scope while maintaining lawful independent case/appeal access and existing obligations. No paid or campaign runtime R1. **Changed 2027-01-01:** campaign code may be built before R1 ends, with synthetic data, and stays off in real use until L3-M and the activity are approved.

## 7. Business non-functional requirements

| Area | Observable expectation | Status / validation |
|---|---|---|
| Accessibility, mobile and Thai-first usability | Guest browse/search, role portal, complaint and tracking navigable, readable on mobile; no inaccessible critical action | Exact standard, browsers and UX targets open BRD-VAL-06 |
| Public availability and SEO | Correct eligible content at platform-controlled surfaces, fail closed on uncertainty; safe media and canonical/redirect behavior | Propagation, crawl/performance targets and CSP-SEO/TSP-04 proof pending |
| Authorization/security | Tenant/case isolation, mandatory privileged MFA, revocation and safe guest access; deny and audit unauthorized requests, private uploads and exports protected | Negative tests, evidence scanning/size/retention and recovery policy pending |
| Privacy and legal | Defined purposes, notices/legal basis before data, minimal disclosure, retention/deletion/legal hold, access/rights and incident procedure | VAL-06/51/62, BRD-VAL-05; no legal compliance assertion |
| Reliability | Durable case/decision/notification history, recovery and reconciled publishing/reporting; backup/restore and incident runbook | RPO 1h / RTO 4h preliminary TDD-D20 goals, not approved; measurable drill pending |
| Operational capacity | Coverage for three-business-day review and applicable seller remedy; urgent escalation; feasible approval/recall workload | Founder initially operator assumption; actual coverage/cost/time cap pending |
| Reporting integrity | Reconcile permitted event/business facts, period/version/coverage and source; no private identity export | Metric validation, report calendar/tax/regulatory duties pending |

No approved numerical throughput, availability, propagation or accessibility compliance commitment. Architecture/TDD owns technical choices and tests; no speculative service/schema design here.

## 8. Confirmed decision register and supersession

### 8.1 BRD-D01–25 (original wording + current disposition)
| ID | Confirmed direction | Feature | Current R1 disposition |
|---|---|---|---|
| BRD-D01 | Content, Storefront & Governance only | Scope | Revise: R1 Discovery Foundation; R2/R3 marketing, commerce deferred. |
| BRD-D02 | Guest browse; account for personal features | Foundation/04 | Retain; free guest access and account for personal actions. |
| BRD-D03 | Verified sellers self-publish; post-moderation | 01/02 | Revise: self-publish eligible content; new/sensitive listing review independent. |
| BRD-D04 | Taste-first and coffee filters | 04 | Extend four categories and contextual related products. |
| BRD-D05 | Verified external purchase channels and disclaimer | 02/04 | Owners add links that count at once; some are reviewed (changed 2026-12-31), no transaction management. |
| BRD-D06 | Operator invitation; seller submits evidence | 01 | Retain invite-only. Documents are optional (changed 2026-12-31). |
| BRD-D07 | Owner/staff basic delegated rights | Foundation/01 | Retain, privileged MFA by capability. |
| BRD-D08 | Ready-made templates with colors, logo, banner and predefined parts | 02 | Revise (2026-12-30): the brand chooses one of three templates and fills in, hides or shows its parts. The template fixes their order. Review policy retained. |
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

### 8.2 Confirmed BRD Rebaseline decisions
| ID | Confirmed direction | Requirement |
|---|---|---|
| BRD-PD01 | Common Attributes + Category-specific Attributes | FEAT-03 §6, BR-R1-11 |
| BRD-PD02 | Review a brand's first listing, listings that follow an open or failed review, and those an operator selects (changed 2026-12-31) | FEAT-03/14, BR-R1-12 |
| BRD-PD03 | Four Taste Groups + category tags + rule-based related products | FEAT-03/04, BR-R1-11/14 |
| BRD-PD04 | Published new releases and brand updates in chronological feed | FEAT-11/17, BR-R1-16 |
| BRD-PD05 | Deduplicated qualified consumer–brand pair for favorite/follow/valid outbound | FEAT-16, BR-R1-17 |
| BRD-PD06 | System-defined schema + Operator-managed taxonomy + free-text notes | FEAT-03/04, BR-R1-11 |
| BRD-PD07 | A listing in review is hidden, without falling back to an earlier version (changed 2026-12-31) | FEAT-03/14, BR-R1-12 |
| BRD-PD08 | Hide all listings of a brand that has not signed in for 90 days, until it confirms once (changed 2026-12-31, replaces periodic and bulk confirmation) | FEAT-03/14, BR-R1-13 |
| BRD-PD09 | New releases, restock and short one-way updates | FEAT-11/17, BR-R1-16 |
| BRD-PD10 | Monthly qualified pairs, privacy-safe guest measurement and separate raw metrics | FEAT-16, BR-R1-17/18 |

No further founder-level blocking discovery issue for drafting. Proposed details: category dictionary/compliance-sensitive field list/expiry rules, exact dates and filter semantics, feed media/repost limits, calendar/timezone and metric/privacy details, review/appeal evidence and operational roles. These are not independently validated or formal approvals.

### 8.3 Strategic Pivot System Review decisions
| ID | Founder-confirmed review direction | Current trace |
|---|---|---|
| SR-PD01 | Approved Revision + Version-bound Commercial Facts | SR-PV01; FEAT-03; BR-R1-12; TDD §4.3 |
| SR-PD02 | Freshness of the whole brand by sign-in activity (changed 2026-12-31) | SR-PV02; FEAT-03; BR-R1-13; TDD §4.3 |
| SR-PD03 | Fail-closed Recovery + Reconciliation + Operator Approval | SR-PV03; FEAT-14; BR-R1-08/10/19; TDD §9.3 |
| SR-PD04 | Explicit Capability Matrix + Stage Approval Records | SR-PV04; BR-R1-10; BRD §10.1 / TDD §13.5 |
| SR-PD05 | BRD 1.2 canonical R1 metric + Current Eligibility for Feed | SR-PV05/06; FEAT-11/16/17; BR-R1-16/17/18; TDD §5.5/8.1 |
| SR-PD06 | Resolve remaining validation/feasibility by slice dependency; retain launch blockers | SR-PV07/08; BRD-VAL-03/06/07/08; TSP-06/04/15/18; CSP-SEO |

Confirmed directions only. No additional conditions from Founder. No new legal determination, commercial term, numerical threshold, validation evidence or authorization to implement/provision/launch.

### 8.4 Strategic and historical trace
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
| LG-D07 | ตรวจสอบเอกสารตามประเภทโรงคั่วและสินค้า ก่อนอนุญาตให้ขาย | FEAT-01/03/14; BR-01; VAL-54; L2/L3 | Extend listing and campaign checks PD-22 |
| LG-D08 | แบ่ง Legal Gate เป็น L0–L4 ตามกิจกรรมที่เปิดใช้งาน | §12.2; VAL-03/06/55/56 | Retain L0–L4; split L3 PD-21 |
| LG-D09 | บังคับใช้สัญญา ระงับผู้ขาย และแจ้งช่องทางใช้สิทธิเมื่อผู้ขายไม่คืนเงินจริง โดย Platform ไม่จ่ายแทน | FEAT-08/14; BR-02/06/07; VAL-04/25/50/53 | Retain seller enforcement; service liability separate |
| LG-D10 | รองรับ Take Down และประสานแจ้งผู้ซื้อที่ได้รับผลกระทบผ่าน Existing Modules | FEAT-03/06/08/14; BR-05; VAL-57 | Retain recall without order data |
| LG-D11 | แยก Complaint Status ออกจาก Remedy Status | FEAT-08/16; BR-03/05; VAL-53 | Retain separate status |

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

Original technical ADR-01–17 and TDD-D01–20 retained in ARCH 0.6 §§14.1–14.2, subject to stated disposition; SR-TD01–06 above. AP-D01/02/03/07/08 affect R1, AP-D04/05/06 are staged future boundaries, AP-D09/10 guide evidence and rebaseline. No technical decision or TDD edited.

## 9. Validation register — separate from gates and decision confirmation

### 9.1 Product VAL-01–65 (unaltered provenance)
The following complete register is copied from PRODUCT 0.7 §15, preserving each original/new question, status, evidence and current disposition. Historical evidence language (5 roasters, checkout/order, L3 before split) is not new R1 scope. Current disposition and §10 activity gates control; **none closed by this BRD**. Deferred means evidence required if revived; superseded never reactivated. Additional R1 applicability below is overlay, not replacement.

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

R1 focus: VAL-01/03–07 legal/privacy/terms/accounting as applicable; 14–19/25 external complaint/remedy/evidence; 26–31 pilot operating/trust/referral with direct payment deferred; 33/46–48 budget and voluntary transition policy; 49–59 governance/legal/food/claims/IP; 62/63 measurement/acquisition. VAL-64 original L4 expiration remains pending, with R1 freshness proof now also required under BRD-PD08/BRD-VAL-03 before real listing operation. VAL-60 organic independence in R1, sponsored disclosure R2. VAL-61 campaign inventory R2; VAL-65 service remedy R2/R3 as applicable, no R1 compensation. VAL-32/34–45 pricing and cost tests staged (R1 exploratory research/cost only; no paid offer or collection); payment VAL-02/08–13 deferred; VAL-20–24 remain superseded. Responsible owners: Legal/Founder for applicability and terms, Operator for evidence/workflow and workload, Technical for controls/test proof, Founder for KPI/cost/threshold. Cross-owner evidence reviewed before applicable gate.

### 9.2 BRD-VAL-01–08 — original IDs and unresolved specification/launch blockers

| ID | Original unresolved detail | Updated R1 evidence / owner | Blocking point |
|---|---|---|---|
| BRD-VAL-01 | Staff permissions, sensitive capability MFA enforcement, owner transfer, account recovery | Founder/Technical: role/capability matrix and recovery/transfer policy, denial and revocation proof | Identity/seller/evidence specs; security gate |
| BRD-VAL-02 | Verification documents, badge and external link verification/recheck | Legal/Operator: four-category role/product/claims checklists, agreement, badge, channel verification, recheck and expiry; no blanket license assumption | L2 before actual onboarding; L1 before public; affected specs |
| BRD-VAL-03 | Block inventory, required taxonomy fields, variant availability, price/filter semantics and discontinued visibility | Founder/Legal/Technical: category dictionary and required/optional attrs, tags and taste mapping, units/price/sort/filter, material-edit classification, change/expiry workflow, freshness threshold & bulk exception, feed/update rules and block inventory; approved test cases | Catalogue/discovery/CMS/feed specs, L1 listing readiness |
| BRD-VAL-04 | Complaint evidence completeness, business-day calendar, urgent and appeal targets, escalation/coverage | Legal/Operator: category/recall/recourse matrix, clock start/pause, urgent legal deadlines, seller non-response, appeal notice and resource acknowledgment, staffing proof | Complaint/governance specs and applicable L1/L2/governance |
| BRD-VAL-05 | Privacy notice, retention, lawful disclosure, analytics definitions and statutory reports | Legal/Founder/Technical: permitted identifiers, guest dedup and consent/basis, no fingerprint, UTC/business reporting boundary, bot/self definition, deletion/recompute, small cohorts, valid click, necessary disclosure and reporting calendar | Analytics/evidence specs; L1/L2 before collection |
| BRD-VAL-06 | Notification matrix, accessibility, performance, recovery and propagation targets | Founder/Operator/Technical: notice matrix/SLA, SEO/asset revocation, target devices/accessibility, load/reliability/restore and monitoring | TDD/affected specs; technical/governance readiness |
| BRD-VAL-07 | KPI thresholds, measurement period, budget and stop/pause criteria | Founder: approve cohort, metric denominator and period, maximum evaluation period, cash/time cap, stop-loss and 30-day review; actual economics and staffing | Pilot budget, operational & founder launch |
| BRD-VAL-08 | Content storage (without a CMS in R1 since 2026-12-30), stack compatibility, hosting and licenses (ADR-01/02/04/08–11/17) | Technical/Founder: .NET 11 and stack support/license, exact content version, tenant and publish tests, SEO/hosting stage quote; cost approved prior to provision | TDD/spikes, affected specs and technical gate |

All eight remain open. No new validation ID introduced; use existing VAL/TVAL/BRD-VAL links. Proposed 30/60-day freshness and calendar month are not approved settings. No real data collection until applicable gate, even if mock flow accepted. ARCH 0.6 §13.2 retains TVAL-01–25 (01–23 open, 24 commerce deferred, 25 monetization partial later); §13.3 19 planned TSP, §13.4 CSP-SEO R1 candidate, CSP-CAM/CSP-ENT later candidates. Do not infer closure from document consistency.

### 9.3 System review dependency overlay (SR-PD06)
All original rows above remain intact and open where applicable. SR-PV01/02 need BRD-VAL-03 approved minimal dictionary, approved/common field classification and confirmation/version rules before Catalogue/Publishing specs; SR-PV03 requires BRD-VAL-05/06 and TSP-17 recovery reconciliation/approved runbook before public reopening/launch; SR-PV04 requires BRD-VAL-01/02/04/05 and activity authorization evidence before affected real-data activity; SR-PV05/06 requires BRD-VAL-03/05 and VAL-62 definitions/eligibility before feed/analytics specs; SR-PV07 dictionary before dependent slice (TSP-06); SR-PV08 TSP-04/15/18 and CSP-SEO, stage cost and safety proof before public profile. No global spike-completion prerequisite for synthetic planning or unaffected slices. Every affected spec must resolve its applicable policy and shared-contract dependencies; no launch blockers waived.

## 10. Legal and launch gates — none approved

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

L1 and L2 independently apply to actual activity; private preview does not waive data/security/contract obligations. Public listing itself may be advertising; claims and food applicability reviewed before relevant public display, not delayed to L3-M. L3 remains parent with L3-M marketing and L3-C commerce. L4 requires applicable L1/L2/L3-M, **not L3-C**. Payment and consumer monetization deferred, not passed. Financial Risk Gate retains operating contingency, abuse and independent platform service obligations where relevant; not financial exposure admission or seller-default reserve. Legal review of ETDA, consumer, food/FDA, advertising, IP, privacy and tax applicability is pending; no current legal finding asserted in this document.

### 10.1 R1 capability matrix (SR-PD04)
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

### Activation-blocker checklist (R1)
- Before internal synthetic design/test: separately authorized L0; no real data or public release.
- Before real invited brand onboarding: named legal operator, approved lawful data/security/verification terms and evidence retention, applicable L2 and operational/budget approval.
- Before public beta/actual visitor data: applicable L1/L2, approved listing/claims/IP checks, privacy notice and metric basis, moderation/complaint/urgent recall/appeal and aggregate reporting evidence, tested cross-role and public eligibility including revocable media, operational readiness/restore, approved cost and pilot thresholds, recorded founder launch decision.
- Before any AWS stage expenditure: approved stage profile and cost; before pilot actual spend: Pilot Budget and Financial Risk approval. No spend authority in BRD.
- Incident pause can block unsafe new visibility/actions and preserve complaint/appeal and obligations; reopening requires recorded authority and current eligibility checks. No automatic graduation/activation of R2 or R3.

## 11. Software acceptance versus outcome evaluation

### 11.1 Software acceptance evidence
Acceptance must cover §6 conditions with representative four-category synthetic data and authorized preview evidence where gates permit. Critical failures block affected activity. Required evidence families:
| Acceptance family | Required observed outcome / negative evidence |
|---|---|
| Identity, tenant and permissions | Guest browsing, MFA/revocation/tenant isolation, guest case access, unauthorized evidence denial |
| Brand/listing separation | Invited brand, agreement, exact listing reviewed version; sensitive change cannot leak; invalid/expired evidence hides unsafe version |
| Catalogue and discovery | Category dictionary/variants/taste/filters, freshness bulk exceptions, eligibility on facets/search/related/outbound |
| Publishing and SEO | Eligible canonical/metadata/sitemap/sharing; direct/redirect/media/feed and cache/CMS unavailable fail closed; no stale content revival |
| Retention | Private save/follow, chronological eligible feed, no duplicate/republish abuse; hidden items never leak |
| Complaint and governance | Broad guest/registered categories, urgent recall without internal order, actual proof/independent status, appeal execution and audit |
| Measurement | Synthetic valid/invalid/dedup examples reconcile, lawful guest handling, source/count definitions, own aggregate only, no sales claim |
| Operational resilience | Queue and notifications incl failure, restore/incident pause, cost/load and accessibility criteria after targets approved |

Software acceptance does not establish market demand, profitability or legal evidence. Formal BRD/TDD review and agreed tests before implementation-ready baseline; no tests executed by this drafting task.

**SR-PV regression acceptance additions (planned):** (1) change draft title/claim while old approved version remains; incompatible price/variant reference rejected; all public views show exact composition; (2) bulk confirmation races version change; confirmation A cannot affect B, expired evidence/suspension not reset; (3) restore from before recall/revocation/deletion; hold public and unsafe effects, reconcile surviving evidence, uncertain object stays hidden and Operator approval recorded before applicable Founder reopen; (4) test missing/revoked/scoped/wrong environment gate and pause separately, safe complaint/appeal route remains available without enabling public publishing; (5) view-only never qualifies, guest privacy rules, restock then sold out shows current state, edit no timestamp bump; (6) dictionary acceptance and media cost/latency evidence before dependent specs/provision/launch as applicable. No tests performed.

### 11.2 R1 free pilot evaluation (hypotheses, not approved thresholds)
Approximately 12 invited brands across 4 categories under approved budget. Private preview before gated public beta. Outcome-based free pilot, review every 30 days, maximum evaluation period/cash/time stop-loss still pending; no perpetual free plan or automatic paid conversion.
| KPI | Proposed hypothesis from PRODUCT 0.7 | Definition to confirm |
|---|---|---|
| Participation/activation | ~12 / ≥10 active | Invited vs approved vs active eligible published brands |
| Published products | ≥100 | Current eligible published listings across four categories |
| Monthly unique visitors | ≥3,000 | Lawful dedup/coverage; do not infer from raw views |
| 30-day return visitor rate | ≥20% | Measurable eligible cohort and window |
| Cross-brand discovery | ≥25% | Eligible visitor cohort visiting multiple brands, denominator pending |
| Valid outbound clicks | ≥300/month | Valid brand-directed intent, not sales |
| Monthly Qualified Consumer–Brand Engagements | baseline first; no approved numeric target | BR-R1-17; dedup pair, separate raw, privacy coverage |
| Unmanaged critical incidents | 0 | Definition, monitoring, response and owner approval pending |

Retain R2 targets ≥8 campaign testers, ≥70% active brands ≥10 outbound/month; R3 ≥5 actual paid, ≥70% eligible renewal at three months and positive contribution, all future hypotheses not R1 software requirements. Price tests THB 390/590/790 monthly and THB 290–590 optional package explore willingness to pay only; annual terms, pricing, tax and actual offers not approved. Five paying brands is evidence of demand, not break-even. Measure seller acquisition/referral, consumer acquisition source, interview feedback, moderation/support time, infrastructure/content/acquisition cost and operating contingency; founder decides Graduate/Iterate/Pause with actual cohort and evidence. No automatic entitlement, billing or date.

## 12. Downstream impacts and risks

The existing TDD 1.1, 50 User Stories, 20 Technical Foundations and 19 feasibility spikes are historical downstream baselines. ARCH 0.6 §12.2/12.3 accounts for all 50/20, §13.3 all 19; 3 candidate spikes not new official TSP IDs. Retain unchanged identity/tenant, CMS, jobs, governance and quality decisions; revise catalogue/approval, eligibility, Thai discovery, feed and analytics; extend organic SEO/related and event semantics. Keep critical sequence: legal/policy and category dictionary → brand/listing review + authoritative visibility → content/discovery/SEO/feed; analytics contracts/privacy before instrumented traffic, dashboard downstream from facts; complaints/enforcement before real public activity. R1 candidate CSP-SEO linked to TSP-04/TVAL-05; CSP-CAM/CSP-ENT later only, no campaign dependency on R1 runtime. No new graph computed, no altered story statuses or tracker, no TDD edits.
| Risk | Required validation/mitigation |
|---|---|
| Cold start, seller referral not incremental discovery | VAL-29/63, source and cross-brand metrics, interview and real engagement |
| Category/claims verification workload or false confidence | VAL-54/59, reviewed checklist and evidence, no blanket guarantee, capacity review |
| Stale listing or unsafe approved version | BRD-VAL-03, explicit validity and negative all-surface tests |
| Privacy/measurement bias | VAL-06/51/62, lawful coverage, guest raw separate, no inferred sales |
| CMS/cache/public suppression | BRD-VAL-08, TSP-02/04/08 and CSP-SEO, exact version proof |
| Founder workload/cost and unclear commercial value | VAL-26/33/46–48, cost quote, SLA coverage, cap & stop-loss |
| Legal change or new business obligation | Applicable gate review, documented scope variance, separate approval |

Next: founder reviews BRD 1.2, resolve affected spec policies/evidence by dependency; cp-architecture-design for TDD 1.2 R1, cp-system-review cross-document review, founder sign-off on aligned documents and scope/cost, then incremental cp-setup / cp-to-stories / cp-plan-stories. No tracker publication or implementation start from this draft.

## 13. Document consistency and re-review

| Check | Document result | Remaining evidence |
|---|---|---|
| R1 scope against PRODUCT 0.7/ARCH 0.6 | Consistent; nine active IDs, no R2/R3 runtime or commerce | Formal cross-document sign-off |
| BRD-PD01–10 | All 10 mapped and incorporated | Category dictionary, detailed policy and tests |
| Identity/listing/campaign distinction | All three independent; campaign later | Checklist/approval tests |
| Version and visibility | Exact version; safe prior only; immediate hide unsafe and all-surface check | CMS/SEO proof |
| Freshness vs availability/enforcement | Independent; hidden after 90 days without a sign-in (changed 2026-12-31) | Threshold and reactivation approval |
| Feed vs community | Chronological eligible one-way updates; no personalized profiling | Feed limits and tests |
| Analytics integrity | Monthly qualified pairs plus raw, guest privacy and no sales | Definition/consent/dedup reconciliation |
| Legal activity boundaries | L0–L4, L3-M/C, all gates retained; no L3-C dependency for L4 | Professional review and explicit approvals |
| Remedy and appeal | Independent complaint/remedy, no seller-default scheme; owner execution acknowledgment | Actual operational/legal evidence |
| Traceability | All FEAT/JRN/BR/MKT, BR-R1, VAL and BRD-VAL IDs preserved; confirmed history separate | TDD and downstream rebaseline pending |

FR-01–12 and AI-F01–12 design dispositions retained in source documents; R1 addresses baseline metrics, independent releases, L3 split, approvals, separate remedies, recall without order records, organic value/freshness, version eligibility and incremental handoff; later campaign capacity/allowance and paid remedy not R1 work. No finding marked implementation-verified.

### 13.1 System review finding reconciliation — Revision 1.3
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

### 13.2 Historical Rev 1.2 advisory BRD-only score (reference only)
Equal-weight 0–10 ratings, not independent audit, legal compliance, software acceptance or launch readiness. No comparable verified BRD 1.1 numeric score in source; this is a new assessment, not invented improvement delta.
| Dimension | Score | Why not 10 |
|---|---:|---|
| Product and release alignment | 9.6 | Formal rebaseline sign-off pending |
| Discovery coverage | 9.5 | Category and policy definitions open |
| Catalogue and approval consistency | 9.2 | Compliance dictionary and edit matrix pending |
| SEO and eligibility | 9.3 | Technical proof and propagation target open |
| Retention experience | 9.2 | Feed limits and freshness details pending |
| Analytics and privacy | 9.0 | Lawful guest dedup and definitions open |
| Governance and remedy | 9.3 | Legal and SLA evidence pending |
| Acceptance testability | 9.1 | Numeric NFRs and test data pending |
| Traceability and incremental scope | 9.6 | TDD/story rebaseline unperformed |
| Pilot/operational readiness design | 8.8 | Budget/cohort thresholds and coverage unapproved |

Total **92.6/100 = 9.26/10 (9.3 rounded)**. Suitable as Draft for Founder Review; **NO GO for launch or real-data activities without applicable evidence and authorizations**. Score concerns documentation only.

## 14. Approval record

| Record | Actual status |
|---|---|
| D01–30, LG-D07–11, SR-D01–05 | Confirmed historical directions; supersession recorded |
| BRD-D01–25, SR-TD01–06 | Confirmed historical detailed and technical review decisions; unchanged where compatible |
| PD-01–28, AP-D01–10 | Founder confirmed pivot direction, not legal/budget approval |
| BRD-PD01–10 | Founder confirmed rounds 1–2, no additional conditions |
| SR-PD01–06 | Founder confirmed System Review directions; no validation, formal sign-off or launch approved |
| BRD 1.2 historical / BRD 1.3 formal approval | Pending; date/reviewer/version to be recorded at actual sign-off |
| TDD 1.2, scope/cost approval, validation and launch | Pending; no tracker publish, no validation closed |

## 15. Source provenance and verification

Latest project folder inventory checked 27 Dec 2026: PRODUCT(10).md Rev 0.7 is byte-identical to the requested pinned Product; ARCHITECTURE(6).md Rev 0.6 and BRD.md Rev 1.1 (Library version 2) match the supplied backing IDs. No newer relevant revision found in the checked folder. All three full source files used; historical sections non-normative. No external legal research, actual deployments, code or budget quotes inspected.

| Source revision | Backing file ID | Library file ID / version | SHA-256 |
|---|---|---|---|
| PRODUCT 0.7 pinned | file_00000000d19c9211afc35d91a57c4e4e | libfile_89c69568dfa08191aa390e18c67b1e5c | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| PRODUCT 0.7 latest copy | file_00000000c4509211a0207524ea64de82 | libfile_906788a0b6788191a14195f0ccbdc53c | 7002bbedbe5aaccffc7506edd76cfee27b30f0fb937be818f558fdba2855d393 |
| ARCHITECTURE 0.6 | file_000000000bc092119563db38b396d48e | libfile_17ce61fc0618819181ddba2252539079 | c58195398ebf6f89617f7d637cbd827c2de0f35364793812c9b64899651f37dd |
| BRD 1.1 | file_00000000d3649211920c71189a7f6f98 | libfile_ac384a5be8b081918472a97c6cee6757 / 2 | 9c66800b7fdb3f46307b687a82f803734c497f2c151644f68292fc9d69647f73 |

Preserve BRD 1.1 as prior version/copy for rollback and trace. No source files modified. The document is in English consistent with prior canonical BRD, with Thai taste labels retained.

### 15.1 Revision 1.3 provenance
Latest project inventory checked: BRD(1).md 1.2 (file_000000009e2c9211964863bc688895e7, libfile_c9436dba2fe081919013a7f08900401f, SHA-256 a0cb8c474b61a31a3fd75ecc4d1dbf8d096033ec23aa3f049ed79242e34a7b1e), TDD(3).md 1.2 (file_0000000064f49211973f0433f98f2d8f, libfile_35752e1746d88191a16821e99a895ba4, SHA-256 75f576dabc97f771496722147c81251febc9d36dbd2c804b05a1d58fe8cb6983). PRODUCT 0.7 and ARCHITECTURE 0.6 unchanged. Confirmed SR-PD01–06 in conversation; system review findings SR-PV01–08. This paired revision supersedes 1.2 for review only. Prior source tables and score remain historical. No external legal review, provider test, new plan, code or Tracker publication.
