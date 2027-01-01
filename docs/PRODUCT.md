# Coffee Collective — Product Concept

> Revision 0.7 | 27 December 2026 | **Draft for Founder Review**
> Baseline: PRODUCT(9).md Revision 0.6. PD-01–PD-28 confirmed by founder; formal sign-off, budget, commercial terms, legal evidence and launch approvals pending.

<!-- impeccable:product-schema 1 -->

## Platform
Web; Thai-first UI. Working name only; trademark/domain pending. Production stack remains subject to architecture impact review; no ADR is changed here.

## 1. Purpose and positioning
Discovery & Marketing-first platform for independent Coffee, Tea, Matcha and Craft Chocolate brands in Thailand. Discover exceptional products. Connect with independent brands. Grow through meaningful discovery.

Founder-reported field observations: sellers rely on Facebook and lack a dedicated product promotion channel; categories are diversifying. These are qualitative inputs, not verified representative market research. No actual traffic, sales, willingness-to-pay or legal evidence is established.

Consumer value: relevant discovery, product knowledge, new releases and following brands. Seller value: qualified discovery, promotion and measurable results at predictable cost. Platform value: recurring Brand Membership plus optional Campaign Packages, no merchandise sales commission or custody. External purchase only; no checkout, internal order, slip, fulfilment or consumer payment. Consumer access free in MVP. Self-service marketing, not a bespoke agency.

## 2. Actors and principles
Consumer (guest or registered), invited Brand Owner, delegated Brand Staff, Platform Operator. Identity verification is not a guarantee of product quality or seller performance. Separate organic relevance from paid placement. Protect private evidence; role-limited access, auditable moderation and appeal. Seller remedies remain seller obligations subject to law; independent platform liability is preserved. No company-funded seller-default scheme. No fabricated reviews or sales attribution.

## 3. Release boundaries
| Release | Included outcome | Activation boundary |
|---|---|---|
| R1 Discovery Foundation | Invite-only onboarding, category-specific catalogue, storefront, SEO, editorial, search, related products, new releases, favorites/follow/following feed, sharing, external links, complaints/governance, basic analytics | L1/L2 as applicable, operational, governance, security and pilot budget gates |
| R2 Marketing Pilot | Campaign submission/review, reserved inventory, contextual rotation, sponsored labels, campaign reporting, manual membership entitlement | R1 relevant gates + L3-M; free pilot only |
| R3 Paid Membership Pilot | Manual billing, paid entitlement, optional packages, renewal and cancellation tracking, service remedies | L4 + applicable L1/L2/L3-M, financial/operational and pricing approval |
| R4 Marketing Automation | Automated billing, self-service booking, advanced operational reports | Post-MVP candidate, separate approval |
| R5 Audience & Revenue Expansion | Personalization, newsletter, partnerships | Post-MVP candidate, separate approval |

Business MVP = R1–R3. Each release can activate independently after applicable gates; R1 need not wait for R2/R3. Commerce is deferred without assigned release; L3-C and payment controls remain dormant blockers if revived. No consumer paid membership, reviews/reorder, AI recommendation, comparison, community forum, loyalty, stock quantity, ERP, own logistics, wallet or automated advertising auction in MVP.

## 4. Consumer acquisition and navigation
SEO indexable eligible product/category/brand pages; seller sharing, editorial, social sharing and cross-brand discovery are primary acquisition mechanisms. Newsletter, creator and paid acquisition are later experiments subject to budget, not committed MVP features. SEO results are not guaranteed. Public navigation: Discover, New Releases, Brands, Journal, category landing pages, search and personal following/favorites. Brand Portal: profile, catalogue, content, external links, analytics, campaign and membership as releases permit. Admin: verification, taxonomy, editorial, moderation, complaints/appeal, campaign inventory, entitlement, reporting and action queue. Category-specific attributes and taxonomy require review; do not force coffee roast attributes onto tea/chocolate. Related products use simple contextual rules; exact ranking/filter rules in BRD. Organic ranking independent of payment; sponsored areas clearly labeled.

## 5. Membership and campaign business model
**Changed 2027-01-01:** the free campaigns of R2 have no monthly allowance and no reserved places. They share each place by random turns ([campaign stories](plans/release-2-business-stories.md)). The text below remains the direction for paid campaigns.

One Brand Membership package; test THB 390/590/790 monthly for same benefits, optional campaigns THB 290–590 each. Annual pricing, VAT treatment, actual prices, renewal terms and payment methods pending; no commercial offer authorized. Always-on benefits: storefront, catalogue, organic discovery, followers, new releases and marketing reports. Limited benefit: request one standard campaign per month subject to capacity and approval; not guaranteed homepage placement, impressions or sales. Optional package adds campaign allowance subject to capacity, not ranking preference. No permanent free acquisition tier; invited free pilot under approved budget. Manual entitlement R2; manual billing and paid conversion R3. No automated charging or renewal in MVP.

Unused allowance expires; timely requests affected by platform capacity get alternative scheduling or remedy under approved terms. Distinguish allowance, requested booking and confirmed reservation. Rejected content can be corrected under policy; no automatic entitlement to approval. Confirmed delivery failure: reschedule or refund according to agreement and law. Suspension stops campaign; remedy depends on cause and applicable terms. No automatic carryover except approved affected entitlement. Expiration: retain limited lawful public profile, disable campaign, custom storefront, advanced analytics and new listings; hide unconfirmed/stale active listings and disable their external links. Freshness period, content rights and reactivation rules pending. Preserve complaint access regardless of membership.

Campaign types for validation: product launch, featured product, brand spotlight, seasonal collection; illustrative 7 days (seasonal 7–14), not approved commercial terms. Sponsored editorial/newsletter deferred. Lifecycle concept: Draft → Submitted → Under Review → Scheduled → Active → Completed; correction/rejection, cancellation, pause/stop exceptions. Operator approves content and reserves finite inventory by placement/category/time; contextual rotation, no overbooking; automatically stop at expiry or ineligible brand/product. Delivery logs and report; no promise of impressions or conversion. Capacity must be tested per placement/time/category, not just aggregate slot-days. Rotation divides attention, does not create traffic. Exact state transitions, scheduling, allocation fairness and remedies in BRD.

## 6. Economics and pilot
Outcome-based pilot approximately 12 invited brands across four categories. Review every 30 days; approve cash/time ceiling, maximum evaluation period, thresholds and stop-loss before actual pilot. Graduate, iterate or pause by founder decision. No fixed launch date or unlimited free pilot. Test problem interviews, concept, price, free usage, actual paid offers and renewal. Small sample is exploratory. Track founder time, moderation, support, content, infrastructure, acquisition, tax and campaign delivery costs. Contribution = net membership revenue minus attributable variable cost; break-even members = ceiling(fixed costs / positive contribution). Illustrative only: fixed THB 30,000/month and variable THB 190/member imply 150/75/50 members at 390/590/790 respectively before tax and omitted costs. No budget or margin approved. Five paying brands is demand evidence, not break-even.

## 7. User journeys
| ID | Journey | Outcome | Trace |
|---|---|---|---|
| JRN-01 | Invite brand → L2 → business details, agreement, optional documents (changed 2026-12-31) → approve brand | Verified brand that can publish its own listings; some listings are reviewed | D03; PD-02,11,22; LG-D07/08 |
| JRN-02 | Create category-specific listing/storefront → compliance checks → publish eligible content → share | Discoverable accurate product; take down if required | PD-02,13,22; LG-D07/10 |
| JRN-03 | Discover → view eligible listing → brand's external purchase link with off-platform disclosure | Outbound intent only; historical internal order deferred | PD-04,06,13; D01 deferred |
| JRN-04 | Historical internal fulfilment journey retained but deferred; external seller handles delivery | No platform order/tracking state | D11–13; PD-04 |
| JRN-05 | Complaint → triage → evidence → decision → remedy tracking → enforcement/appeal | Separate complaint and remedy outcomes; safety action | D26–30; LG-D09–11; PD-24 |
| JRN-06 | Free pilot → manual entitlement → voluntary paid offer → billing/renewal/expiry | Brand membership; limited profile after expiry | PD-03,05,07,12,16–19,23–25 |
| JRN-07 | Discover → favorite/follow → following feed/new releases → return | Retention; reorder/personalization deferred | PD-10,14 |
| JRN-08 | Seller requests campaign → operator review/reserve → publish/rotate → report or remedy | Measured delivery; no sales guarantee | PD-08,09,15,16,23,24 |

## 8. Feature catalogue
| ID | Capability / disposition | Journey | Release | Trace |
|---|---|---|---|---|
| FEAT-01 | Brand verification, agreement, optional supporting documents (changed 2026-12-31); payee deferred | JRN-01 | R1 | PD-02,11,22; D03; LG-D07 |
| FEAT-02 | Shareable brand storefront; limited profile on expiry | JRN-02 | R1 | PD-06,13,17,25 |
| FEAT-03 | Multi-category catalogue, attributes, availability, listing compliance and recall | JRN-02/05 | R1 | PD-02,22; LG-D07/10 |
| FEAT-04 | Search, category/taste discovery, related products, external links | JRN-03 | R1 | PD-04,06,13 |
| FEAT-05 | Internal checkout/direct payment/slip | JRN-03 | Deferred | D01,D08; PD-04 |
| FEAT-06 | Internal order/fulfilment/tracking | JRN-04 | Deferred | D11–13; PD-04 |
| FEAT-07 | PSP conditional payout | JRN-04 | Deferred | PD-04 |
| FEAT-08 | All complaints, evidence, independent remedy status, service complaints | JRN-05 | R1–R3 | D26–30; LG-D09–11; PD-24 |
| FEAT-09 | Brand membership, manual entitlement/billing, expiry; consumer paid deferred | JRN-06 | R2–R3; automation R4 candidate | PD-03,07,10,12,16–18,23–25 |
| FEAT-10 | Consumer member pricing | JRN-06 | Deferred | PD-10 |
| FEAT-11 | Favorites/follow/following feed; reviews/reorder deferred | JRN-07 | R1 | PD-14 |
| FEAT-12 | Taste profile/personalization | JRN-07 | Deferred; R5 candidate | PD-20 |
| FEAT-13 | Partner benefits/advanced analytics | JRN-06/07 | Optional post-MVP | PD-20 |
| FEAT-14 | Governance, warning, suspension, termination, appeal, safety, campaign enforcement | JRN-01/02/05/08 | R1–R3 | D29; LG-D07/09/10; PD-22 |
| FEAT-15 | Company-funded compensation/reserve | JRN-05 | Superseded; excluded | D26 |
| FEAT-16 | Basic analytics and governance statistics; campaign attribution/reporting | JRN-03/05/08 | R1 basic; R2 campaign; R3 paid cohorts | PD-26,27; LG-D11 |
| FEAT-17 | Editorial, SEO, sharing, new releases, curated collections | JRN-02/03/07 | R1 | PD-06,13,14 |
| FEAT-18 | Campaign lifecycle, reserved inventory, rotation, sponsored disclosure | JRN-08 | R2 | PD-08,09,15,16,23 |
| FEAT-19 | Optional campaign packages, manual purchase entitlement and service remedy | JRN-06/08 | R3 | PD-03,07,12,18,24 |

## 9. High-level business rules
| ID | Active rule | Trace |
|---|---|---|
| BR-01 | Invite and verify brand before approval; L2 before real seller data; separate listing and campaign compliance; payee checks deferred to L3-C. | D03, SR-D04, D27/29; LG-D07/08; PD-04,22,24 as applicable |
| BR-02 | Show accurate seller identity, listing information and external-channel disclosure; no platform checkout or guarantee; preserve statutory rights and independent liability. | D01,D26/27; LG-D09; PD-04,22,24 as applicable |
| BR-03 | External complaints and seller remedies follow applicable terms/law; no blanket seven-day cutoff or closure extinguishing rights. Internal order rules deferred. | D27/28/30; LG-D11; PD-04,22,24 as applicable |
| BR-04 | External purchase only; historical direct payment and PSP deferred. | D01; PD-04,22,24 as applicable |
| BR-05 | Evidence, traceable decisions, separate Complaint and Remedy Status; urgent safety take down and coordination. | D28/30, SR-D01; LG-D10/11; PD-04,22,24 as applicable |
| BR-06 | Complaint access independent of membership; no seller-default compensation or cap on seller obligations; independent platform service liability preserved. | D26–28; LG-D09; PD-04,22,24 as applicable |
| BR-07 | Seller responsible for applicable remedies; enforce contract, notify unresolved outcome and recourse; no guarantee of actual refund. | D26/27/29; LG-D09; PD-04,22,24 as applicable |
| BR-08 | No wallet or merchandise fund custody; own service fees separate. | D01; PD-04,22,24 as applicable |

PR-01–07 retained: verify brand (payee deferred), preserve obligations on suspension, distinguish slip/receipt (deferred), independent complaint access, remedy proof/no duplicate refund, transparent terms, periodic budget review.

| ID | Marketing rule |
|---|---|
| MKT-R01 | Eligible approved brand and published listing that is not in review only; campaign approval separate. |
| MKT-R02 | Identify product, placement and time window. |
| MKT-R03 | Operator approval before activation. |
| MKT-R04 | Reserve finite capacity; no overbooking. |
| MKT-R05 | Clearly label sponsored placement. |
| MKT-R06 | Contextual category relevance and rotation. |
| MKT-R07 | Payment never changes organic relevance ranking. |
| MKT-R08 | Suspend campaign when brand/product becomes ineligible. |
| MKT-R09 | Stop display at expiry. |
| MKT-R10 | Provide campaign performance report. |
| MKT-R11 | No guaranteed sales, conversion or impressions. |
| MKT-R12 | Reschedule or refund platform delivery failure under agreement/law. |

## 10. Governance, safety and remedies
Brand approval: an operator reviews the business details and the accepted agreement. Identity, premises and food permit documents are optional, their expiry is not tracked, and an approval lasts until an operator withdraws it (changed 2026-12-31). Listings: an approved brand publishes without an operator. The system reviews a brand's first listing and one that follows an open or failed review, and operators can review any other. A listing in review is hidden until it passes (changed 2026-12-31). A review looks at category-specific food documentation, label and claims, and content rights. Campaign approval: advertising claims, image rights and required permissions. Actual checklist and review mechanism subject to legal evidence; no universal license assumption. No new standalone compliance module required. Warning, product/content/seller suspension, termination and appeal with reasons and audit; preserve existing obligations and complaint access. Urgent safety action: disable listing and campaign, coordinate seller-led recall and authority route, publish notice as needed, notify identifiable relevant users only with lawful basis. No internal order data or claim of complete buyer identification. Complaint categories include non-delivery, lost, wrong/damaged, quality, misleading advertising, payment, misconduct, safety and platform service. D30 three business days from complete evidence for review and seller remedy as applicable; legal deadlines and urgent cases take precedence. Closed complaint is not proof of remedy. Record actual evidence, unresolved status and recourse. Platform service remedies separate from seller-default compensation; no waiver of statutory liability.

## 11. Legal and launch gates — none approved
| Gate | Required before activity | Dependencies / evidence |
|---|---|---|
| L0 | Internal synthetic-data design/testing | Separate internal authorization; no public or real-data activity |
| L1 | Public discovery, actual visitor data | Entity, ETDA/consumer/privacy/IP/food listing and advertising applicability, moderation and complaint channel; privacy before collection |
| L2 | Real seller onboarding/contracting | Entity, privacy, verification, food evidence and agreement before relevant activity; independent of public launch |
| L3-M | Marketing campaigns (including free) | Applicable L1/L2, advertising permission, sponsored disclosure, inventory, delivery, safety and governance |
| L3-C | Internal live commerce | Deferred; applicable L1/L2, payment, seller/product sale compliance, consumer rights, operational and financial risk; reapproval required |
| L4 | Paid marketing membership/packages | Applicable L1/L2/L3-M, billing/tax, terms, service remedy, expiry and pricing approval; no dependency on L3-C |

Payment Gate remains deferred/blocking before commerce. Financial Risk Gate retains operating contingency and service-remedy exposure approval for marketing; historical seller-default reserve/caps superseded. Pilot Budget Gate, Governance Readiness, Operational & Seller Readiness, security/privacy readiness and founder launch authorization remain blocking for relevant activities. Seller Monetization Gate before paid offers/collection; Consumer Monetization Gate deferred. No gate passed. Public listing requires applicable product approval even without checkout; ordinary listings may themselves constitute advertising, so L1 compliance is not postponed to L3-M. Legal classification, registration, ETDA, OCPB, FDA, PDPA, tax and IP applicability require current professional review; prior source references are historical, not new legal research.

## 12. Measurement and pilot success
R1 baseline: eligible product/brand views, traffic source, cross-brand discovery, favorite/follow, outbound clicks. R2 campaign attribution and delivery report, distinguish organic/sponsored and seller-referred traffic; R3 paid cohorts and cost. North star: Monthly Qualified Consumer–Brand Engagements, deduplicated consumer–brand pairs with qualified product discovery/favorite/follow/outbound engagement; event types separately reported. Define valid event, bot/self-traffic exclusion, attribution window, privacy-safe identity/deduplication, consent/legal basis, retention and denominators before collection; no cross-site purchase tracking assumption. Outbound click is intent, not sale. Seller receives own aggregate reports, not personal follower lists absent lawful necessity. No fabricated incrementality or sales claims.

| Metric | Proposed target (not approved threshold) | Stage |
|---|---|---|
| Participating / active brands | 12 / ≥10 | R1 |
| Published products | ≥100 | R1 |
| Monthly unique visitors | ≥3,000 | R1/R2 |
| 30-day return visitor rate | ≥20% | R1/R2 |
| Cross-brand discovery | ≥25% | R1/R2 |
| Valid outbound clicks | ≥300/month | R1/R2 |
| Brands testing campaigns | ≥8 | R2 |
| Active brands with ≥10 outbound clicks/month | ≥70% | R2 |
| Actual paid members | ≥5 | R3 |
| Paid renewal after three months | ≥70% of eligible cohort | R3 |
| Contribution per member | Positive | R3 |
| Unmanaged critical incidents | 0 | All |

Report counts and percentages, eligible cohorts and measurement windows; five eligible renewals require four to meet 70%. Thresholds, definitions and budget pending. Pilot graduation distinct from software acceptance and business break-even.

## 13. Risks and open decisions
Audience cold start, seller-referred traffic without incremental discovery, uneven distribution, campaign overbooking, misleading claims, stale listings, high manual service cost, privacy/attribution limits, weak willingness-to-pay and churn. Mitigate with staged pilot, capacity controls, relevant organic discovery, explicit disclosures, moderation, aggregate reporting, time/cost logs and stop-loss. Open: category attributes, compliance matrix, permissions, exact campaign capacity/duration/expiry, annual terms, pricing/tax, freshness policy, metric definitions, legal deadlines, accessibility/performance targets, operating entity, budget and staffing. No new scope approved by these assumptions.

## 14. Strategic pivot decision register
| ID | Confirmed direction | Section |
|---|---|---|
| PD-01 | Discovery & Marketing-first | 1–3 |
| PD-02 | Coffee, Tea, Matcha, Craft Chocolate | 3,8 |
| PD-03 | Subscription + optional campaign | 5 |
| PD-04 | External purchase; order/payment deferred | 3,9,11 |
| PD-05 | Conditional free pilot then paid test | 6 |
| PD-06 | Qualified discovery + promotion + measurable results | 1,5 |
| PD-07 | One Brand Membership + optional campaign | 5 |
| PD-08 | Seller creates; operator approves/allocates | 5,8 |
| PD-09 | Organic relevance; separate sponsored placement | 4,9 |
| PD-10 | Consumer free in MVP | 3 |
| PD-11 | Approximately 12 brands across four categories within approved budget | 6 |
| PD-12 | Manual entitlement and billing pilot | 5 |
| PD-13 | SEO + seller-powered growth + editorial | 4 |
| PD-14 | New releases + favorites + follow + following feed | 4,8 |
| PD-15 | Reserved inventory + contextual rotation + operator approval | 5,9 |
| PD-16 | One standard campaign request/month subject to capacity; no guaranteed impressions | 5 |
| PD-17 | Limited public profile; marketing benefits disabled on expiry | 5 |
| PD-18 | Test 390/590/790 THB and campaigns 290–590 THB | 5,6 |
| PD-19 | Outcome-based pilot, experimental KPI, budget cap, 30-day review | 6,12 |
| PD-20 | Business MVP R1–R3 | 3 |
| PD-21 | L3-M and L3-C under L3 | 11 |
| PD-22 | Approve brands and campaigns before they appear. Approved brands publish listings themselves, and some listings are reviewed (changed 2026-12-31) | 10,11 |
| PD-23 | Unused allowance expires; platform failure reschedule/remedy | 5 |
| PD-24 | Reschedule or refund platform service failure under terms/law | 5,10 |
| PD-25 | Limited profile; hide unconfirmed active listings | 5 |
| PD-26 | R1 basic analytics, R2 campaign attribution, qualified consumer–brand engagements | 12 |
| PD-27 | KPI hypotheses by release/cohort; budget/threshold pending | 6,12 |
| PD-28 | Retain FEAT-01–16 and VAL-01–58; add FEAT-17–19 and VAL-59–65 | 8,15 |

## 15. Validation register
Original questions and evidence retained verbatim in historical columns; current disposition controls activation. No evidence closed. Deferred means not required for current activity, not passed. Superseded entries remain historical.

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

## 16. Historical decision traceability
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

## 17. Review findings and handoff
| Finding | Design disposition |
|---|---|
| FR-01 | R1 baseline analytics §12 |
| FR-02 | Independent release activation §3 |
| FR-03 | L3 split and L4 dependency §11 |
| FR-04 | Separate approvals §10 |
| FR-05 | Separate service remedy §10 |
| FR-06 | Recall without orders §10 |
| FR-07 | Always-on membership value §5 |
| FR-08 | Allowance exceptions §5 |
| FR-09 | Limited profile and freshness §5 |
| FR-10 | Pilot versus break-even §6 |
| FR-11 | Cohort metrics §12 |
| FR-12 | Qualified consumer–brand metric §12 |

Design findings incorporated, not evidence closure. Formal concept sign-off pending. Architecture impact review then BRD/TDD rebaseline, system review and founder sign-off before refreshing project baseline and incremental story/slice planning. Existing 50 stories, 20 foundations and 19 spikes are historical planning inputs, not automatically approved for new scope. No tracker publication or implementation authorization. Prior legal references and review records preserved in historical appendix.

## Appendix A — Revision 0.6 historical baseline (non-normative)
The following is the complete original source for traceability, not active requirements. All old release, pricing, gate and validation wording is historical; current §§1–17 control. Do not use this appendix as implementation scope.

> # Coffee Collective — Product Concept
> 
> > Working name | Revision 0.6 | 26 December 2026 | **Draft for Founder Review**
> >
> > Supersedes PRODUCT(8).md Revision 0.5 for review purposes only. Founder decisions D01–D30 and LG-D07–LG-D11 recorded; historical supersessions preserved. Formal concept sign-off, financial commitments, legal evidence and launch approvals remain pending.
> 
> เอกสาร Concept สำหรับประเมินขอบเขตและส่งต่อ Pre-SDLC ไม่ใช่ BRD/TDD ที่อนุมัติแล้ว ไม่ใช่ผลสำรวจตลาดหรือคำวินิจฉัยทางกฎหมาย แหล่งอ้างอิง: `PRODUCT(2).md` Revision 0.1 ลงวันที่ 25 December 2026 และ Product Discovery Round 1–6 (D01–D30), PRODUCT(8).md Revision 0.5 และ Legal Review Round 2 (LG-D07–LG-D11) ที่ผู้ก่อตั้งยืนยัน 26 December 2026
> 
> <!-- impeccable:product-schema 1 -->
> 
> ## Platform
> 
> web
> 
> ## Stack
> 
> Revision 0.1 ระบุ Static HTML/CSS สำหรับงานออกแบบหน้าบ้าน; production stack และผลกระทบจากการเปลี่ยน payment model ให้ตรวจสอบกับ ARCHITECTURE.md แยกต่างหาก ไม่ถือว่าการแก้ PRODUCT.md เป็นการอนุมัติหรือแก้ ADR โดยอัตโนมัติ แนวทาง Content & Storefront First ยังคงใช้เป็นหลักในการจัดลำดับงาน
> 
> ## Users
> 
> - **หน้าบ้าน — ผู้ซื้อกาแฟ:** ค้นหา เปรียบเทียบ ซื้อและติดตามเมล็ดกาแฟจากโรงคั่วรายย่อยในไทย
> - **Roaster Portal:** โรงคั่วจัดการหน้าร้าน สินค้า ออเดอร์ การยืนยันเงิน และข้อพิพาท
> - **System Admin:** Platform Operator ตรวจสอบผู้ขาย บัญชีรับเงิน ควบคุมความเสี่ยงและจัดการข้อพิพาท
> 
> ## Product Purpose
> 
> Membership-based specialty coffee marketplace และ community ที่ช่วยให้โรงคั่วมีช่องทางขายต้นทุนคาดการณ์ได้ และผู้ซื้อได้รับประสบการณ์ค้นพบกาแฟและซื้อขายที่ตรวจสอบได้
> 
> ## Positioning
> 
> Fixed fees for roasters. Better value for coffee lovers. Trusted commerce for everyone.
> 
> เป้าหมาย GP 0% สำหรับยอดขายสินค้า; ค่าสมาชิกมีโควตา ไม่สัญญาว่าค่าใช้จ่ายทั้งหมดคงที่ การจ่ายค่ากาแฟเป็น Direct Payment ให้โรงคั่ว ส่วน Seller-backed Refund Commitment อยู่ภายใต้สัญญาและ Launch Gates ห้ามสื่อสารว่าเป็น escrow หรือรับประกันเต็มจำนวน
> 
> ## Operating Context
> 
> หนึ่งโรงคั่วต่อออเดอร์ โรงคั่วจัดส่งเอง รับเงินตรง และเป็นผู้คืนเงินลำดับแรก Platform จัดการ Order, Verification, Risk และ Dispute โดยไม่ถือเงินซื้อสินค้า ช่วง Pilot ใช้ Invitation-only 5 โรงคั่ว ฟรีตามเกณฑ์ผลสำเร็จและงบที่อนุมัติ
> 
> ## Capabilities and Constraints
> 
> - UI ภาษาไทยเป็นหลัก; scope และ tier อยู่ในหัวข้อ 9
> - Hard gates สำหรับ Live Commerce: Legal L3 (รวมข้อกำหนดก่อนหน้าที่เกี่ยวข้อง), Payment, Financial Risk, Pilot Budget, Governance Readiness และ Operational & Seller Readiness
> - พัฒนาภายในด้วยข้อมูลจำลองได้ที่ L0; ห้ามเปิดเว็บไซต์สาธารณะ เก็บข้อมูลจริง เปิดขาย หรือเก็บค่าสมาชิกจนกว่าจะผ่าน gate ของกิจกรรมนั้น (§12.2)
> - ราคา แพ็กเกจ โควตา งบดำเนินงาน และเงื่อนไขเชิงปฏิบัติยังไม่อนุมัติ
> 
> ## Brand Commitments
> 
> ชื่อ Coffee Collective เป็น working name; trademark/domain ยังไม่ตรวจสอบ ไม่มีข้อผูกพันด้านโลโก้หรือน้ำเสียง
> 
> ## Evidence on Hand
> 
> ไม่มีข้อมูลผลสำรวจ ราคาผู้ให้บริการ API สัญญาโรงคั่ว ผลทดลอง ยอดขาย หรือผลตรวจสอบกฎหมายจริงในแหล่งที่ใช้ ห้ามสร้างรีวิว ตัวเลข หรือคำรับรองที่ทำให้เข้าใจว่าเป็นข้อมูลจริง
> 
> ## Product Principles
> 
> ยึดผู้ซื้อสำหรับหน้าบ้าน โรงคั่วสำหรับ Portal และความปลอดภัย/ความโปร่งใสสำหรับ Admin; ดูหัวข้อ 3
> 
> ---
> 
> ## Revision 0.6 change record
> 
> - Confirmed LG-D07–LG-D11 (§15.1): food compliance before selling; staged legal gates; enforce seller remedies without paying for seller default; take down and coordinate recall using existing modules; separate complaint and remedy status.
> - Keep D01–D30, direct payment, free 5-roaster pilot, GP 0% target and deferred subscriptions. FEAT-15 remains superseded; no new module. Expand VAL-03/04/05/06/07/14–19/25/44/49–53 and add only VAL-54–58 for distinct evidence.
> - Resolve DOC-01–09 from Legal Review Round 2; precise disposition in §16. Formal legal review and external evidence remain pending.
> 
> ### Retained Revision 0.5 change record
> 
> Founder consultation summary (not a written legal opinion): replace company-funded protection with Seller-backed Refund Commitment, expand complaints and marketplace governance. D26–D30 confirmed; no formal sign-off. D02/D04–07/D09/D18 and SR-D02 are superseded insofar as they establish company-funded protection; D11–13 retained only for seller remedies and subject to legal review. D14/D15 remain superseded. SR-D01 retained for evidence review, SR-D03 decision SLA retained but platform payout SLA superseded, SR-D04 retained, SR-D05 retained for Seller/Dispute and Unified Action Queue without compensation.
> 
> | ID | Historical decision disposition |
> |---|---|
> | SR-D01 | Retained: credible evidence review without seller confirmation; no automatic paid status. |
> | SR-D02 | Superseded: no compensation or protection reserve. |
> | SR-D03 | Partially superseded: decision SLA retained; platform payment SLA removed. |
> | SR-D04 | Retained: verified seller account only, no third-party accounts in pilot. |
> | SR-D05 | Retained grouping and queue; Dispute owns complaint resolution, not company compensation. |
> 
> ## 1. Executive summary
> 
> Coffee Collective เป็นตลาดเมล็ดกาแฟ specialty แบบคัดเลือกผู้ขายสำหรับไทย มีรายได้ระยะยาวจาก Seller Subscription และ Consumer Membership แทนการหัก GP โดยเริ่มด้วย Direct Payment ผ่าน Order ของ Platform และ Seller-backed Refund Commitment (หากผ่านการตรวจสอบและอนุมัติ) ไม่ต้องพักเงินซื้อสินค้าหรือรอ PSP conditional payout ใน MVP
> 
> เป้าหมายคือธุรกิจรายได้ประจำที่ผู้ก่อตั้งเริ่มทำควบคู่กับงานหลักได้ ไม่ถือสต็อก ไม่อุดหนุนราคากาแฟเพื่อเร่ง GMV และไม่แบกความเสี่ยงที่วัดไม่ได้ ช่วง Free Pilot เน้นพิสูจน์ trust, seller utility, buyer demand และ unit economics มากกว่ารายได้ระยะสั้น
> 
> สถานะของข้อความในเอกสาร:
> 
> - **Confirmed (C):** ผู้ก่อตั้งยืนยันแนวทาง D01–D30 และ LG-D07–LG-D11 ไม่เท่ากับ formal sign-off หรือผล validation
> - **Retained (R):** ขอบเขต Revision 0.1 ที่ไม่ถูกเปลี่ยน ยังเป็น draft
> - **Derived (D):** ผลคำนวณหรือพฤติกรรมที่จำเป็นเพื่อทำให้ข้อยืนยันสอดคล้องกัน; รายละเอียดต้อง review
> - **Proposed (P):** ข้อเสนอเพื่ออนุมัติ ไม่ใช่ requirement ที่ตกลงแล้ว
> - **Unvalidated (U):** สมมติฐานหรือหลักฐานที่ยังต้องตรวจสอบ; ดู VAL-01–58
> 
> ## 2. Problem and opportunity
> 
> | Actor | Problem | Desired outcome |
> |---|---|---|
> | Roaster | ค่าธรรมเนียมตามยอดขายและงานจัดการผ่าน social media | ค่าสมาชิกคาดการณ์ได้ หน้าร้านที่แชร์ได้ และจัดการออเดอร์สะดวก |
> | Buyer | ค้นหากาแฟหลายร้าน ไม่แน่ใจรสชาติ/ความน่าเชื่อถือ จ่ายแล้วกลัวไม่ได้รับสินค้า | ค้นพบและซื้อซ้ำง่าย ผู้ขายผ่านการตรวจสอบ มีหลักฐานซื้อขายและช่องทางช่วยเหลือ |
> | Platform | Cold start สองฝั่งและต้นทุนต่อออเดอร์แม้ไม่มีรายได้ | ควบคุมความเสี่ยงและงบ พิสูจน์ willingness to pay และรายได้ประจำ |
> 
> สมมติฐาน U: โรงคั่วไทยรายย่อยบางส่วนต้องการต้นทุนช่องทางขายที่ทำนายได้มากกว่าการลด GP เพียงอย่างเดียว; seller-led acquisition ช่วยแก้ cold start; ผู้ซื้อยอมโอนตรงเมื่อเห็นข้อมูลผู้ขาย/สิทธิที่โปร่งใส ทั้งหมดยังไม่ยืนยันด้วยการสัมภาษณ์หรือทดลองจริง
> 
> ## 3. Product principles
> 
> - Fair Commerce — คงเป้าหมาย GP 0% ไม่หักยอดขาย; แสดงราคา ขนส่ง และค่าบริการให้โปร่งใส
> - Trusted Commerce — ช่องทางร้องเรียนและสิทธิผู้ซื้อตามสัญญา/กฎหมายไม่ขึ้นกับสมาชิก
> - Membership First — Subscription + Included Order Quota และ Coffee Club เมื่อพิสูจน์คุณค่า
> - Seller-led Growth — โรงคั่วแชร์หน้าร้านให้ลูกค้าเดิมโดยสมัครใจ ไม่บังคับผูกขาด
> - Profit First — ไม่สัญญา unlimited usage หรือ subsidy; ควบคุมต้นทุนและความเสียหาย
> - Asset-light — ผู้ขายรับผิดชอบสินค้า สต็อก ส่งมอบ และรับเงินตรง; Platform ไม่ถือ commerce funds
> - Evidence First — Verified badge ระบุสิ่งที่ตรวจแล้ว; ไม่สร้างประวัติหรือรีวิวปลอม; ไม่ให้สลิปเพียงอย่างเดียวเป็นหลักฐานรับเงินสำเร็จ
> 
> ## 4. Actors and value proposition
> 
> | Actor | Value / responsibilities |
> |---|---|
> | Roaster / Seller | หน้าร้านและช่องทาง discovery; ยืนยันออเดอร์ เงินเข้า และ tracking; คืนเงิน/แก้ไขปัญหาเป็นลำดับแรก |
> | Free Buyer / Coffee Explorer | ค้นหา ซื้อ ติดตาม เปิดข้อพิพาท; ช่องทางร้องเรียนและสิทธิตามสัญญา/กฎหมายโดยไม่ต้องซื้อสมาชิก |
> | Coffee Club Member (later) | สิทธิที่พิสูจน์คุณค่าแล้ว เช่น member pricing และ early access (P) |
> | Platform Operator | ตรวจสอบ/อนุมัติผู้ขาย บัญชี หลักฐาน ความเสี่ยง และข้อพิพาท; กำกับดูแลผู้ขายและสินค้า |
> | Business Partner | Affiliate, sponsorship, events (P/later) |
> | Slip Verification Provider | ตรวจหลักฐานธุรกรรมตามความสามารถและเงื่อนไขที่ยืนยันแล้ว |
> | Logistics Provider | ข้อมูลการจัดส่ง/หลักฐานส่งมอบ โดยโรงคั่วรับผิดชอบแก้ไข |
> | PSP (later) | ทางเลือก automation/settlement ที่ต้อง validate แยกจาก MVP |
> 
> ## 5. Business model and pricing redesign
> 
> ### 5.1 Confirmed commercial direction
> 
> | Component | Direction | Source |
> |---|---|---|
> | Founding Roaster | ฟรีช่วง Pilot 5 ราย ภายใต้งบที่อนุมัติและ graduation criteria; ไม่มีวันสิ้นสุดตายตัว | D03, D10, D16, D21–22 |
> | Seller plans (หลัง Pilot) | Subscription + Included Order Quota; ไม่คิด GP ตามยอดขาย | D17, R0.1 |
> | Quota exhaustion | ซื้อ Prepaid Order Package หรือ Upgrade โดยสมัครใจ; ไม่เรียกเก็บ overage อัตโนมัติ | D23 |
> | Permanent free seller plan | ยังไม่เปิดจนกว่ามีข้อมูล Pilot | D24 |
> | Buyer purchase | ซื้อฟรี ช่องทางร้องเรียนไม่ขึ้นกับสมาชิก | D26–28 |
> | Coffee Club | คงอยู่ แต่เปิดหลังพิสูจน์คุณค่า | D19 |
> | Seller refund funding | ผู้ขายคืนเงินตามสัญญาและกฎหมาย; Platform ไม่จัดโครงการจ่ายแทนกรณี seller default; ไม่ตัดความรับผิดของ Platform เอง | D26/27 |
> | Pricing | ออกแบบใหม่ทั้งหมด ทดลองราคาและสัมภาษณ์ระหว่าง Pilot ก่อนอนุมัติจริง | D20, D25 |
> 
> D21 เปลี่ยนเงื่อนไขระยะเวลาใน D16: ไม่กำหนดวันจบ Pilot แต่ต้องจำกัดงบและความเสี่ยง ไม่ใช่ฟรีตลอดไปโดยไม่มีเงื่อนไข ค่า subscription ของ Platform และ prepaid usage package ต้องแยกจากเงินซื้อสินค้า; ไม่ใช่ wallet ที่ใช้จ่ายซื้อสินค้าจากร้าน
> 
> ### 5.2 Superseded pricing
> 
> ราคา Starter ฟรี (5 สินค้า/10 ออเดอร์), Standard 590 บาท/เดือน, Professional 1,490 บาท/เดือน, Coffee Club 99 บาท/เดือน หรือ 990 บาท/ปี จาก Revision 0.1 **ยกเลิกการใช้เป็น baseline** ตาม D20; ไม่ใช้ประกาศขายหรือประมาณรายได้จริง จำนวน plan, สิทธิ, ราคา, โควตา และอายุ package เป็น TBD (VAL-38–40, 44) ไม่รับประกัน unlimited orders
> 
> ### 5.3 Pricing discovery
> 
> - Cost-based: วัดต้นทุน verification (รวม API retries และขั้นต่ำแพ็กเกจ), support, infra, dispute และ governance cost
> - Value-based: วัดเวลาที่ประหยัด ต้นทุนขายสุทธิที่ลดลง และความสะดวกในการขายให้ลูกค้าเดิม
> - Willingness to pay: ทดสอบข้อเสนอราคา/โควตาจริงและความตั้งใจซื้อ ไม่เท่ากับยอดชำระจริง
> - Competitive comparison: เทียบต้นทุนรวมของช่องทางเดิมในเงื่อนไข comparable; ไม่ใช้ราคา/GP สมมติเป็นข้อเท็จจริง
> 
> Proposed rules: แจ้งเตือนก่อนโควตาหมด; ไม่เปิดออเดอร์ใหม่ที่ต้องใช้โควตาเมื่อไม่มี entitlement เพียงพอ; ออเดอร์ที่รับไว้และสิทธิร้องเรียนและการเยียวยาจากผู้ขายยังคงอยู่แม้สมาชิก/โควตาหมด; กติกานับ quota (สร้าง/จ่าย/ส่งสำเร็จ/ยกเลิก), rollover, expiry, upgrade, downgrade และ refund subscription ต้องตกลงใน detailed design. โควตารายเดือนแยกจาก exposure ทางการเงิน
> 
> ### 5.4 Additional revenue / Coffee Club (retained optional)
> 
> Seller-funded member pricing, exclusive drops, early access, taste profile และ partner benefits ต้องพิสูจน์ผลประโยชน์สุทธิรวมค่าส่งก่อนเปิด paid club; ไม่ใช้เงิน Platform อุดหนุนส่วนลดเป็นหลัก. Affiliate อุปกรณ์กาแฟ, sponsorship ที่ระบุชัด, workshop/events, marketing services (ข้อเสนอใหม่), analytics รวมที่ใช้ข้อมูลได้อย่างเหมาะสม เป็นรายได้เสริมหลัง validate ไม่ถือเป็น forecast และไม่เพิ่มเข้า MVP โดยอัตโนมัติ
> 
> ## 6. Illustrative economics — all figures hypothetical
> 
> ### 6.1 Seller / Buyer value
> 
> Seller savings = ต้นทุนช่องทางเดิม − (subscription + optional quota package + payment costs + ค่าใช้จ่ายที่เกี่ยวข้อง) ภายใต้ยอดขายและบริการที่เทียบกันได้. Buyer net benefit = ส่วนลด/สิทธิที่ใช้จริง − ค่าสมาชิก − ส่วนต่างค่าจัดส่งและต้นทุนที่เกี่ยวข้อง. ไม่ใช้ค่าธรรมเนียมหรือราคาจากตัวอย่าง Revision 0.1 เป็นตลาดจริง
> 
> ### 6.2 Subscription unit economics
> 
> Let F = allocated recurring fixed service cost per seller, Q = included monthly orders, V = average verification cost/order (including retries), S = support cost/order, L = allocated complaint/governance cost per order (excluding support already counted in S).
> 
> Cost = F + Q × (V + S + L).
> Indicative price before other charges = Cost / (1 − target margin).
> 
> ตัวอย่างเพื่ออธิบายสูตรเท่านั้น: F=100, Q=50, V=2, S=2, L=1.50 บาท; Cost=375 บาท; target margin 50% → indicative price 750 บาท. **ไม่ใช่ข้อเสนอราคาขาย**. ยังต้องรวม billing fees, acquisition, founder labor, shared overhead, development, taxes และ free users ตามฐานที่ไม่ซ้ำกัน. Contribution ไม่ใช่กำไรสุทธิ
> 
> MRR = Σ(active paid sellers × recurring seller price by plan) + Σ(active paid buyers × recurring buyer price). Package/affiliate/marketing one-off revenues แยกจาก MRR. ช่วง Free Pilot subscription MRR = 0 สำหรับ 5 ราย; ไม่คาดการณ์รายได้จริง
> 
> ### 6.3 Free Pilot cost
> 
> แยก Development Budget และ Operating Budget; ไม่ตั้ง Protection Reserve ตาม D26. Economic cost รวมเวลาผู้ก่อตั้ง; cash burn นับเงินสดที่จ่ายจริง. งบยังไม่อนุมัติ (D22).
> 
> ## 7. User journeys (IDs retained)
> 
> | ID | Trigger → journey | Terminal outcome | Source / change |
> |---|---|---|---|
> | JRN-01 | Operator เชิญโรงคั่ว → ผ่าน L2 ก่อนเก็บข้อมูลจริง → ตรวจตัวตน บัญชี สัญญา และเอกสารอาหารตามประเภท → อนุมัติขายเมื่อผ่าน L3 และข้อกำหนดสินค้า | ผู้ขายที่ตรวจสอบแล้ว; สิทธิเปิดขายแยกจากการรับสมัคร | R0.1; D03,D10; LG-D07/08 |
> | JRN-02 | Seller ลงสินค้า ราคา สต็อก/lead time → ตรวจเอกสาร/ฉลาก/ข้อมูลอ้างอิงตามประเภท → เผยแพร่หรือเปิดขายตาม gate และสถานะ compliance | ข้อมูลพร้อมสั่งซื้อเมื่อผ่าน L3; ระงับหรือ take down เมื่อจำเป็น | Retained; LG-D07/10 |
> | JRN-03 | Buyer ค้นหา → single-seller order → seller ยืนยันสินค้า/กำหนดส่ง → โอนตรง → ตรวจสลิปและโรงคั่วยืนยันเงินจริง | ออเดอร์และหลักฐานการจ่ายถูกบันทึก | D01, D08, D14/D15 (superseded; historical trace only) |
> | JRN-04 | Seller เตรียมสินค้า → ส่งพร้อม tracking → ส่งมอบ → บันทึก Order Completion ตามหลักฐานและกติกาปฏิบัติการ | Order Completed ไม่สิ้นสุดสิทธิร้องเรียน/เยียวยาตามสัญญาหรือกฎหมาย; ไม่มี seller payout จาก Platform | D11–13 subject to legal review; D27/28; LG-D11 |
> | JRN-05 | ผู้ร้องเรียนแจ้งเรื่องเกี่ยวกับออเดอร์หรือไม่เกี่ยวข้อง → triage → ตรวจหลักฐาน → แจ้งผลและติดตาม remedy → หากไม่ปฏิบัติให้บังคับใช้สัญญา/ระงับผู้ขาย/แจ้งช่องทางใช้สิทธิ; กรณี safety ให้ take down และประสานผู้ซื้อที่ได้รับผลกระทบ | แยก Complaint Status กับ Remedy Status; บันทึกกรณีไม่ได้รับเยียวยาจริง | D28–30, SR-D01; LG-D09–11 |
> | JRN-06 | หลัง Pilot: เลือก plan → จ่ายค่าสมาชิกแยก → ใช้ entitlement → สมัครเพิ่ม quota/upgrade/ต่ออายุ/ยกเลิก | รายได้สมาชิกแยกจาก commerce funds | D16–25 |
> | JRN-07 | Buyer บันทึกความชอบ → ค้นพบกาแฟคล้ายกัน → ซื้อซ้ำ | Retention | Retained, later |
> 
> ## 8. Product model and navigation
> 
> - Buyer: Discover, Search, Roaster Store, Product Detail, Cart, Orders (payment instructions, evidence, tracking), Profile, Help/Dispute; Membership later.
> - Seller: Store, Products, Orders, Payment Confirmation (แทน Settlement Status ใน MVP), Support/Refund, Risk/Availability (P), Membership & Usage later.
> - Operator: Seller Invitation/Approval, Catalogue Moderation, Orders, Payment Verification/Reconciliation, Complaints/Disputes, enforcement history and usage reporting (capability required; UI detail P), Membership Administration later.
> - Public storefront ที่ยังไม่ผ่าน Live Commerce Gate ต้องไม่แสดงช่องทางชำระเงินจริงหรือคำรับประกันที่ยังไม่อนุมัติ
> 
> ## 9. Feature catalogue and requirement disposition
> 
> P0-F = foundation; P0-L = live pilot gated; P1 = post-pilot/validated growth; P2 = optional expansion. Tier เป็น planning recommendation ไม่ใช่ scope sign-off. Origin ของ FEAT-01–13 จาก Revision 0.1 คงไว้พร้อม decision references. FEAT-14 retained as governance, FEAT-15 is a historical identifier superseded by D26 (no implementation); FEAT-16 retained reporting identifier. LG-D07–LG-D11 extend existing capabilities only, no new module/FEAT required.
> 
> | ID | Outcome / feature | Journey | Tier / disposition | Original origin + new trace |
> |---|---|---|---|---|
> | FEAT-01 | Invitation-only onboarding; identity, bank and applicable roaster food compliance verification; versioned agreement before selling | JRN-01 | P0-F/L included; real data L2, sale L3 | Derived trust requirement; D03,D10,D16; LG-D07/08 |
> | FEAT-02 | Storefront/shareable link; ฟรีช่วง Pilot เท่านั้น | JRN-02 | P0-F included | Prior commerce concept; D16,D21,D24 |
> | FEAT-03 | Catalogue, stock, roast-to-order lead time; verify applicable product documents/label/claims before selling, moderation and take down/recall coordination | JRN-02/05 | P0-F/L included | Prior stock concern; LG-D07/10 |
> | FEAT-04 | Marketplace discovery/basic coffee filters | JRN-03 | P0-F included | Prior buyer value; retained |
> | FEAT-05 | Single-seller checkout, direct transfer, slip verification + seller confirmation, transaction/order matching | JRN-03 | P0-L included; replaces PSP checkout | Derived risk boundary; D01,D08,D14/D15 (superseded; historical trace only) |
> | FEAT-06 | Order acceptance, delivery promise, tracking/confirmation; order completion does not extinguish consumer rights; retain seller/terms and product reference necessary for remedy and recall | JRN-04/05 | P0-L included | D11–13,D27; LG-D10/11 |
> | FEAT-07 | PSP conditional payout and PSP reconciliation (future) | JRN-04/05 | P1 candidate; deferred, no longer pilot blocker in itself | User concern: paid but no goods; D01,D09; direct reconciliation obligation moved to FEAT-05, no exposure admission; seller governance and refund evidence in FEAT-14/08 |
> | FEAT-08 | All complaints incl. non-order, cancellation and seller remedies; separate Complaint/Remedy Status, actual proof, escalation/appeal, safety notifications and unresolved refund disclosure | JRN-05 | P0-L included; basic public complaint channel L1 as applicable | D26–30, SR-D01; LG-D09–11 |
> | FEAT-09 | Seller/buyer membership, billing, entitlement, usage and optional prepaid quota | JRN-06 | P1 staged; track pilot usage P0; paid billing deferred | User direction: subscription both sides; D16–25 |
> | FEAT-10 | Seller-funded member pricing | JRN-06 | P1 optional after validation | Proposed consumer value; D19–20,D25 |
> | FEAT-11 | Favorites, reorder, verified purchase reviews | JRN-07 | P1 retained; early verified reviews P, not approved P0 | Proposed retention |
> | FEAT-12 | Taste profile, similar coffee, personalized recommendations | JRN-07 | P1 retained later | Prior coffee intelligence concept |
> | FEAT-13 | Exclusive drops, partner benefits, advanced analytics | JRN-06/07 | P2 optional | Optional revenue/retention; D19 |
> | FEAT-14 | Seller governance, agreement, food compliance review, warning, product/seller suspension, termination/reinstatement, enforcement history and take down | JRN-01/02/05 | P0 foundation/live | D27–29, SR-D04/05; LG-D07/09/10 |
> | FEAT-15 | Historical compensation records/reserve reporting | JRN-05 | Superseded; not implemented | D26 supersedes D02/D05/SR-D02 |
> | FEAT-16 | Basic usage/governance statistics, including separate complaint closure and actual remedy outcomes; support manual regulatory submissions | JRN-01/03/05 | P0 basic capability; exact metrics/format pending | D28/29; LG-D08/11 |
> 
> Excluded from MVP: platform custody/escrow, seller payout service, voluntary platform-funded buyer protection or seller-default compensation scheme (does not waive independent contractual, statutory or tort liability), paid subscription billing engine, permanent free seller plan, multi-seller checkout. Future PSP study is not an approval to switch payment modes. Direct Payment order reconciliation remains P0-L regardless of FEAT-07 deferral.
> 
> ## 10. Trusted commerce and payment
> 
> ### 10.1 Seller-backed Refund Commitment (D26–D30)
> Buyer orders from one verified seller; seller accepts stock and delivery promise; platform displays approved payee and applicable seller terms; buyer transfers directly; slip API checks evidence and seller confirms receipt; seller fulfills. Seller is responsible for refunds and remedies under contract, policy and law. Platform receives complaints, reviews evidence, coordinates and enforces contractual measures. No voluntary platform-funded buyer protection or seller-default compensation scheme, seller-default guarantee, protection reserve or custody. Platform may still be liable for its own contractual breach, statutory duties or wrongful acts. Disclose seller identity, total price, delivery terms, seller refund obligation and the fact that seller may not refund before payment; no implication of escrow or guaranteed refund. Statutory rights and independent platform liability are not waived.
> 
> ### 10.2 Complaint and dispute resolution
> Accept all complaint categories, including non-order complaints: non-delivery/lost shipment, wrong/damaged/incomplete goods, quality, misleading information, payment, misconduct, safety and other. Category does not determine refund entitlement. Complaint may reference an order, seller or product, or none where appropriate. Provide accessible complaint channel and evidence submission; exact anonymous/guest policy pending. Triage, investigate, request seller response, record decision and required remedy, track actual seller compliance/refund evidence, escalate non-compliance, communicate outcome and close with reason. Case closure is not proof of refund. No automatic refund or voluntary seller-default payment by Platform; independent liabilities are handled separately under applicable law. Operator may evaluate credible payment evidence without seller receipt confirmation (SR-D01), without automatically marking paid. Seller remedies may include refund, replacement or correction subject to policy and law.
> 
> D30: platform review within 3 business days after complete evidence; seller remedy within 3 business days as applicable. These operational SLAs must not extend any shorter statutory deadline or delay urgent protective action. Urgent channel for safety/fraud or other serious issues; immediate triage and protective action proposed, exact response target pending. Record receipt, completeness, decision, notification, deadlines and actual remedy. D12 historical seven-day non-delivery reporting window is subject to legal validation; never use it to reject all complaints or restrict statutory rights. Define calendar, SLA start, evidence standards, appeal and actual remedy/deadlines before release of the relevant activity.
> 
> **LG-D09 / LG-D11 — unresolved seller refunds and independent status dimensions.** If a seller fails/refuses to provide a required remedy, record overdue/unfulfilled remedy, apply contractual enforcement (including seller suspension for established non-compliance), preserve existing orders/complaints, and communicate the decision, current remedy outcome and applicable consumer complaint/legal recourse channels to the buyer. No platform-funded seller-default refund. The platform must not misrepresent administrative closure as the buyer having been made whole. Review/appeal and escalation policy pending VAL-16/25/50/53; no removal of statutory rights.
> 
> | Dimension | Proposed MVP states (details and transitions TBD in BRD) | Rule |
> |---|---|---|
> | Complaint Status | Submitted, Under Review, Decision Issued, Escalated, Closed | Track procedural progress; closure requires reason, communication, escalation if unresolved and evidence. |
> | Remedy Status | Not Determined, Not Applicable, Required/Pending, Overdue, Fulfilled, Unfulfilled | Fulfilled only with verified actual performance; partial remedy stays pending/overdue as appropriate with amount and evidence. Closed + Unfulfilled is allowed after policy escalation; reopening/appeal covered by procedure. |
> 
> Consumer remedy matrix (VAL-04/14/19): determine eligibility and remedy from actual facts, applicable law and reviewed seller terms. Non-delivery/lost shipment: refund or reship as applicable; wrong, incomplete or damaged goods: correction/replacement/refund as applicable; unsafe products: take down/recall coordination and appropriate remedy; misleading claims: correct listing and appropriate remedy; taste preference: policy and statutory rights; duplicate/wrong payment: investigation and return of money by proper recipient where applicable. Do not promise automatic refund for each complaint type; no blanket deadlines.
> 
> ### 10.3 Payment verification and exceptions
> Retain D08: slip verification API plus seller actual receipt confirmation for normal fulfillment. Match receiver, amount, time, transaction reference and order; detect reuse across orders; provider capability unverified. Wrong account, duplicate, under/overpayment, late/expired transfer, outage and mismatch enter manual exception queue; late transfer refund/replacement policy pending VAL-11. Preserve evidence, no automatic Paid Confirmed from complaint decision. SR-D04: only account matching verified seller identity; no third-party accounts during pilot. Reverify changes, retain original order payee snapshot and audit.
> 
> ### 10.4 Marketplace governance and reporting
> Verify seller identity, location, real social channels, approved payee, applicable food compliance and versioned seller agreement before selling. Before collecting real seller data, approve L2 baseline data handling and identification of the contracting entity. Public verified badge describes checks, not guarantee. Operator may warn, suspend product, suspend seller or terminate selling rights under contract, recording reason, evidence, actor, timestamps, notice and outcome. Suspension blocks new sales and invalidates public visibility/cache; preserve existing orders, refunds, complaints and lawful access. Review/reinstatement and urgent action policy pending. Unified Action Queue covers verification, payment exceptions, complaints, overdue seller remedies and enforcement; no separate engine. Store usage statistics (registered/active users and sellers, order counts/value, complaint categories, resolution times, seller refunds, enforcement actions); metric definitions, retention, privacy and regulatory reporting format pending. No data warehouse required; manual preparation/submission of required reports is acceptable where compliant.
> 
> **LG-D07 / LG-D10 — food compliance and safety.** Before a roaster or specific product is enabled for sale, operator checks a legal/food-advisor-approved checklist tailored to seller role, production/packing premises and product category, including permits/registrations, food serial number only where required, label and claims, and validity/review date as applicable. Record applicability, evidence/reference, check result and reason; block affected seller/product sale for missing, expired or failed required checks. Do not require identical documents or an FDA number from every seller. Verified badge must identify the actual scope of checks; no blanket safety certification.
> 
> Operator uses existing Catalogue/Seller/Complaint/Order capabilities for notice, take down and recall coordination: record notice and source, identify affected product/lot or production period when applicable, promptly disable affected listings/order entry, preserve evidence/orders, identify affected buyers using order/product references, coordinate seller instructions and notify affected buyers through approved channels, log notification/outcome and escalate to competent authority when required. Seller owns product traceability and recall execution as applicable; platform assists, and retains its independent duties. Reinstatement requires documented clearance. Review checklist, notice/appeal, urgent triage, traceability and scenario tests before sale (VAL-50/54/57). Pilot may use manual reviewed lists and notifications; no dedicated recall engine or warehouse.
> 
> ### 10.5 Stable high-level business rules
> | ID | Revision 0.6 rule | Trace |
> |---|---|---|
> | BR-01 | Invite and verify seller/payee, applicable food documentation and versioned agreement before enabling sale; actual data only after L2 prerequisites. | D03, SR-D04, D27/29; LG-D07/08 |
> | BR-02 | Before payment show seller identity, total price, delivery promise, verified payee, applicable terms and seller refund limitations; no seller-default guarantee or waiver of statutory rights/independent platform liability. | D01,D26/27; LG-D09 |
> | BR-03 | Cancellation, late delivery and other complaints handled under applicable seller terms and law; Order Completion or internal SLA does not extinguish statutory rights. | D27/28/30; LG-D11 |
> | BR-04 | Direct payment to seller; future PSP conditional payout deferred. | D01 |
> | BR-05 | All complaints have evidence, traceable decision, separate Complaint and Remedy Status; closure alone is not fulfillment; safety notice/take down and affected-buyer coordination. | D28/30, SR-D01; LG-D10/11 |
> | BR-06 | Complaint access and applicable seller remedies independent of membership; no platform cap on seller obligations or voluntary seller-default compensation; independent platform liability preserved. | D26–28; LG-D09 |
> | BR-07 | Seller responsible for remedies; platform coordinates and enforces contract, suspends seller for established non-compliance under policy, informs buyer of unresolved remedy and recourse; cannot guarantee actual refund. | D26/27/29; LG-D09 |
> | BR-08 | No wallet or merchandise fund custody. | D01 |
> 
> Proposed operational rules: PR-01 verify seller/payee; PR-02 preserve existing obligations during suspension; PR-03 distinguish slip and receipt; PR-04 preserve complaint access regardless of membership; PR-05 audit seller refunds and prevent duplicate remedy; PR-06 transparent seller terms and platform limitations; PR-07 periodic pilot budget review. Detailed BRD pending.
> 
> ### 10.6 Minimum legal controls (existing modules and operating procedures)
> 
> These are design requirements/validation tasks, not findings of actual legal compliance. Use existing Seller, Catalogue, Order, Payment, Complaint, CMS, Identity, Admin and reporting capabilities; manual pilot checklists and reviewed policy documents are sufficient when compliant.
> 
> | Area | Minimum required control/evidence | Reference |
> |---|---|---|
> | Operating entity and regulation | Identify platform operator/controller and contracting party before operating/collecting real data; assess business/commercial registration, ETDA classification, required notifications and ongoing reporting, direct-marketing registration/exceptions for platform and each seller, and tax obligations by activity. Complete any required filings by statutory deadline; free pilot/small size is not an automatic exemption. | VAL-03/07/51/55/56 |
> | Consumer terms and contracts | Version public terms, seller agreement, refund/cancellation, complaint/appeal and safety procedures; display seller identity, total cost, delivery promise and limitations before payment; retain applicable order terms and agreement acceptance evidence (actor, version, time). No waiver of mandatory rights. | VAL-04/05/14–19/25/52/53 |
> | Privacy and security | Before any actual collection identify controller/processor roles, purposes/legal basis, privacy notices and required consent where applicable, minimum data and role-limited access, retention/deletion, subject rights process, vendor agreements as appropriate, cross-border transfers, incident/breach notification workflow and applicable deadlines. Cover seller identity/bank, order, slip and complaint evidence, usage statistics, cookies and future personalization. Validate privacy/security for each added data purpose before activation. No blanket consent or unnecessary document copying. | VAL-06/13/51 |
> | Payment and independent liability | Validate actual funds flow/provider contract; no holding, routing, debiting or transferring merchandise funds on behalf of seller in MVP, even in exceptions. Preserve independent platform liability; reviewed contingency procedure without a protection scheme. | VAL-01/02/04/13/47 |
> | Safe products and content rights | Verify relevant food requirements and evidence before sale; notice/take down/recall coordination, approved content licenses, review trademark/domain and claims before public use. | VAL-54/57/58 |
> | Accounting and monetization | Separate seller sales/refunds from platform fees; verify invoicing, VAT/WHT as applicable, reporting and prepaid service entitlement classification; no paid plan until its L4 release. | VAL-07/44/51 |
> 
> ### 10.7 PSP shortlist — deferred, unconfirmed
> Stripe Connect, T2P, Opn/Omise, 2C2P remain unverified future candidates, not pilot dependencies.
> 
> ## 11. MVP boundaries
> 
> **Foundation:** public content/CMS, storefront, product catalogue, discovery, seller invitation/verification and agreement, basic complaint channel, product/seller suspension, audit and usage statistics. L0 internal synthetic data only; L1 public catalog-only mode with no actual payment instructions; L2 controlled real seller onboarding after its prerequisites, with applicable food checks before sale. Architecture scope reviewed independently.
> 
> **Live pilot (gated):** 5 invitation-only roasters, one seller/order, direct transfer, API slip checking + seller receipt confirmation, order acceptance/fulfillment/tracking, seller-first dispute/refund, seller refund evidence, broad complaint handling with separate status dimensions, applicable food compliance, enforcement and take down/recall coordination, governance and usage reporting, cost tracking and manual-assisted operator workflows. No paid plans during Pilot.
> 
> **After validation:** seller subscription/usage quota/package, then Coffee Club/benefits; payment automation as warranted, not tied irreversibly to a phase.
> 
> **Out of scope:** ERP, hardware integration, multi-seller checkout, inventory warehouse, own logistics, wallet/custody, GP-based main model, voluntary platform-funded seller-default refund guarantee (independent platform liabilities not excluded), native apps, paid ranking auction, platform-funded free shipping, complex AI, international commerce, company-funded seller-default claims payout, permanent seller free tier, paid billing engine and conditional payout in MVP.
> 
> ## 12. Go-to-market and validation
> 
> ### 12.1 Proposed delivery sequence
> 
> | Phase | Outcome | Exit / dependency |
> |---|---|---|
> | 0 — Foundation / Validate | Content, storefront/catalogue; interviews and curated sourcing; no live payment | L0 internal; L1 before public; L2 before seller data/onboarding; progress L3 and other launch gates in parallel |
> | 1 — Outcome-based Free Pilot | Direct Payment and approved seller refund commitment; 5 roasters | L3 and all Live Pilot gates; collect actual demand/cost/quality data |
> | 2 — Seller Monetization | Subscription + included quota + optional package/upgrade | Pilot review and L4 seller monetization gate |
> | 3 — Consumer Monetization | Coffee Club / member benefits | L4 consumer monetization gate |
> | 4 — Scale | Optional PSP automation, conditional settlement, recommendations, partners | Evidence of value, independent provider/legal approval |
> 
> Sequence P; PSP automation may be advanced if evidence warrants and scope change approved. Content-first does not authorize live checkout.
> 
> ### 12.2 Launch and monetization gates (none passed)
> 
> | Gate | Minimum evidence for release | Owner (proposed) | Status |
> |---|---|---|---|
> | Legal (L0–L4, detailed below) | Staged written legal/compliance review and applicable evidence; no gate passed by this draft | Founder + legal/accounting/food advisor | L1–L4 BLOCKING for their activities |
> | Payment | Provider capability/contract, sandbox and controlled tests verifying recipient/amount/reference, duplicates, outages, wrong/late transfers and seller reconciliation | Product/Engineering | BLOCKING |
> | Financial Risk | Approve operating risk, fraud/late-payment exceptions and contingency for independent legal liabilities; no protection reserve | Founder + PM | BLOCKING |
> | Pilot Budget | Approved development/operations budget, cash/time ceilings and success criteria | Founder + PM | BLOCKING |
> | Governance Readiness | Verify complaint channel, separate remedy status, seller agreement/verification, applicable food compliance, enforcement, take down/recall, audit, usage reporting and urgent handling | Founder + Operator | BLOCKING; retained as required launch gate, consistent with previously confirmed capabilities (LG-D07–11) |
> | Operational & Seller Readiness | 5 real invited and verified sellers agree to refund/risk rules; run end-to-end tests, resolve support/escalation and onboarding terms | Founder + Operator | BLOCKING |
> | Seller Monetization | Graduated pilot; measured costs, tested paid offer/quotas, acceptable contribution and signed pricing/billing terms | Founder | PENDING |
> | Consumer Monetization | Demonstrated benefits/consumer willingness to pay, seller-funded commitments and approved subscription conditions | Founder | PENDING |
> 
> **LG-D08 — staged Legal Gate (does not replace other launch gates).** Approval is activity-based and cumulative for applicable controls. L0 is permissible in design, not a record of formal project approval. All L1–L4 evidence and approvals pending; if stages overlap, close requirements of each relevant stage before the activity begins.
> 
> | Legal stage | Activity that can start only after approval | Minimum exit evidence / validation | Status |
> |---|---|---|---|
> | L0 — Internal development | Design, estimation, internal development/testing with synthetic data; no public operations or actual seller/buyer data | Scope authorization for internal work; synthetic test plan; legal requirements recorded for downstream stages | Design GO; formal authorization not recorded |
> | L1 — Public foundation | Public informational site/catalogue; no live commerce | Identified operator; assessed ETDA/other registration applicability to this stage, completion of required actions; website terms/privacy/cookie handling and content rights; accessible complaints when applicable; real visitors' data only with VAL-06 controls in place | BLOCKING |
> | L2 — Real seller onboarding | Invite/collect actual seller data and enter seller contracts; no sale enabled yet | Identified contracting entity, applicable stage registrations, reviewed seller agreement/onboarding notice, security/privacy before collection, checklist and procedure for identity/bank/food verification. After collection, record actual completed seller verification before authorizing sale at L3. | BLOCKING |
> | L3 — Live commerce | Enable checkout/payment instructions and actual orders for approved seller/product only | Written legal classification incl. VAL-01/02, fully approved consumer/seller terms and disclosures, applicable registrations, verified seller/payee and food-product evidence; security for order/slip/complaint data, refund matrix, tested governance/recall/complaint procedures; all parallel live gates in the preceding table satisfied | BLOCKING |
> | L4 — Monetization | Charge for seller subscription/prepaid quota and/or consumer membership, independently per plan | L3 remains current; approved respective monetization gate, reviewed subscription/renewal/cancellation/refund, billing/tax rules and any changed legal/data obligations; no automatic conversion | BLOCKING before respective monetization; deferred from free pilot |
> 
> Before each release, record accountable owner, scope/activity, legal assessment and evidence references, mandatory notifications/filings with receipt or documented non-applicability, acceptance/test results, outstanding issues and approval/date. Legal advice is required for unresolved applicability; no draft wording or founder scope decision closes a legal obligation. Reassess upon material changes, new law or phase transition. No live checkout/payment instructions before L3, Payment, Financial Risk, Pilot Budget, Governance Readiness and Operational & Seller Readiness gates pass and founder authorizes launch. L4 requires the relevant existing Seller/Consumer Monetization Gate. No public promise of platform-funded seller-default compensation. If legal review rejects seller-backed model, reopen decisions.
> 
> ### 12.3 Outcome-based Pilot (D16, D21–22, D25)
> 
> No fixed end date. Define success criteria and approve budgets before launch; review periodically (monthly proposed). Graduate after evidence supports paid model and founder approves; iterate if there is a credible improvement within approved budget; pause/stop if budget, legal or operational safety limits reached. Honor existing orders/claims; notify sellers transparently before changing commercial terms. Founding free access not guaranteed forever and no automatic conversion/charge.
> 
> | Dimension | Proposed graduation evidence (not approved thresholds) |
> |---|---|
> | Acquisition | 5 verified participants; prior interview target 20 sellers is proposed |
> | Engagement | ≥4 active roasters (define active and observation window) |
> | Demand | ≥100 completed orders; observe repeat purchase; no inference of long-term fraud rate from small sample |
> | Paid conversion readiness | ≥3 sellers accept concrete price/quota offer; acceptance not actual revenue |
> | Payment reliability | Defined representative test suite covering critical failures, reconciliation complete; ≥99% verification accuracy previously proposed, metric and denominator TBD, no tolerance for known wrong-account/duplicate acceptance |
> | Trust and risk | No unresolved case beyond policy without documented escalation; outstanding complaints and seller remedy outcomes reviewed; cases handled under approved process |
> | Economics | Actual cost, seller value and usage distribution measured; candidate offer shows positive contribution under tested scenarios |
> | Governance | All launch approvals active, budget/stop-loss respected, founder approves transition |
> 
> Pilot review evidence must include active usage, costs, refunds/complaints, enforcement and usage statistics, buyer feedback and price tests. D22 requires costing before approval; no fixed 20,000 THB operating budget. Pricing study during Pilot is not authorization to charge.
> 
> ## 13. Risks and controls
> 
> | Risk | Control / validation |
> |---|---|
> | Non-delivery / bogus seller | Invite-only verification, delivery promise, tracking, seller refund commitment and contractual enforcement after gates |
> | Direct transfer cannot be reversed by Platform | Transparent payee, seller terms, no escrow or refund guarantee, contractual recourse |
> | Slip fraud/reuse/wrong account | API and seller confirmation, matching/duplicate detection, controlled changes, exception workflow |
> | Theft of credentials or account change | Re-verify before new instructions; restrict/admin audit (details TBD) |
> | Exposure concurrency/late-payment leakage | track open claims and handle late transfers; no financial admission checks |
> | Seller refuses or cannot refund | Disclose limitation, record unresolved remedy, contractual enforcement and escalation; no platform guarantee |
> | Customer assumes full refund | disclose seller responsibility, no platform guarantee and statutory rights; legal wording |
> | Lost shipment / false claim / duplicate refund | evidence, seller resolution, manual review, record seller refunds and outcomes |
> | Cold start | curated 5 sellers, shareable storefront, interviews and seller-led acquisition |
> | Sellers/buyers won't pay | free capped pilot, test real price offers and membership value |
> | Unbounded free pilot | budget ceiling, graduation/iterate/pause, periodic review; no automatic conversion |
> | Competitor pricing changes | fixed subscription cost/value comparison, specialty discovery |
> | Stale stock | confirm stock and lead time, monitor cancellations |
> | Support/verification costs grow | usage metering, included quota, no unavoidable overage; measure costs |
> | Transactions move off-platform | transparent eligibility and voluntary convenience, no exclusivity |
> | Legal/privacy/tax/food compliance | L0–L4 stage prerequisites, independent applicability review and required filings; verified applicable seller/product documents and take down/recall coordination; no legal conclusions assumed |
> | Unsafe product already sold | Identify affected orders, preserve evidence, notify buyers and coordinate seller recall/authority escalation where required; manual pilot procedure |
> | Administrative case closure mistaken for actual refund | Separate Complaint Status and Remedy Status; proof, escalation, transparent unresolved outcome and recourse |
> | Platform independent liability | Reviewed terms preserve statutory/contract/tort liability; operating contingency and escalation separate from seller-default compensation |
> | PSP future unsuitable | provider written validation, no dependency for current checkout; revisit only with evidence |
> 
> ## 14. Success metrics
> 
> Define metric source, denominator, period, owner and target before pilot. Proposed measurement set:
> 
> - Acquisition/retention: onboarded/active sellers, seller-led referrals, repeat buyers, completed orders, free-to-paid conversion, churn, CAC/payback.
> - Trust: verified payment matching completeness, incorrect/duplicate acceptance, non-delivery rate, claim rate, resolution time, seller refunds, unresolved remedies and enforcement outcomes; track unresolved/late cases. Report complaint closure separately from actual remedy fulfillment (denominator = cases requiring remedy; pending/overdue/unfulfilled visible), and safety notices/take-down/recall coordination outcomes.
> - Risk: unresolved seller remedies, repeat complaints, enforcement actions and operating/legal contingency risks.
> - Economics: verification calls/cost per order, support time/cost, infra and onboarding cost, seller cost savings, buyer net savings, contribution/order and per-seller plan, cash burn vs approved budget, MRR after monetization.
> - Reconciliation: every accepted payment/order and seller refund/complaint outcome must be explainable and auditable; test critical exceptions before live service.
> 
> Targets in §12.3 proposed; actual results unknown. No claims of achieved performance.
> 
> ## 15. Decisions, assumptions, validation and approval status
> 
> ### 15.1 Founder decision register (confirmed direction, not formal sign-off)
> 
> | ID | Confirmed decision | Feature / policy trace |
> |---|---|---|
> | D01 | Direct Payment ผ่าน Order ของ Platform | FEAT-05,07; BR-04,08 |
> | D02 | Historical — superseded by D26–28: ชดเชยแบบจำกัดวงเงินจากเงินบริษัท | FEAT-08,15; BR-06 |
> | D03 | Invitation Only คัดเลือกโรงคั่วเอง | FEAT-01; BR-01 |
> | D04 | Historical — superseded by D26–28: คุ้มครองสูงสุด 1,000 บาทต่อออเดอร์ | FEAT-08,14,15; BR-06 |
> | D05 | Historical — superseded by D26–28: ประเมินเงินสำรองจาก Exposure ก่อน | FEAT-15; Financial Risk Gate |
> | D06 | Historical — superseded by D26–28: คุ้มครองเฉพาะไม่ได้รับสินค้า | FEAT-08 |
> | D07 | Historical — superseded by D26–28: ออเดอร์เกิน 1,000 บาทซื้อได้ แต่คุ้มครองสูงสุด 1,000 | FEAT-05,08; BR-02,06 |
> | D08 | Slip Verification API ร่วมกับโรงคั่วยืนยันยอดจริง | FEAT-05 |
> | D09 | Historical — superseded by D26–28: โรงคั่วคืนเงินก่อน Platform ชดเชยเมื่อไม่ดำเนินการ | FEAT-08; BR-07 |
> | D10 | Pilot 5 โรงคั่วแรก | FEAT-01,14; Operational & Seller Readiness |
> | D11 | พัสดุสูญหายคุ้มครอง โดยโรงคั่วแก้ไขก่อน | FEAT-06,08; historical wording retained only as seller remedy under D27, subject to legal review |
> | D12 | แจ้งข้อพิพาท 7 วันหลังพ้นกำหนดส่งมอบ | FEAT-06,08,14; VAL-15: historical non-delivery reporting window, subject to legal review, never a blanket statutory cutoff |
> | D13 | ให้โรงคั่วแก้ไข 3 วันทำการ | FEAT-08 |
> | D14 | Superseded: remove THB 3,000 seller exposure limit; no seller/platform admission caps | FEAT-14/15 |
> | D15 | Superseded: remove automatic capacity-based order stop; manual incident pause remains | FEAT-05/14/15 |
> | D16 | Founding Roaster ฟรีช่วง Pilot ภายใต้งบ/เงื่อนไข; ระยะเวลาปรับตาม D21 | FEAT-01,02,09 |
> | D17 | Subscription + Included Order Quota | FEAT-09 |
> | D18 | Historical — superseded by D26–28: Platform รับต้นทุน protection จากรายได้รวม ไม่เก็บค่าแยก | FEAT-08,09,15 |
> | D19 | คง Coffee Club แต่เปิดหลังพิสูจน์คุณค่า | FEAT-09,10,13 |
> | D20 | ออกแบบราคาใหม่ทั้งหมด | FEAT-09,10; pricing superseded |
> | D21 | ไม่กำหนดเวลา ใช้เกณฑ์ความสำเร็จแทน | FEAT-09; Pilot policy |
> | D22 | ประเมินต้นทุนก่อนอนุมัติงบ | §6.3; Pilot Budget Gate; VAL-33/47 |
> | D23 | ซื้อ Prepaid Order Package หรือ Upgrade โดยสมัครใจเมื่อโควตาหมด | FEAT-09 |
> | D24 | ไม่เปิด Permanent Free Plan ตอนนี้ รอข้อมูล Pilot | FEAT-02,09 |
> | D25 | ทดลองราคาและสัมภาษณ์ระหว่าง Pilot ก่อนอนุมัติราคาจริง | FEAT-09; Seller/Consumer Monetization Gates |
> | D26 | No company-funded compensation; seller-backed refund commitment | FEAT-08; BR-06/07; FEAT-15 superseded (historical only); applies to voluntary seller-default scheme, independent liability preserved |
> | D27 | Seller remedies under contract, policy and law; no platform THB 1,000 cap | FEAT-01/08; BR-02/07 |
> | D28 | All complaint types including non-order | FEAT-08; BR-05 |
> | D29 | Warn, suspend product/seller, terminate selling rights with reason | FEAT-03/14; BR-01/05 |
> | D30 | Review within 3 business days of complete evidence; seller remedy within 3 business days as applicable; urgent channel | FEAT-08/14; BR-05/07 |
> 
> Round references: D01–05 = Round 1; D06–10 = Round 2; D11–15 = Round 3; D16–20 = Round 4; D21–25 = Round 5; D26–30 = Round 6.
> 
> **Legal Review Round 2 — founder confirmation, 26 December 2026** (separate namespace; no renumbering or overwriting D01–D30).
> 
> | ID | Confirmed direction | Trace |
> |---|---|---|
> | LG-D07 | ตรวจสอบเอกสารตามประเภทโรงคั่วและสินค้า ก่อนอนุญาตให้ขาย | FEAT-01/03/14; BR-01; VAL-54; L2/L3 |
> | LG-D08 | แบ่ง Legal Gate เป็น L0–L4 ตามกิจกรรมที่เปิดใช้งาน | §12.2; VAL-03/06/55/56 |
> | LG-D09 | บังคับใช้สัญญา ระงับผู้ขาย และแจ้งช่องทางใช้สิทธิเมื่อผู้ขายไม่คืนเงินจริง โดย Platform ไม่จ่ายแทน | FEAT-08/14; BR-02/06/07; VAL-04/25/50/53 |
> | LG-D10 | รองรับ Take Down และประสานแจ้งผู้ซื้อที่ได้รับผลกระทบผ่าน Existing Modules | FEAT-03/06/08/14; BR-05; VAL-57 |
> | LG-D11 | แยก Complaint Status ออกจาก Remedy Status | FEAT-08/16; BR-03/05; VAL-53 |
> 
> All five decisions confirmed as product direction, not release authorization or signed legal opinion. Detailed rules (e.g. state names, document matrix, deadlines and workflow) remain subject to review.
> 
> ### 15.2 Proposed rules / unresolved decisions
> 
> | Topic | Proposed or open | Decision / gate |
> |---|---|---|
> | Operating risk | fraud, late-transfer treatment, incident suspension and contingency policy; no reserve or admission caps | Financial Risk |
> | Complaint operations | Evidence, seller remedy eligibility, SLA calendar, urgent handling, appeal and actual refund proof | Legal/Governance |
> | Seller/product verification | Exact seller/payee and food-document applicability matrix, checks/expiry, cadence and badge wording; seller/product approval required before selling | L2/L3; VAL-08/54 |
> | Operating entity / filings | Actual company, applicable registrations/notifications, responsible person and deadline | L1/L2/L3; VAL-03/55/56 |
> | Data and content | Data map, legal bases, privacy/security, retention and IP terms applicable before each activity | L1/L2/L3/L4; VAL-06/58 |
> | Product safety | Safety evidence, affected-order identification, appeal/reinstatement, notification and authority routing | L1/L3; VAL-50/57 |
> | Pilot | Monthly review; 100 orders, 4 active, 3 accept paid offer; 20 interview target; budget/thresholds not approved | Pilot Budget |
> | Price | Number of plans, price, quota, counting/expiry/rollover, prepaid package and cancellation, trial transition terms | Seller Monetization |
> | Coffee Club | Benefit bundle, discounts and willingness-to-pay, actual pricing | Consumer Monetization |
> | MVP review | FEAT-14/08 grouping and unified queue; FEAT-15 remains superseded; FEAT-11 verified reviews promotion; detailed Operator UI | Founder review |
> | Product | Trademark/domain, accessibility standard, target geography details, founder time/launch schedule | Founder review |
> | Architecture | Impact of direct payment, risk controls, data retention, quota metering on chosen stack/ADR | Architecture review |
> 
> ### 15.3 Unvalidated assumptions
> 
> Thai roaster demand, buyer trust in direct transfer, operational feasibility of five sellers, acceptable seller-backed commitment, cost/accuracy/legal availability of slip API, legal permissibility of seller-backed model, ability to enforce seller obligations, manageable claim frequency, seller/consumer willingness to pay, viable contribution, actual hosting/support/marketing costs, partner income, and founder capacity all remain unvalidated. Founder reported legal consultation; written legal opinion, provider contract, interviews and live tests not verified.
> 
> ### 15.4 Validation register VAL-01–58
> 
> States: Blocking = must close before the specified activity/gate (default L3/live launch for existing live controls); Confirmed direction = design decision only; Derived = calculated, validate enforcement; Pending = policy/evidence not closed; Unvalidated = empirical assumption. Proposed owner/exit evidence below does not imply actual assignments or results.
> 
> | ID | Validation question | Current status | Evidence / due gate |
> |---|---|---|---|
> | VAL-01 | Seller-backed model and platform legal classification | Blocking | Written legal review; prior company-funded model superseded |
> | VAL-02 | Direct payment role/payment-services obligations | Blocking | Legal review of actual funds flow; Legal |
> | VAL-03 | Digital platform notification, ETDA obligations and applicability by activity/size | Blocking | Reviewed checklist incl. filing type/deadline/required terms, receipt or documented lawful non-applicability; L1 then update L3/L4; VAL-51 ongoing reports |
> | VAL-04 | Consumer rights, refund/cancellation remedy matrix, buyer disclosures and independent Platform liability | Blocking | Reviewed statutory/contractual remedies, fair terms, seller identity/total price/payment wording, explicit non-guarantee without waiver; checkout evidence and policy tests; L1 applicable terms, L3 full |
> | VAL-05 | Seller agreement, food/product obligations, refund and contractual enforcement | Blocking | Reviewed agreement incl. safety/recall, IP, data, notice/appeal, suspension and existing obligations; L2 before signing, L3 enforcement test |
> | VAL-06 | PDPA and data governance before actual collection | Blocking | Operating entity/controller and processor roles, data inventory, purposes/legal bases, notices, applicable consent, access/retention/deletion, rights process, vendor/transfer assessment, incident/notification procedure and tests; L1 before any actual visitor data, L2 before seller data, L3 before order/slip/complaint, L4 new uses as applicable |
> | VAL-07 | Seller sales/refund records, platform accounting/tax and applicable reporting | Blocking | Reviewed accounting/tax classification & documentation, registration and seller-reporting obligations as applicable; relevant stage before operations, L3 full and L4 paid plans (VAL-44/51) |
> | VAL-08 | Verify approved seller account ownership/relationship | Blocking | Verified account onboarding test; Payment |
> | VAL-09 | Detect forged and reused slips | Blocking | Duplicate/fraud test suite; Payment |
> | VAL-10 | Match amount/receiver/reference to order | Blocking | Reconciliation/exception tests; Payment |
> | VAL-11 | Wrong, duplicate, expired/late payments | Blocking | Safe exception policy/test; Payment/Risk |
> | VAL-12 | Secure bank account change | Blocking | Reverification and access test; Payment |
> | VAL-13 | Slip Verification API feasibility, data fields, reliability, cost | Blocking | Provider terms, pricing and integration proof; Payment |
> | VAL-14 | Non-delivery/lost shipment seller remedy | Confirmed direction D27/28; evidence pending | Reviewed eligibility and refund/reshipment rights matrix; L3 |
> | VAL-15 | Historical 7-day non-delivery reporting window | Pending, launch blocker | Legal review; no blanket complaint deadline and order completion does not extinguish rights; L3 |
> | VAL-16 | Evidence and decision criteria across complaint categories | Blocking | Evidence, appeal, exception and closure tests; no inaccurate statement of resolution; L3 (L1 complaint policy as applicable) |
> | VAL-17 | Complaint review and seller remedy SLA | Confirmed direction D30; evidence pending | Calendar, start, legal deadline precedence, urgent handling and staffing tests; applicable stage, L3 full |
> | VAL-18 | Fraud and duplicate seller refunds | Blocking | Evidence and exception tests |
> | VAL-19 | Wrong/damaged/incomplete goods and other complaints | Confirmed direction D28; evidence pending | Reviewed remedy matrix incl. statutory consumer rights, safety and routing; L3 |
> | VAL-20 | Historical THB 1,000 cap | Superseded D26/27 | No platform cap; seller obligations reviewed |
> | VAL-21 | Seller exposure admission limit | Superseded | No seller cap |
> | VAL-22 | Aggregate exposure admission limit | Superseded | No aggregate cap or platform compensation |
> | VAL-23 | Historical protection reserve | Superseded D26 | No reserve; operating contingency under VAL-47 |
> | VAL-24 | Automatic capacity-based order stop | Superseded | No automatic financial stop; manual incident procedure |
> | VAL-25 | Seller contractual enforcement and unresolved refund escalation | Blocking | Agreement and tested enforcement/suspension, preserved open orders, notice to buyer of unresolved status and available recourse; LG-D09; L3/Governance |
> | VAL-26 | Dispute support cost per order | Unvalidated | Actual time and expense logs; Seller Monetization |
> | VAL-27 | Seller willingness to join new platform | Unvalidated | Interview and 5 verified participants; Operational |
> | VAL-28 | Seller acceptance of refund and verification policy | Unvalidated | Documented acceptance; Operational |
> | VAL-29 | Seller willingness to bring existing buyers | Unvalidated | Referral trials and engagement; Pilot |
> | VAL-30 | Buyer trust in direct payment | Unvalidated | Interviews, checkout feedback/conversion; Pilot |
> | VAL-31 | Buyer trust in seller-backed commitment | Unvalidated | Buyer interviews and complaint outcomes |
> | VAL-32 | Seller and buyer willingness to pay membership | Unvalidated | Test real price offers and conversion; monetization |
> | VAL-33 | Pilot duration and budget | Partial D21,D22 | Outcome-based duration confirmed; budget ceiling/approval pending; Pilot Budget |
> | VAL-34 | Actual variable cost/order | Unvalidated | Logs incl. retries, support and governance; Seller Monetization |
> | VAL-35 | Fixed cost/seller | Unvalidated | Allocated recurring cost, no double count; Seller Monetization |
> | VAL-36 | Seller willingness to pay | Unvalidated | Tested concrete offers; Seller Monetization |
> | VAL-37 | Average and distribution of orders/seller | Unvalidated | Actual usage under pilot operating budget and capacity (not exposure limits); Seller Monetization |
> | VAL-38 | Plans and included quota | Pending | Price/usage design reviewed; Seller Monetization |
> | VAL-39 | Quota exhaustion management | Confirmed direction D23; details pending | Voluntary upgrade/package, define blocking/expiry; Seller Monetization |
> | VAL-40 | Contribution margin target | Pending | Approved cost model/target; Seller Monetization |
> | VAL-41 | CAC and churn | Unvalidated | Acquisition/retention cohorts; Seller Monetization / monitor after launch |
> | VAL-42 | Coffee Club value proposition | Unvalidated | Benefit tests and seller commitments; Consumer Monetization |
> | VAL-43 | Consumer willingness to pay | Unvalidated | Tested offers and economics; Consumer Monetization |
> | VAL-44 | Subscription billing, prepaid entitlement, tax and cancellation | Pending | Reviewed contracts, billing/renewal/refund and tax documents; L4 before respective paid plan |
> | VAL-45 | Affiliate and marketing revenue feasibility | Unvalidated | Partner evidence and costs; Growth |
> | VAL-46 | Pilot success/graduation criteria | Pending, launch blocker | Founder approved thresholds and review cadence; Pilot Budget |
> | VAL-47 | Maximum pilot budget and stop-loss | Pending, launch blocker | Approved cash/time/risk ceilings and pause policy; Pilot Budget/Risk |
> | VAL-48 | Founding Roaster transition to Paid Plan | Pending, launch blocker | Accepted pilot terms, voluntary paid conversion and notice; Pilot Budget/Operational |
> | VAL-49 | Complaint access including non-order and urgent cases | Blocking | Channel, routing, privacy/evidence and urgent escalation tests; L1 applicable public channel; L3 full/Governance |
> | VAL-50 | Product/seller suspension, termination and reinstatement | Blocking | Contract review, authorized warning/suspension/appeal tests preserving existing orders and complaints; VAL-57 safety details; L3/Governance, L1 moderation as applicable |
> | VAL-51 | Usage statistics definitions and required ongoing regulatory/tax reporting | Blocking | Legal checklist, reporting owner/calendar, metric definitions (closure vs remedy), privacy/retention, manual export and report tests; L1 as applicable, L3 full/Governance; L4 reassess |
> | VAL-52 | Seller agreement acceptance/version and enforcement history | Blocking | Evidence of actor/version/time and authorization tests; L2 agreement, L3 enforcement/Governance |
> | VAL-53 | Independent Complaint and Remedy Status, remedy proof and unresolved-case disclosure | Blocking | State transition tests (Closed + Unfulfilled; incomplete payment not Fulfilled), escalation/appeal and buyer recourse messaging; no platform-funded seller-default payment; L3/Governance |
> | VAL-54 | Applicable roaster and food product compliance before sale | Blocking | Advisor-approved category/role/premises/product matrix; seller and product evidence checklist, validation/expiry review, sale-blocking test; L2 procedure and L3 actual approval |
> | VAL-55 | Direct marketing registration applicability for platform and each seller | Blocking | Reviewed duties/exemptions by actor/activity; required registration receipts or documented non-applicability before regulated activity; L1/L2 as applicable, L3 full, L4 reassess |
> | VAL-56 | Operating entity and company/commercial registration | Blocking | Named legal operator/controller, contracting authority, relevant registrations/permissions and tax responsibility; before public activities/contracting/real data (L1/L2 as applicable), L3 reaffirm |
> | VAL-57 | Notice and Take Down / Product Safety & Recall | Blocking | Reviewed notice/urgent procedure, product disablement, affected-order identification and buyer notification evidence, manual recall coordination and authority route as applicable; L1 moderation and L3 scenario test/Governance |
> | VAL-58 | Trademark and content/IP licensing | Blocking for relevant release | Search/rights review, decision on working name and license/permission for platform/seller content; L1 before public use; L2 seller agreement, L3 product content |
> 
> Consolidation of the previous review's proposed VAL-54–64 (not previously adopted): food → VAL-54; direct marketing → VAL-55; entity → VAL-56; PDPA → expanded VAL-06; ETDA → expanded VAL-03/51; recall → VAL-57; consumer remedy → VAL-04/14/19; platform liability & disclosure → VAL-04/53; IP → VAL-58; tax → VAL-07/44/51. No IDs VAL-01–53 removed or renumbered. No duplicate standalone compliance modules.
> 
> VAL-32 is broad membership demand; VAL-36 and VAL-43 are segment-specific pricing evidence, not duplicates to double-count. Confirmed VAL entries still need operational/legal verification. All launch gate approvals must be recorded with evidence; no checkbox is closed by draft wording alone.
> 
> ### 15.5 Sign-off and handoff
> 
> | Area | Status |
> |---|---|
> | D01–D30; LG-D07–LG-D11 | Founder directions recorded; superseded decisions marked |
> | Product Concept Revision 0.6 | Draft for Founder Review; formal sign-off NOT recorded |
> | Feature scope / new IDs / proposed rules | Review pending |
> | L0 | Internal design/development with synthetic data permissible; authorization not recorded |
> | L1 / L2 | Blocking public release / real seller onboarding respectively; evidence pending |
> | L3, Payment, Financial Risk, Pilot Budget, Governance Readiness | Blocking live commerce |
> | Operational / seller readiness | Blocking live commerce |
> | L4 | Blocking paid plans; deferred from pilot |
> | Pricing | Redesign; no approved prices |
> | Market / unit economics | Unvalidated |
> | Architecture impact and cost estimation | Pending |
> | Live commerce | NOT READY |
> 
> Next: review this draft; cp-architecture-design impact review of ARCHITECTURE.md (payment, reconciliation, risk/claims, future entitlements); cp-pm cost and budget estimation; external validations and cp-system-review for consistency. Formal founder concept sign-off before treating scope as approved. Prepare BRD/TDD for approved scope, then human sign-off before cp-setup and cp-to-stories. Foundation work can be separately authorized within L0; L1/L2 prerequisites apply to external activity. No live commerce sign-off implied.
> 
> ## 16. Source and scope traceability
> 
> Sources:
> - S01: PRODUCT(2).md, Revision 0.1, 25 December 2026 (baseline supplied file). Original founder directions: predictable seller cost, subscriptions both sides, prevention of paid-but-not-received; prior provisional concepts retained where not changed.
> - S02–S07: Founder Product Discovery Round 1–6 (D01–D30), current conversation. Decision register §15.1 is the definitive trace for confirmed changes; proposals in assistant summaries explicitly marked.
> - S08: PRODUCT(8).md Revision 0.5 (direct baseline); prior Legal Review Round 2 findings LG-01–13/DOC-01–09.
> - S09: Founder Legal Review Round 2 confirmation LG-D07–LG-D11, 26 December 2026. Confirmed scope as recorded in §15.1.
> - Related architecture: ARCHITECTURE.md Revision 0.5 is the previous companion design artifact; impact review pending; this revision does not modify/approve it.
> - Public regulatory reference points checked 26 December 2026 (not an exhaustive legal review or evidence of registration): [ETDA DPS FAQ](https://www.etda.or.th/th/contact/faq/Digital-Platform.aspx) and [ETDA marketplace notice](https://www.etda.or.th/th/pr-news/dps_press.aspx?feed=590fb9ad-c550-4bc5-9a56-459ad4891d74) (applicability including small platforms, additional requirements for designated marketplaces); [BOT payment oversight FAQ](https://www.bot.or.th/th/our-roles/payment-systems/payment-act-oversight/payment-faq0.html); [OCPB direct marketing/registration discussion](https://www.ocpb.go.th/news_view_en.php?nid=17498) and [OCPB Direct](https://ocpbdirect.ocpb.go.th/); [FDA food production premises guidance](https://food.fda.moph.go.th/for-entrepreneurs/production-premise/). Counsel must confirm current legislation, applicability, exemptions, filings and deadlines (including PDPA, food licensing/labels, tax and insurance classification).
> 
> | Baseline area | Disposition / trace |
> |---|---|
> | Positioning, users, Thai UI, asset-light specialty marketplace, single seller/order | Retained |
> | Storefront/catalogue/discovery, seller shareable link | Retained; D03,D16,D24 change access/commercial timing |
> | PSP checkout and payout as P0 blocker | Replaced by D01,D08; FEAT-07 deferred; direct reconciliation remains P0 |
> | User concern about non-delivery | Preserved; D26–30 replace historical D02,D04–07,D09,D18; seller remedies and no platform guarantee |
> | 10–20 pilot roasters | Superseded by 5 invite-only (D03,D10) |
> | Proposed Starter/Standard/Professional and Coffee Club prices/quotas | Superseded by D17,D20,D23–25; not approved |
> | Seller/buyer subscription and optional partner revenue | Retained; staged, D16–25; marketing services proposal |
> | Free Pilot fixed duration implication / 20,000 THB preliminary trial budget | Outcome-based D21; budget not approved D22 |
> | Membership benefits, member pricing, taste matching, verified reviews | Retained as staged/provisional; no P0 review promotion approval |
> | Prior JRN-01–07, FEAT-01–13, BR-01–08 | IDs retained; changed behavior described in §§7,9,10 |
> | Historical exposure/reserve capability | D05/D14/D15 superseded; FEAT-15 not implemented, no reserve/financial admission check. FEAT-14 governance + FEAT-16 reporting retained; manual incident pause and operating contingency only |
> | Legal Review Round 2 | LG-D07–LG-D11 incorporated into FEAT-01/03/06/08/14/16, BR-01–07 where affected, §12.2 and VAL evidence; no new module |
> | ERP, own logistics, wallet, purely GP marketplace | Excluded as before |
> | Hard PSP/legal gate | Legal L0–L4 by activity; Payment, Financial Risk, Pilot Budget, Governance and Operational/Seller Readiness retained as blocking live gates; monetization gates retained; no gate passed |
> | Customer, pricing, PSP and legal evidence | Not validated |
> 
> **Revision disposition:** consolidated concept only; public regulatory reference check limited to the sources above; no regulatory determinations, API vendor verification, evidence of seller readiness, legal sign-off or formal concept sign-off. PRODUCT(8).md Revision 0.5 is preserved. This revision is a separate review draft, not an automatic replacement of an approved baseline.
> 
> ### Document consistency review — Rev 0.6
> | Finding | Disposition (document only) |
> |---|---|
> | DOC-01 | JRN-04 and BR-03 distinguish operational order completion from consumer rights; obsolete D06 trace removed. |
> | DOC-02 | D10 refers only active seller/governance scope, not FEAT-15. |
> | DOC-03 | D22 refers to pilot budget §6.3 and VAL-33/47, not FEAT-15. |
> | DOC-04 | §15.2 grouping FEAT-14/08; FEAT-15 remains historical. |
> | DOC-05 | §16 clarifies no reserve/exposure implementation; operating contingency/incident pause only. |
> | DOC-06 | §9 and §10.1 distinguish seller-default scheme from independent platform liability. |
> | DOC-07 | §12.2 Governance Readiness explicitly blocking, no proposed/required discrepancy. |
> | DOC-08 | §15.5 includes Governance Readiness and staged legal gates. |
> | DOC-09 | VAL-06 and L1/L2 prerequisites prohibit real data collection without applicable PDPA controls. |
> 
> Document fixes incorporated; external/implementation closure still pending. Historical trace entries about FEAT-15 and old protection are intentionally retained only where marked superseded.
> 
> ## Revision 0.5 residual validation (System Review)
> 
> | Finding | Disposition / evidence required | Owner |
> |---|---|---|
> | SR-01 | Evidence review independent of seller confirmation retained; test VAL-08–13,16,18. | Product / Engineering |
> | SR-02 | Company-funded scheme removed; residual operating/legal risk and seller non-refund remain; VAL-47,53. | Founder / PM |
> | SR-03 | Slip API unverified; sandbox spike VAL-08–13. | Engineering |
> | SR-04 | Late payment policy pending VAL-11. | Product |
> | SR-05 | D30 replaces payout SLA; calendar, urgent routing and capacity pending VAL-17,49. | Product / PM |
> | SR-06 | Verified payee policy retained; tests pending. | Engineering |
> | SR-07 | Compensation/reserve module removed; seller refund evidence retained. | Architecture |
> | SR-08 | Unified queue retained; workload unverified. | PM |
> | SR-09 | Legal consultation reported, written sign-off pending. | Founder / Legal |
> | SR-10 | .NET 11 STS retained; compatibility/upgrade plan pending. | Architecture |
> | SR-18 | Seller may refuse refund; disclose limitation and define escalation/appeal (VAL-53). | Product / Legal |
> | SR-19 | Broad complaints and urgent safety handling require access, triage and SLA policy (VAL-49). | Product / Operator |
> | SR-20 | Suspension and reporting need authorization, cache and privacy tests (VAL-50–52). | Architecture / Legal |
> 
> All live gates remain pending/blocking; no formal sign-off. Incremental concept review only.
> 
> ## Revision 0.6 Legal Design Review
> 
> Method: subjective equally weighted 10-category design-readiness appraisal comparable to Round 2 (not legal compliance %, certification or release approval); scores reflect documented controls, not execution/evidence.
> 
> | Category | Rev 0.5 | Rev 0.6 | Residual evidence |
> |---|---:|---:|---|
> | Payment Model | 95 | 95 | Actual funds flow/provider contract and tests |
> | Protection Legal Structure | 95 | 95 | Written classification of actual seller-backed model |
> | Digital Platform Compliance | 85 | 92 | ETDA applicability, required filing/receipt and reports |
> | Consumer Protection | 85 | 92 | Counsel-reviewed remedy matrix, terms and tests |
> | Marketplace Liability | 80 | 92 | Independent liability review, disclosures, enforcement |
> | PDPA & Data Governance | 50 | 88 | Data inventory, notices, providers, security, rights/incident tests |
> | Seller Agreement | 85 | 92 | Actual enforceable contracts and versioned acceptance |
> | Food & Product Compliance | 35 | 88 | Category-specific checklist and real seller/product evidence |
> | Tax & Corporate Structure | 75 | 85 | Operator/entity, registration, accounting and tax advice |
> | Legal Governance & Gates | 95 | 98 | Named owners, procedures, evidence and actual stage approvals |
> 
> Overall: 917 points across 10 categories = 91.7/100, rounded to **92/100** (Rev 0.5: 77.5 rounded to 78; +14 rounded points). Business design GO; public operation and real data conditional on L1/L2; live commerce NO GO until L3 and all parallel gates pass; monetization deferred pending L4. No new module or paid plan added. Score is an advisory design judgment, with no legal effect.
