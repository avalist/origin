---
revision: 2
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS07
stories:
  "51":
    story_revision: 2
    depends_on: ["17", "18", "19"]
    dependency_revisions: {"17": 2, "18": 2, "19": 2}
  "52":
    story_revision: 2
    depends_on: ["51"]
    dependency_revisions: {"51": 2}
  "53":
    story_revision: 2
    depends_on: ["52"]
    dependency_revisions: {"52": 2}
---

# R1-FS07 — Product publishing and review

## 1. Objective, scope and non-goals

A brand that an operator approved publishes its own products. Publishing takes effect at once. Some versions go to a review queue first, because the system or an operator put them there, and a product in review is hidden until it passes.

Revision 1 required an operator to approve every version. It is delivered, and this revision replaces it. Read it with `git show 9a7362b:docs/specs/slice-r1-fs07.md`.

| Item | Included outcome |
| --- | --- |
| US-051 (#51) | An owner or authorized staff member publishes the exact draft, or unpublishes the product |
| US-052 (#52) | An operator puts a published product into review, and passes or refuses a version in review |
| US-053 (#53) | The brand sees status, reasons and history, corrects the draft and publishes again |

Removed from revision 1: approval of every version, the 12-month limit and the queue of approvals that end soon, the locked draft, recall, the separate "needs correction" decision, and withdrawal.

Not included:

- Public product pages, search and public media. A published product can be used in the brand's storefront and its preview. No public endpoint shows it.
- Freshness, and live price or availability changes (R1-FS10). Changing a price means publishing a new version until then.
- Suspending a brand, warnings and appeals (R1-FS09 and later).
- Evidence documents, claims checks and lists of forbidden words.
- Channels. See [R1-FS05](slice-r1-fs05.md) revision 3.

Everything is L0: Development and test hosts, synthetic data. The catalogue routes stay absent elsewhere.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| US-051 | BRD 1.3 §6 FEAT-03; PD-22; BRD-PD02/07; BR-R1-12; the publish and unpublish actions of US-020 |
| US-052 | FEAT-03, FEAT-14; PD-22; BRD-PD02/07; SR-PD01; TDD 1.3 §4.3 |
| US-053 | FEAT-03; BRD-PD02/07; BR-R1-12 |

The founder's direction of 2026-12-31 changed PD-22, LG-D07, BRD-PD02, BRD-PD07 and BR-R1-12. The documents hold the new wording.

GitHub `avalist/origin` #114 is the parent of #51–53. External prerequisites are #17, #18 and #19 at R1-FS06 revision 2, on `main`. The slice reuses brand approval, notices and owner emails from R1-FS05.

US-020 (#20) stays in R1-FS10 for what publishing means on public pages.

Internal order: US-051 → US-052 → US-053.

## 3. Business rules and acceptance

### Status

The latest version of a product decides alone. An earlier version never takes its place.

| Status | Shown | How it gets there |
| --- | --- | --- |
| `published` | Yes, while the brand is approved for the category | Published without a reason for review, or passed |
| `review` | No | The system or an operator put it into review |
| `refused` | No | An operator refused it, with a reason |
| `unpublished` | No | The brand took it down |
| `replaced` | No | A later version was published. Only earlier versions have this status. |

### Publishing

- The owner and staff with `products.manage` publish and unpublish.
- A draft can be published when `ProductDraft.Missing` is empty: no missing section and no retired term.
- Publishing copies everything that revision 1 copied, and the version never changes afterwards.
- The draft is always editable. Editing it changes nothing that is published.
- Publishing again replaces the latest version, also while that one is in review. The queue then holds only the new one.
- Publishing a draft that has not changed since the latest version is refused while that version is `published` or `review`, so a double click makes one version.
- Unpublishing works for `published`, `review` and `refused`. It also works while onboarding is paused or the brand has lost its approval.

### When a version goes to review

The system checks both rules at each publication. The first that applies is recorded as the cause.

| Cause | Rule |
| --- | --- |
| `first_product` | No version of any product of the brand has ever passed a review. Every product that the brand publishes before then goes to review. |
| `open_review` | The product's previous version still needs a review: it was in review or refused and did not pass later. Unpublishing or replacing it does not clear this. |
| `operator` | An operator put a published version into review, with a reason |

- Passing clears the need for review of that product. Its next version is published at once.
- Claims text is not a cause. A trusted brand's new claims appear at once, and an operator can only react.

### Reviewing

- An operator can put any latest version that is `published` into review. It is hidden at once. This works during a pause.
- An operator passes or refuses the version they saw. Refusing needs a reason.
- Passing needs, at that moment, a brand approval that covers the category, and no retired term in the version. If either fails, the operator can still refuse.
- Reasons are 10 to 1,000 characters, and the brand sees them.
- Brand requests cannot set a status, cause or decision.

### Access and notices

- Brands see only their own products. Operators need `listing.read` to look and `listing.decide` to act.
- Operators get a notice and an email when the system puts a product into review. Publishing again while the product is already in review sends no second one.
- The owner gets an email when an operator puts a product into review, passes it or refuses it. The email says only that there is news.
- The person who publishes sees at once whether the version is published or in review, and why.

### Scenarios

```gherkin
Feature: US-051 Publish a product

  Scenario: US-051-AC01 Publish at once
    Given a brand with a product that passed a review, and a complete draft
    When an editor with products.manage publishes the version they see
    Then a numbered version with exactly that content is published without an operator, and the action is audited

  Scenario: US-051-AC02 Incomplete draft
    Given a draft with a missing section or a retired term
    When an editor publishes it
    Then it is refused, every missing part is named, and nothing is recorded

  Scenario: US-051-AC03 Edit after publishing
    Given a published product
    When an editor changes the draft and its images
    Then the published version is unchanged until they publish again, and then only the new version counts

  Scenario: US-051-AC04 Unpublish
    Given a product that is published, in review or refused
    When an editor unpublishes it, also during a pause
    Then it is hidden at once and stays in the history

  Scenario: US-051-AC05 Only the right people
    When another brand, staff without products.manage, or a brand without a valid approval, category or stage approval publishes
    Then it is refused, and another brand's product looks like an unknown one

  Scenario: US-051-AC06 First product
    Given a brand without any version that passed a review
    When it publishes one or more products
    Then each is in review with the cause first_product, and none is shown

Feature: US-052 Review a product

  Scenario: US-052-AC01 Pass
    Given a version in review
    When an operator passes the version they read
    Then it is published at once, and the decision is audited

  Scenario: US-052-AC02 Refuse
    When an operator refuses it with a reason
    Then it stays hidden and the brand sees the reason

  Scenario: US-052-AC03 Put into review
    Given a published product
    When an operator puts it into review with a reason
    Then it is hidden at once, no earlier version appears, and the brand sees the reason

  Scenario: US-052-AC04 Only one outcome
    When two operators act at once, or one decides while the brand publishes again or unpublishes
    Then the first action counts, and the later decision is refused because the version changed

  Scenario: US-052-AC05 Passing is not possible
    Given the brand's approval or category has ended, or a term was retired
    When an operator passes the version
    Then it is refused with the cause and the version stays in review

  Scenario: US-052-AC06 Only operators decide
    When a brand session, or a person without listing.read or listing.decide, uses an operator route
    Then access is denied

Feature: US-053 Correct and track

  Scenario: US-053-AC01 Correct and publish again
    Given a version in review or refused
    When the brand edits the draft and publishes again
    Then the new version is in review with the cause open_review, and the earlier version, reason and decision are unchanged

  Scenario: US-053-AC02 No way around a review
    Given a version in review or refused
    When the brand unpublishes the product and publishes it again
    Then the new version is in review

  Scenario: US-053-AC03 Trust returns
    Given a product whose latest version passed
    When the brand publishes the next version
    Then it is published at once

  Scenario: US-053-AC04 The brand's approval ends
    Given a published product
    When the brand is no longer approved for its category
    Then the product is not shown, and it is shown again once the brand is approved for the category
```

## 4. Solution design

Paths are under `src/Modules/Catalogue` unless stated. Names of new types can change during implementation. Routes, columns, codes and events cannot without a spec revision.

### 4.1 Data

One migration in schema `catalogue`.

`listing_revisions` changes:

| Column | Meaning |
| --- | --- |
| `status` | One of the five values in §3 |
| `needs_review` | True from the moment a version goes to review until it passes. Refusing, unpublishing and replacing leave it as it is. |
| `review_cause` | `first_product`, `open_review`, `operator` or null |
| `review_reason`, `review_by`, `review_at` | The operator's reason and ID, both null for the system, and the time |
| `decided_by`, `decided_at`, `decision_reason` | The latest decision. The reason is empty for a pass. Cleared when an operator puts the version into review again; the audit record keeps the earlier one. |
| `passed_at` | The first time it passed. Never cleared. |
| `unpublished_by`, `unpublished_at` | Set by unpublishing |

- `submitted_by` and `submitted_at` keep their names and hold who published and when. `recalled_by` and `recalled_at` go.
- The table `listing_approvals` goes.
- A partial unique index allows one version per product that is `published` or `review`. An index on `(submitted_at, id)` for `review` rows serves the queue.
- `revision_variants`, `revision_terms` and `revision_images`, and their revoked permissions, stay as they are.

The previous version is the one with the highest number. Publishing sets it to `replaced` if it is `published`, `review` or `refused`, and leaves `unpublished` as it is.

Existing rows:

| Found | Becomes |
| --- | --- |
| Any version whose approval ever started | `passed_at` is that time |
| The newest version of a product, if `submitted` | `review`, cause `open_review`, `needs_review` |
| The newest version, if `rejected` or `correction_required` | `refused`, `needs_review` |
| Otherwise, the newest version with an approval that neither ended nor expired | `published` |
| Otherwise, the newest version | `unpublished`. `needs_review` unless its approval expired by itself. |
| Every other version | `replaced` |

If a recalled version is newer than the one that becomes `published`, it becomes `replaced` without `needs_review`. The migration deletes the approvals, so it cannot be undone. Only Development databases exist.

### 4.2 Transactions

- Publish, unpublish, decide and put into review lock the draft row first with `SELECT ... FOR UPDATE`, then load the latest version. Terms are locked after it with `FOR SHARE`, ordered by ID.
- Publishing evaluates both rules inside that transaction. `first_product` asks whether the brand has a row with `passed_at`. Two products published at the same time can both go to review, which is correct.
- Operator actions compare the revision's `version`. A version that is no longer the latest, or whose status changed, answers `listing_changed`.
- `ProductAccess.FindEditableAsync` loses its check for a waiting version, and so does `UploadProductImageHandler.FinishAsync`. They still take the draft lock.
- Unpublishing cannot use `ProductAccess.FindAsync` as it is, because that asks the gate and the brand approval. It checks only the caller's brand and right.
- The change, its audit record and its event commit together.
- Detached images from revision 1 stay as they are. An image that any version uses is never deleted by removing it from the draft.

### 4.3 What other modules read

- `IApprovedProducts` in `BuildingBlocks/Brands` becomes `IPublishedProducts`, and its records are renamed to match. The methods and fields stay. It returns products whose status is `published` and whose category `IVerifiedBrands` covers now.
- Content uses it unchanged otherwise. A product in review is left out of the storefront preview and blocks publishing the storefront, as an ended approval did in R1-FS08.

### 4.4 API

Under `/api/v1`. Unknown and foreign IDs give the same 404. Request bodies refuse unknown fields.

Brand, in the `/brand/products` group:

| Method and path | Result |
| --- | --- |
| `POST /{id}/publish` | Body: draft `version`. 201 with the version summary, whose status is `published` or `review`. |
| `POST /{id}/unpublish` | 204 |
| `GET /{id}/revisions` | Summaries, newest first: number, status, times, cause, operator's reason, decision reason |
| `GET /{id}/revisions/{revisionId}` and `.../images/{imageId}` | Unchanged |

- Removed: `POST /{id}/submit` and `POST /{id}/revisions/{revisionId}/recall`.
- `DraftResponse.review` and `ProductSummary` hold the latest version's ID, number, status, cause and reasons, or null. `CanEdit` goes. `CanSubmit` becomes `CanPublish`: nothing is missing and the draft differs from a latest version that is `published` or `review`.

Operator:

| Method and path | Permission | Result |
| --- | --- | --- |
| `GET /admin/listings` | `listing.read` | Paged with `PageCursor`. Filter `review` (default, oldest first) or `published` (newest first), so that an operator can find a product to put into review. |
| `GET /admin/brands/{brandId}/listings/{productId}` | `listing.read` | All versions, whether the brand covers the category now, and retired terms |
| `GET .../revisions/{revisionId}` and `.../images/{imageId}` | `listing.read` | Unchanged |
| `POST .../revisions/{revisionId}/review` | `listing.decide` | Body: `version`, `reason`. 204. |
| `POST .../revisions/{revisionId}/decide` | `listing.decide` | Body: `version`, `decision` (`passed` or `refused`), `reason`. 204. |

- Removed: `POST .../revisions/{revisionId}/withdraw`, the `endsOn` field and the approval state.
- Publishing and deciding need `brand_onboarding`. Unpublishing and putting into review do not. `public_publishing` is not asked, because nothing becomes public.
- Error codes: `listing_unchanged`, `listing_changed`, `listing_not_published`, `listing_brand_not_eligible`, `listing_term_retired` (409); `listing_incomplete`, `decision_invalid`, `reason_invalid` (400); `listing_unknown` (404). Removed: `listing_waiting`, `listing_decided`, `listing_not_waiting`, `listing_not_approved`, `ends_on_invalid`.
- `listing_not_published` answers unpublishing a product that is not up, and putting a version into review that is not `published`.
- Audit actions: `listing.published`, `listing.unpublished`, `listing.review_started`, `listing.decided`. `listing.published` records the resulting status. No content or reason is stored.

**The API contract breaks on purpose.** The two portals are its only clients and change on the same branch. `api:compat` against `main` therefore fails until the branch is merged. Its output must name only the routes and fields listed here and in R1-FS05 §5.7, and the PR says so. Do not relax the check or add old routes back.

### 4.5 Notices and email

| Event | Raised when | Effect |
| --- | --- | --- |
| `catalogue.listing_submitted.v1` | The system puts a version into review and the product was not in review before | Operator notices and emails |
| `catalogue.listing_decided.v1` | An operator puts a version into review, passes or refuses it | Owner email |

Names and fields stay, so that events in the outbox still work. Texts in `NoticeTemplates.cs` and `OwnerTemplates.cs` say "in review" and "news about a product", and name no brand or product.

### 4.6 Portals

Follow `DESIGN.md` "Back office" and the existing pages. All copy is Thai, and every status is a word.

```text
Brand portal
  Products      column: not published / published / in review / refused / unpublished
  Product page
    Status (top)      status, number, why it is in review or was refused   [publish] [unpublish]
    Missing parts     as today
    Sections          always editable; says when the draft differs from the latest version
    History           number, status, dates, reasons → read-only version

Admin portal
  Products (menu, row on Home)
    filter: in review / published    table: product, brand, category, cause, since
  Product page, full width
    Version n: content and images, with changes since the latest version that passed
    In review:  [pass] or [refuse] + reason
    Published:  [put into review] + reason
    History of versions and decisions
```

- Publishing saves unsaved edits first. Unpublishing, refusing and putting into review ask for confirmation.
- Before publishing, the page does not promise that the version appears at once. Afterwards it says which of the two happened and why.
- The refuse and review forms say that the brand sees the reason.
- Cover loading, empty, error, lost access, stale version and paused onboarding. Typed text stays after a conflict. Every page works by keyboard and at 390 px.

## 5. What later slices rely on

- R1-FS09 and R1-FS10 read the latest version and its status. There is one per product, so R1-FS10 no longer chooses between approvals.
- `published` alone is never permission to show a product in public. Freshness, restrictions and stage approval are separate checks.
- Suspending a product (US-033) is a separate restriction. Passing a review never lifts it.

## 6. Implementation Chunk Plan

C01 to C06 of revision 1 are delivered. One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C07 | Rules, migration, API, contract rename in Content, events, texts, API types. Deletes the submit, recall and withdraw features and `ListingApproval.cs`. | §§3, 4.1–4.5; `ListingRevision.cs`, `SubmitListing.cs`, `DecideListing.cs`, `ProductAccess.cs`, `ListListings.cs`, `ApprovedProducts.cs`, `ReviewNoticeHandler.cs` | — | US-051, US-052, US-053 through the API | U; I for Catalogue, Content and Notification, with `Smoke` for the migration and `Crash`; `api:check` | The whole cycle works through the API and old rows migrate |
| C08 | Brand portal: status, publish, unpublish, history, list column | §4.6 Brand; `ProductPage.tsx`, `ReviewPanel.tsx`, `ProductsPage.tsx`, `Products.test.tsx` | C07 | Brand side of US-051 and US-053 | Lint, format, types, Vitest, build for `roaster-portal` | A brand can finish the cycle, including error states |
| C09 | Admin portal: queue, filter, decision, put into review, labels | §4.6 Admin; `ListingsPage.tsx`, `ListingPage.tsx`, `DecisionForm.tsx`, `WithdrawForm.tsx`, `labels.ts` | C07 | Operator side of US-052 | Lint, format, types, Vitest, build for `system-admin` | An operator can finish every action, including error states |
| C10 | README, `docs/core-rules.md`, `DESIGN.md`, `docs/ARCHITECTURE.md`, final check of both slices | §§3–5, 7 | C08, C09, R1-FS05 C12 | Recheck all | Manual check in §7, then `node tools/verify.mjs` | Every criterion passes together |

After C07, types in the two portals fail until C08 and C09. That is expected on the branch. C08 and C09 can run in either order. R1-FS05 C10 to C12 are independent and can run before or after, but on the same branch. Nothing is merged before C10.

## 7. Verification

Confirmed test seams:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Catalogue` | Status changes, causes, reasons | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Catalogue` | Access, brand isolation, locks, races, frozen content, what Content sees, audit | Page behavior, mail delivery |

Existing portal and notification tests change only where behavior changed. No new portal tests are planned.

| Criteria | Check |
| --- | --- |
| US-051-AC01 to AC06 | I, plus U for causes |
| US-052-AC01 to AC06 | I, plus U for status changes. AC04 runs two requests at once. |
| US-053-AC01 to AC04 | I |
| Migration table in §4.1 | By hand against a copy of a Development database with one product in each earlier state |
| Notices, emails, portals | Manual check |

Manual check, with AppHost running, by mouse and keyboard, at desktop width and 390 px: publish a first product, publish a second one, pass the first, publish the second again, publish a third at once, edit and publish it again, put it into review, see it leave the storefront preview, refuse it, correct and publish, pass it, unpublish and publish again, pause onboarding and unpublish. Look at each notice and email in Mailpit.

## 8. Decisions, approvals and risks

Decided by the project developer on 2026-12-31, as business owner or with the founder's agreement:

1. An approved brand publishes products without an operator. Brand approval stays.
2. A product in review is hidden in every case, also when an earlier version was shown.
3. The system reviews a brand's first product, and a version that follows an open or failed review. Operators can put any published product into review.
4. "Needs correction" and "reject" become one refusal, and withdrawal becomes a review.
5. The 12-month limit goes. Freshness stays with R1-FS10.
6. The draft is not locked, and recall goes.
7. Publishing and unpublishing move here from US-020.
8. The test seams of revision 1 stay.

The project developer approved the rules, chunk plan and seams of revision 2 on 2026-12-31. They settle BRD-VAL-02/03, VAL-54/59 and TVAL-21 for synthetic data in this slice only. No real activity is authorized.

Risks:

- After one passed product, nobody checks claims, certificates or images before they appear. VAL-54 and VAL-59 must be settled before real listings.
- A refused product can be created again as a new product, which a trusted brand can publish at once. Operators must watch the published list.
- A wrong review hides a good product until an operator decides, and nothing limits how long that takes.
- Images of old versions add up until a retention period is set.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
