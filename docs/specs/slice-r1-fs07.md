---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS07
stories:
  "51":
    story_revision: 1
    depends_on: ["17", "18", "19"]
    dependency_revisions: {"17": 2, "18": 2, "19": 2}
  "52":
    story_revision: 1
    depends_on: ["51"]
    dependency_revisions: {"51": 1}
  "53":
    story_revision: 1
    depends_on: ["52"]
    dependency_revisions: {"52": 1}
---

# R1-FS07 — Product listing approval

## 1. Objective, scope and non-goals

A brand submits a complete product draft. The submission becomes a numbered version that never changes. An operator approves it, asks for corrections or rejects it, and can later withdraw an approval. An approval makes a version a candidate for publishing. It shows nothing in public.

| Item | Included outcome |
| --- | --- |
| US-051 (#51) | An owner or authorized staff member submits the exact draft, or recalls it while it waits |
| US-052 (#52) | An operator decides the exact version, sets the last day of an approval, and withdraws an unsafe approval |
| US-053 (#53) | The brand sees status, reasons and history, corrects the draft and submits a new version |

Not included:

- Evidence documents or declarations. See §3, "Evidence".
- Publishing, acknowledgement, the public pointer, freshness and live price or availability changes (R1-FS09, R1-FS10).
- Suspending a product or brand, warnings and appeals (R1-FS09 and later).
- Public endpoints, slugs, search and public media.
- Reminders before an approval ends, and deletion by age.
- New automated portal tests, and new worker tests except one. See §7.

Everything is L0: Development and test hosts, synthetic data. The catalogue routes stay absent elsewhere.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| US-051 | BRD 1.3 §6 FEAT-03; PD-22; BRD-PD02/07; BR-R1-12 |
| US-052 | FEAT-03, FEAT-14; PD-22; BRD-PD02/07; SR-PD01; TDD 1.3 §4.3 |
| US-053 | FEAT-03; BRD-PD02/07; BR-R1-12 |

GitHub `avalist/origin` #114 is the parent of #51–53. It matched the registry on 2026-12-30. All sources are at revision 1.

External prerequisites are #17, #18 and #19 at R1-FS06 revision 2. They are closed and their code is on `main`. This slice also reuses brand approval, notices and owner emails from R1-FS05.

Internal order: US-051 → US-052 → US-053.

## 3. Business rules and acceptance

### Submitting

- The owner and staff with `products.manage` can submit and recall.
- A draft can be submitted when `ProductDraft.Missing` is empty: no missing section and no retired term.
- Submitting copies the title, description, claims, notes, category, attributes, tastes, tags, variants with price and availability, images with their order and cover, and the brand's current public name.
- A product has at most one waiting version. While it waits, the draft and its images are read-only.
- Recalling a waiting version opens the draft again. The recalled version stays in the history and cannot be decided.
- After a decision the draft is editable again and holds what was submitted. The next submission gets the next number.

### Deciding

| Decision | Effect |
| --- | --- |
| Approve | The version counts as approved until its last day |
| Needs correction | The brand sees the reason and what to fix |
| Reject | The brand sees why the product does not qualify. It can still submit a new version. |

- A reason is 10 to 1,000 characters and is shown to the brand. An approval has none.
- An approval lasts at most 12 months. The operator can choose an earlier last day, counted in whole days in Thailand.
- Approval needs, at that moment, a valid brand approval that covers the category, and no retired term in the version. If either fails, the operator can still ask for corrections or reject.
- Only an operator decides. No brand request can set a status, decision or end date.

### How long an approval counts

- An approval counts while it is not withdrawn, its last day has not passed, and the brand is approved for the category now. The last part is asked every time and never stored.
- A newer approval does not end an earlier one. The earlier version keeps counting until it ends, is withdrawn, or R1-FS10 replaces it when the newer version is published. More than one version can therefore count at once.
- Asking for corrections, rejecting or recalling a version never changes an earlier approval.
- An operator can withdraw one approved version at once with a reason, also while a newer version waits.
- Retiring a term or correcting its label does not end an approval. The version keeps the label it was submitted with, and operators see that a term has been retired.

### Evidence

No product or claims document applies to synthetic data, so none is asked for. The only evidence in a version is the rights confirmation of each image, with its person and time. This is how "applicable evidence" in US-051 and US-052 is met here. Before any real listing, BRD-VAL-02/03 and VAL-54/59 must define the documents, and a new work item must add them. The operator page says that no product or claims document has been checked.

### Access and notices

- Submitting and deciding need `brand_onboarding` to be allowed for the brand. Withdrawing does not, so a pause never blocks it. `public_publishing` stays reserved for showing anything in public.
- All brand routes keep the R1-FS06 access rules, also for reading history and recalling.
- Every active operator gets a notice, and an email while email is on, when a version is submitted.
- The owner gets an email when a version is decided or an approval is withdrawn. It says only that there is a new result. Staff see the result in the portal. A recall sends nothing.

### Scenarios

```gherkin
Feature: US-051 Submit a listing

  Scenario: US-051-AC01 Submit the exact draft
    Given a complete draft and an editor with products.manage
    When they submit the version they see
    Then a numbered version with exactly that content waits for review, and the action is audited

  Scenario: US-051-AC02 Incomplete draft
    Given a draft with a missing section or a retired term
    When an editor submits it
    Then it is refused, every missing part is named, and nothing is recorded

  Scenario: US-051-AC03 The draft waits with the version
    Given a waiting version
    When an editor saves the draft, adds or removes an image, or submits again
    Then it is refused and the draft and version are unchanged

  Scenario: US-051-AC04 Recall
    Given a waiting version
    When an editor recalls it
    Then the draft can be edited, and the version stays in the history as recalled

  Scenario: US-051-AC05 Only the right people
    When another brand, staff without products.manage, or a brand without a valid approval, category or stage approval submits
    Then it is refused, and another brand's product looks like an unknown one

  Scenario: US-051-AC06 Nothing becomes public
    When a version is submitted or approved
    Then no public endpoint shows it

Feature: US-052 Review a listing

  Scenario: US-052-AC01 Approve
    Given a waiting version of an approved brand
    When an operator approves the version they read, with or without an earlier last day
    Then it counts until that day, at most 12 months ahead, and the decision is audited

  Scenario: US-052-AC02 Do not approve
    When an operator asks for corrections or rejects with a reason
    Then the brand sees the reason and any earlier approval still counts

  Scenario: US-052-AC03 Approval is not possible
    Given the brand's approval or category has ended, or a term was retired after submission
    When an operator approves
    Then it is refused with the cause and the version still waits

  Scenario: US-052-AC04 Only one outcome
    When two operators decide at once, or one decides while the brand recalls
    Then the first action counts and the other is refused

  Scenario: US-052-AC05 Withdraw an unsafe version
    Given an approved version, with or without a newer one waiting
    When an operator withdraws it with a reason
    Then it no longer counts, the brand sees the reason, and other versions are unchanged

  Scenario: US-052-AC06 Only operators decide
    When a brand session, or a person without listing.read or listing.decide, uses an operator route
    Then access is denied

Feature: US-053 Correct and track

  Scenario: US-053-AC01 Correct and submit again
    Given a version that needs correction or was rejected
    When the brand reads the reason, edits the draft and submits
    Then the next number waits, and the earlier version, reason and decision are unchanged

  Scenario: US-053-AC02 The approved version stays
    Given an approved version
    When the brand edits the draft, removes an image, submits and is rejected
    Then the approved version still counts with its original content, images and term labels

  Scenario: US-053-AC03 An approval ends by itself
    Given an approved version whose last day has passed, or whose brand is no longer approved for the category
    When an operator opens the product
    Then the version no longer counts and the page says why

  Scenario: US-053-AC04 The brand cannot approve
    When a brand sends a status, decision or end date with a submission
    Then it is refused and nothing changes
```

## 4. Solution design

Paths are under `src/Modules/Catalogue` unless stated. Names of new types can change during implementation. Routes, tables, codes and events cannot without a spec revision.

### 4.1 Data

One additive migration in schema `catalogue`. Every table is keyed by `brand_id`, `product_id`, and references include both.

| Table | Content |
| --- | --- |
| `listing_revisions` | `id`, `number`, `status` (`submitted`, `recalled`, `correction_required`, `rejected`, `approved`), `draft_version`, brand name, category, title, description, claims, notes, `attributes` jsonb with the existing versioned document, `primary_taste`, `cover_image_id`, submitted by and at, recalled by and at, decided by and at, `decision_reason`, `version` as concurrency token |
| `revision_variants` | Variant ID, grams, format, grind, satang, availability. The variant ID stays the one from the draft, because US-063 needs a stable anchor. |
| `revision_terms` | `term_id`, `term_version`, with a foreign key to `term_history`. Holds every term the version uses, including its tastes and tags. The field of the term says which it is. |
| `revision_images` | `image_id`, position, with a foreign key to `images` |
| `listing_approvals` | Keyed by revision: started at, approved by, `valid_until`, ended at, ended by, `end_reason` |

- `number` is unique per product. A partial unique index allows one `submitted` row per product. An index on `(submitted_at, id)` for waiting rows serves the queue.
- The migration revokes UPDATE, DELETE and TRUNCATE on the three `revision_*` tables from `business_app`, and DELETE and TRUNCATE on the other two, as the `term_history` migration does. The entity exposes no way to change submitted content.
- Pinning `term_version` keeps the submitted label without copying it.
- Expired is worked out from `valid_until` and never stored.
- `ThaiDay` moves from the Seller domain to BuildingBlocks, because both modules need it. Its behavior does not change.

### 4.2 Transactions

- Submit, recall, decide and withdraw lock the draft row first with `SELECT ... FOR UPDATE`, as `ProductAccess.FindAsync` does. Terms are locked after it with `FOR SHARE`, ordered by ID, as in `EditProduct`.
- Submit compares the draft version, loads all sections under the lock and copies them. It does not advance the draft version.
- Every handler that changes a draft or its images checks for a waiting version after taking the lock, and answers `listing_waiting`. Because submitting leaves the draft version as it is, `UploadProductImageHandler.FinishAsync` needs this check too. An upload that finishes after submission is refused, and its reservation is removed as today.
- Deciding compares the revision's `version`. It asks `IVerifiedBrands` and `IActivityGate` inside the same request and never caches the answer.
- The change, its audit record and its event commit together.

### 4.3 Images of submitted versions

`ImageRemoved` deletes the stored object, so an image that a version uses must not reach it.

- `ImageState` gains `Detached`. Removing an image that any version uses, including a recalled one, sets `Detached` and adds no event. Other images keep the present `Removed` path.
- `ReservationExpiredHandler` must return early for `Detached` as well as `Active`. Without this, an image that was attached, submitted and detached within five minutes would lose its bytes.
- The limit of ten counts only `Pending` and `Active` images.
- A detached image is unknown on the draft route at once. It can be read only through the version that uses it. This narrows US-016-AC04 of R1-FS06: removed bytes stay readable inside submitted versions, for the same brand and for operators.
- Detached images are kept until BRD-VAL-05 sets a retention period.

### 4.4 API

Under `/api/v1`. Unknown and foreign IDs give the same 404. Request bodies refuse unknown fields.

Brand, in the existing `/brand/products` group:

| Method and path | Result |
| --- | --- |
| `POST /{id}/submit` | Body: draft version. 201 with the version summary. |
| `POST /{id}/revisions/{revisionId}/recall` | 204 |
| `GET /{id}/revisions` | Summaries, newest first: number, status, times, reason, approval state, last day, withdrawal reason |
| `GET /{id}/revisions/{revisionId}` | The submitted content with its term labels |
| `GET /{id}/revisions/{revisionId}/images/{imageId}` | Image bytes, with the headers of the draft route |

- `DraftResponse` gains `review`: the latest version's ID, number, status and reason, or null. `CanEdit` is false while a version waits, and a new `CanSubmit` is true when nothing is missing and nothing waits.
- `ProductSummary` gains the latest review status and whether an approved version counts.

Operator:

| Method and path | Permission | Result |
| --- | --- | --- |
| `GET /admin/listings` | `listing.read` | Paged, oldest first, with `PageCursor`. Filter `waiting` (default) or `ending`, for approvals that end within 30 days. |
| `GET /admin/brands/{brandId}/listings/{productId}` | `listing.read` | All versions, approvals, whether the brand covers the category now, retired terms, and the latest possible last day |
| `GET /admin/brands/{brandId}/listings/{productId}/revisions/{revisionId}` | `listing.read` | The submitted content |
| `GET .../revisions/{revisionId}/images/{imageId}` | `listing.read` | Image bytes, with the same headers |
| `POST .../revisions/{revisionId}/decide` | `listing.decide` | Body: `version`, `decision`, `reason`, `endsOn`. 204. |
| `POST .../revisions/{revisionId}/withdraw` | `listing.decide` | Body: `reason`. 204. |

- `Permissions.All` gains `listing.read` and `listing.decide`, so the Operator role gets both.
- The queue shows the brand name stored with the version, because Catalogue cannot read Seller tables.
- Approval state is `valid`, `expired`, `withdrawn` or `brand_not_eligible`.
- Error codes: `listing_waiting`, `listing_decided`, `listing_changed`, `listing_not_waiting`, `listing_not_approved`, `listing_brand_not_eligible`, `listing_term_retired` (409); `listing_incomplete`, `decision_invalid`, `reason_invalid`, `ends_on_invalid` (400); `listing_unknown` (404); plus the existing `product_*`, activity and security codes. `listing_incomplete` lists one field error for each missing part.
- Audit actions: `listing.submitted`, `listing.recalled`, `listing.decided`, `listing.withdrawn`. The target is the version, the scope is the brand, and `decided` records the status change. No content or reason is stored in them.

### 4.5 Notices and email

| Event in `BuildingBlocks/Brands/BrandEvents.cs` | Effect in Notification |
| --- | --- |
| `ListingSubmitted`, `catalogue.listing_submitted.v1` | `ReviewNoticeHandler` adds operator notices with the new template `listing_submitted` |
| `ListingDecided`, `catalogue.listing_decided.v1`, also for withdrawals | `ReviewDecidedHandler` adds the owner email with the new template `listing_result` |

- Events hold the version, product and brand IDs, the aggregate version and, for a submission, its time. No text, title or decision.
- `notices` and `NoticeResponse` gain an optional `product_id`, so that the portal can link to the product. The migration is additive.
- Texts are Thai and name no brand or product, like the existing ones.

### 4.6 Portals

Follow `DESIGN.md` "Back office", `@origin/ui` and the existing pages. All copy is Thai, and every status is a word.

```text
Brand portal
  Products      table gains a review column: not submitted / waiting / needs correction / rejected / approved
  Product page
    Review panel (top)   status, number, reason, last day   [submit for review] or [recall]
    Missing parts        as today
    Sections             read-only while a version waits, with the reason why
    History              number, status, dates, reason → read-only version with its images

Admin portal
  Product listings (menu, row on Home)
    filter: waiting / ending soon    table: product, brand, category, waiting since
  Product page, full width
    Version n: content and images, with changes since the latest approved version marked
    Decision: approve until [day] / needs correction / reject + reason
    Approved versions: last day, why one no longer counts, [withdraw]
    History of versions and decisions
```

- Submitting saves unsaved edits first, as images do today (`afterSaving` in `ProductPage.tsx`). Submitting, recalling, rejecting and withdrawing ask for confirmation.
- The approve option states that this publishes nothing, that no product or claims document was checked, and that an earlier approved version keeps counting unless it is withdrawn.
- Cover loading, empty, error, lost access, stale version, paused onboarding, and a version that was decided or recalled by someone else. Typed text stays after a conflict. Every page works by keyboard and at 390 px.
- New admin files go in `system-admin/src/features/listings`. A feature does not import another one, so shared parts of `ReviewForm.tsx` move to `src/shared` if they are reused.
- Notices with a product link to it. Audit and failed-work labels gain the new actions and events.

### 4.7 Migration and rollback

Migrations add tables, one optional column and grants only. To roll back, stop the worker first and deploy the earlier version. **Do not run the earlier version against a database that holds detached images**: it cannot read that state. Reset the local database, or roll forward. This is acceptable because only Development databases exist.

## 5. What later slices rely on

- R1-FS09 and R1-FS10 read `listing_revisions` and `listing_approvals` inside Catalogue. No cross-module contract is added now, because nothing uses one yet.
- R1-FS10 decides which counting version is public, ends the replaced approval when the newer one is acknowledged, and starts live price and availability from `revision_variants`.
- An approval alone is never permission to show a version. Publishing, freshness, restrictions and stage approval are separate checks.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Catalogue tables, revision domain type, submit, recall, brand history and version reads, draft lock, detached images | §§3 Submitting, 4.1–4.4; `ProductAccess.cs`, `EditProduct.cs`, `Features/ProductImages`, `Initial.cs` migration (grants), `Catalogue/ProductTests.cs`, `ImageTests.cs` | — | US-051-AC01 to AC06; US-053-AC04 | U; I for Catalogue, with the worker test for §4.3; `Smoke` and `Crash`; `api:check`, `api:compat` | A brand can submit, recall and read versions, and the draft is locked while one waits |
| C02 | Move `ThaiDay`; permissions, operator queue, product and image reads, decide, withdraw, approval rules | §§3 Deciding and How long, 4.1–4.4; `DecideSubmission.cs`, `ListReviews.cs`, `Approval.cs`, `Submission.cs` | C01 | US-052-AC01 to AC06; US-053-AC01 to AC03 | U; I for Catalogue and Seller; `api:check`, `api:compat` | The whole review cycle works through the API |
| C03 | Events, notice and owner templates, `notices.product_id` | §4.5; `ReviewNoticeHandler.cs`, `ReviewDecidedHandler.cs`, `NoticeTemplates.cs`, `OwnerTemplates.cs`, `verify.mjs` (`alsoTest`) | C02 | Notices in §3 | Existing Notification and Outbox tests, `Smoke` and `Crash`; manual check with Mailpit | Submitting and deciding reach the local mail server without details |
| C04 | Brand portal review panel, history, version view, list column | §4.6 Brand; `ProductPage.tsx`, `ProductsPage.tsx`, `ImageFields.tsx`, `queries.ts` | C01, C02 | Brand side of US-051 and US-053 | Lint, format, types, existing Vitest, build | A brand can finish the cycle, including error states |
| C05 | Admin listings feature, routes, menu, home row, notice link, labels | §4.6 Admin; `ReviewsPage.tsx`, `DecisionForm.tsx`, `ReviewForm.tsx`, `HomePage.tsx`, `SessionGate.tsx` | C02, C03 | Operator side of US-052 and US-053 | Lint, format, types, existing Vitest, build | An operator can finish every decision, including error states |
| C06 | README, `docs/core-rules.md`, `DESIGN.md` and `docs/ARCHITECTURE.md` where affected | §§3–5, 7 | C04, C05 | Recheck all | Manual check in §7, then `node tools/verify.mjs` | Every criterion passes together |

C03 and C04 can run in either order. Integration checkpoints follow C02 (whole cycle through the API), C03 (whole backend) and C06 (everything).

## 7. Verification

Confirmed test seams:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Catalogue` | Status changes, reasons, last day and 12-month limit | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Catalogue` | Access, brand isolation, lock, races, frozen content and images, audit | Page behavior, mail delivery |

The project developer did not choose the worker or portal seams for new tests, with one exception: the worker test for §4.3. Notices, emails and both portals are therefore checked by hand. Existing tests at those seams must still pass, and change only where a contract or fake answer requires it.

| Criteria | Check |
| --- | --- |
| US-051-AC01 to AC05; US-053-AC04 | I, plus U for completeness and status |
| US-051-AC06 | I: anonymous requests to the new routes are refused. Review confirms that no public route was added. |
| US-052-AC01 to AC06 | I, plus U for dates and reasons |
| US-053-AC01 to AC03 | I with a fake clock: edit, detach an image and correct a label after approval, then compare the approved version |
| §4.3 early expiry | One worker test in `ImageTests.cs`, next to the existing restart test: attach an image, submit, recall, remove it from the draft, let the worker handle the expired reservation, and read the image through its version. |
| Notices, emails, portals | Manual check |

Manual check, with AppHost running, by mouse and keyboard, at desktop width and 390 px: complete a draft, submit, try to edit, recall, submit, ask for correction, read the reason, correct, submit, approve with an earlier day, edit and remove an image, open the approved version, submit and reject, withdraw, retire a term while a version waits, pause onboarding. Look at each notice and email in Mailpit. Report the result in the C06 handoff.

Commands are in the README. While writing code, filter with `--filter-namespace '*Catalogue*'`. At the end of each chunk, run integration tests without `Smoke` and `Crash`, adding them where the plan says so. After an API change, run `npm run api:update` and commit both files. Run `node tools/verify.mjs` before the PR.

## 8. Decisions, approvals and risks

Confirmed by the project developer on 2026-12-30:

1. No evidence documents or declarations in this slice. Image rights confirmations are the only evidence.
2. The draft is locked while a version waits, and the brand can recall it.
3. A newer approval does not end an earlier one. Publishing or an operator does.
4. Submitting and deciding use `brand_onboarding`. TDD §13.6 lists listing approval next to public publishing, and this slice reads that row as applying from publishing on.
5. An approval lasts at most 12 months, and the operator can shorten it.
6. The owner and staff with `products.manage` submit. Only the owner is emailed.
7. New tests use the domain and HTTP API seams only.

8. One worker test in `ImageTests.cs` covers the early expiry in §4.3, as the only exception to item 7.

The project developer approved revision 1 on 2026-12-30, and confirmed the founder's agreement to the business rules in §3. The approval covers the criteria, design, chunks C01 to C06, publication, and the change to US-016-AC04 of R1-FS06 described in §4.3.

These settle BRD-VAL-02/03, VAL-54/59 and TVAL-21 for synthetic data in this slice only. They stay open for real listings, and this slice authorizes no real activity.

Risks:

- Operators judge content without documents. Real listings must stay off until evidence rules exist.
- Without new tests for notices, emails and pages, a later change can break them unnoticed.
- Several versions of a product can count at once. R1-FS10 must choose one explicitly and never assume there is only one.
- The brand name in the queue is the one at submission and can be out of date.
- Nobody is reminded before an approval ends. Operators see it only in the `ending` filter.
- Images of old versions add up until a retention period is set.
- BRD 1.3 and TDD 1.3 are not formally signed off, and Architecture 0.6 cites older versions of them. Approval here accepts them as the baseline for this slice only.
