---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS09
stories:
  "75":
    kind: technical
    story_revision: 2
    depends_on: ["74", "52"]
    dependency_revisions: {"74": 3, "52": 2}
  "84":
    kind: technical
    story_revision: 2
    depends_on: ["75"]
    dependency_revisions: {"75": 1}
  "32":
    story_revision: 1
    depends_on: ["75"]
    dependency_revisions: {"75": 1}
  "33":
    story_revision: 1
    depends_on: ["75"]
    dependency_revisions: {"75": 1}
  "34":
    story_revision: 2
    depends_on: ["75"]
    dependency_revisions: {"75": 1}
  "35":
    story_revision: 1
    depends_on: ["11"]
    dependency_revisions: {"11": 4}
---

# R1-FS09 — Governed visibility, moderation and media

## 1. Objective, scope and non-goals

An operator can warn a brand, and hide a brand, a product or a storefront at once. Only an operator can show it again. Public images are served through routes that ask the same questions on every request.

| Item | Included outcome |
| --- | --- |
| TF-12 (#75) | Restrictions take effect in the contracts that every surface already reads, without a cache |
| TF-21 (#84) | Two public image routes that serve only what may be shown now |
| US-032 (#32) | An operator suspends or terminates a brand |
| US-033 (#33) | An operator hides one product |
| US-034 (#34) | An operator hides a storefront |
| US-035 (#35) | An operator warns a brand, and every action stays in a history |

Not included:

- Public pages and their data (R1-FS12), SEO (R1-FS14), freshness (R1-FS10).
- Editorial articles. R1-FS14 adds them to this mechanism.
- Appeals (R1-FS18). An appeal can refer to the ID of an action.
- End dates, evidence files, automatic penalties, bulk actions, a new menu entry or queue.
- Cost and load measurements of media. They stay with CSP-SEO (#88).

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TF-12 | TDD 1.3 §§4.3, 5.1; BR-R1-01/03; SR-PD01/04; AP-D08 |
| TF-21 | TDD 1.3 §5.3; TDD-PD03; AP-D08 |
| US-032 | FEAT-14; D29; BR-R1-08/10 |
| US-033 | FEAT-03/14; LG-D10; BR-R1-08/19 |
| US-034 | FEAT-02/14; BR-R1-08/15 |
| US-035 | FEAT-14; BRD-D18/19; BR-R1-08 |

GitHub `avalist/origin` #116 is the parent of #32–35, #75 and #84. External prerequisites are #74 (R1-FS08 revision 3), #52 (R1-FS07 revision 2) and #11 (R1-FS05 revision 4), all closed and on `main`.

TSP-04 (#92) and CSP-SEO (#88) no longer block this slice, because nothing that an operator can hide is cached. See the [replan](../plans/release-1.md#r1-fs09-replan-2026-12-31).

Internal order: TF-12 with US-032, US-033, US-034 and US-035 → TF-21.

## 3. Business rules and acceptance

### Actions

| Kind | Target | Effect |
| --- | --- | --- |
| `warning` | Brand, product or storefront | None. It never leads to another action by itself. |
| `restriction` | Brand, product or storefront | Hides the target. On a brand, the screens call it a suspension. |
| `termination` | Brand | The same effect as a suspension |

- Each action needs a reason, which the owner sees, and an evidence note, which only operators see.
- A restriction or termination lasts until an operator lifts it, with a reason that the owner sees. A termination can be lifted, because an appeal may succeed. A warning cannot be lifted.
- A target has at most one active action of each kind except warnings. Each action stands alone: lifting one never lifts another.
- Nothing that a brand does lifts an action. Neither does passing a review or approving the brand.
- Actions work while onboarding or publishing is paused.
- Nothing is deleted or edited later. The time and target of an action, together with the recorded versions, show what was public.

### What is hidden

- **Brand** — its profile, products, storefront, channels and images. People of the brand can still sign in and change verification details, channels and the team. They cannot open or edit products and the storefront, as when an approval is withdrawn. They can still unpublish a product through the API.
- **Product** — the product and its images, in the storefront too. The brand can edit and publish it, and it stays hidden.
- **Storefront** — the whole storefront and its images. Products stay. The brand can edit and publish it, and it stays hidden.

Hiding applies to every request that starts after the action is saved. A response that already started can finish.

### Who sees what

- Operators with `enforcement.manage` see and take every action.
- The owner sees the history of their brand without notes and without who acted.
- Staff see only that a product or the storefront is hidden by an operator.
- The owner gets an email for each action and each lift. It says only that there is news about the brand.

### Scenarios

```gherkin
Feature: US-032 Suspend or terminate a brand

  Scenario: US-032-AC01 Suspend
    Given an approved brand with a published product, storefront and channel
    When an operator suspends it with a reason and an evidence note
    Then the next request finds no public facts, product, channel or image of the brand
    And the action has its time, operator, reason and note, is audited, and the owner gets an email

  Scenario: US-032-AC02 The brand cannot lift it
    Given a suspended brand
    When its owner changes verification details and an operator approves them
    Then the brand stays hidden, and publishing a product or storefront is refused

  Scenario: US-032-AC03 Lift
    Given a brand that is suspended and has a hidden product
    When an operator lifts the suspension with a reason
    Then the brand and its other products are back, and the hidden product stays hidden

  Scenario: US-032-AC04 Terminate a suspended brand
    When an operator terminates a suspended brand and later lifts only the suspension
    Then the brand stays hidden

  Scenario: US-032-AC05 Only operators
    When a brand session, or a person without enforcement.manage, uses an operator route
    Then access is denied

Feature: US-033 Hide a product

  Scenario: US-033-AC01 Hide
    Given a published product
    When an operator hides it
    Then the product and its images are gone, also from the storefront, and other products are not affected

  Scenario: US-033-AC02 No way around it
    Given a hidden product
    When the brand edits, unpublishes and publishes it, or an operator passes its review
    Then it stays hidden

  Scenario: US-033-AC03 Wrong target
    When an operator names a product of another brand, or one that was never published
    Then it is refused as unknown and nothing is recorded

Feature: US-034 Hide a storefront

  Scenario: US-034-AC01 Hide
    Given a published storefront
    When an operator hides it
    Then none of its images is served, and the brand's products are still shown

  Scenario: US-034-AC02 A new version
    Given a hidden storefront
    When the brand publishes a corrected version
    Then it stays hidden, the operator can read that version, and it is shown once the operator lifts the action

Feature: US-035 Warn and keep a history

  Scenario: US-035-AC01 Warn
    When an operator warns a brand about a product
    Then the owner sees the warning and its reason, and nothing is hidden

  Scenario: US-035-AC02 History
    Given actions that are active, lifted and warnings
    Then operators see all of them with notes, and the owner sees all of them without notes or operator names

  Scenario: US-035-AC03 Restricted access
    When staff or another brand ask for the history
    Then access is denied or their own brand's history is returned, never this one
```

## 4. Technical completion

- **TF-12-TC01** — `IVerifiedBrands` returns nothing for a brand with an active suspension or termination, and `IPublishedProducts` leaves out hidden products. Existing callers need no check of their own.
- **TF-12-TC02** — A storefront publication that waits when the brand is suspended fails with `storefront_scope_denied`. One that waits when only the storefront is hidden is acknowledged and stays hidden.
- **TF-12-TC03** — A second active action of the same kind on the same target is refused, also when two operators act at once.
- **TF-12-TC04** — No restriction, eligibility answer or governed response is cached in the API or by a shared cache.
- **TF-21-TC01** — An image is served only while public publishing is approved for the brand, the brand counts, no action hides it, and the version that is public now uses it.
- **TF-21-TC02** — An address that worked before gives the same 404 as an unknown one after a suspension, a hidden product or storefront, a newer version without the image, a review, or a closed gate.
- **TF-21-TC03** — If the database cannot answer, no byte is sent. A range request gets the same checks. Responses have `Cache-Control: private, no-store` and `nosniff`, and never name the storage.

## 5. Solution design

Names of new types can change during implementation. Routes, columns, codes and events cannot without a spec revision.

### 5.1 Data

One migration in schema `seller` adds `enforcement_actions`:

| Column | Meaning |
| --- | --- |
| `id`, `brand_id` | UUIDv7, and the brand |
| `kind` | `warning`, `restriction` or `termination` |
| `target` | `brand`, `product` or `storefront` |
| `product_id`, `product_title` | Only for a product. The title is that of its latest version at that time. |
| `reason`, `note` | The owner's reason and the operators' evidence note |
| `created_by`, `created_at` | Who acted, and when |
| `lifted_by`, `lifted_at`, `lift_reason` | All three null while active, and always null for a warning |

- Check constraints: a termination targets a brand, `product_id` is set exactly for a product, and a warning is never lifted.
- A unique index with `NULLS NOT DISTINCT` on `(brand_id, kind, target, product_id)` where `lifted_at IS NULL AND kind <> 'warning'`. It also serves the reads.
- `business_app` may insert, and update only the three `lifted_` and `lift_` columns. Revoke delete and truncate. No existing table changes, so rolling back drops the table.

### 5.2 Rules and contracts

- `EnforcementAction` in `src/Modules/Seller/Domain` holds the rules without I/O: allowed combinations, lifting once, and an expression for active rows.
- Taking and lifting an action lock the brand with `LockBrandAsync`. The row, the audit record and the event commit together.
- `VerifiedBrands.FindAsync` excludes a brand with an active brand action in the same query.
- New `IRestrictions` in `BuildingBlocks/Brands`, implemented by Seller:

  ```csharp
  /// Ask every time and never cache the answer. A hidden brand is not here: IVerifiedBrands leaves it out.
  Task<BrandRestrictions> FindAsync(Guid brandId, CancellationToken cancellationToken);
  record BrandRestrictions(bool HidesStorefront, IReadOnlySet<Guid> HiddenProducts);
  ```

- `PublishedProducts.PublishedAsync` excludes `HiddenProducts`, so the storefront preview and publishing follow without changes.
- `IPublishedProducts` gains `FindTitleAsync(brandId, productId)`: the title of the latest version in any status, or null if the product was never published. The Seller handler uses it to check the target. `PublishedProducts` depends on Seller contracts, and only the enforcement handler depends on this one, so there is no cycle.
- Approving a submission stays possible while a brand is hidden.
- Storage in Seller, instead of one table per module, changes TDD §4.1.

### 5.3 API

Under `/api/v1`. Bodies refuse unknown fields. Reasons follow `OwnerReason()`, 10 to 1,000 characters. The note has 10 to 2,000 with the same character rules, and fails with `note_invalid`.

Operator, permission `enforcement.manage` (new in `Permissions`; every operator holds it, as with the others):

| Method and path | Result |
| --- | --- |
| `GET /admin/brands/{id}/enforcement` | All actions, newest first, with note, times and operator IDs |
| `POST /admin/brands/{id}/enforcement` | Body: `kind`, `target`, `productId`, `reason`, `note`. 201 with the action. |
| `POST /admin/brands/{id}/enforcement/{actionId}/lift` | Body: `reason`. 204. |
| `GET /admin/brands/{id}/storefront` | The acknowledged version, or 404 `storefront_not_published` |
| `GET /admin/brands/{id}/storefront/images/{imageId}` | An image that this version uses |

- The storefront answer has the version number, when it was acknowledged, and the shape of `StorefrontPreviewResponse`, without hidden and unfinished blocks. It works while the brand or storefront is hidden. The name then comes from `IBrandDirectory`, and only products and channels that qualify now are filled in.

Brand:

| Method and path | Result |
| --- | --- |
| `GET /brand/enforcement` | Owner only. All actions, newest first, without note or operator IDs. |

- `DraftResponse` and `StorefrontResponse` gain `isRestricted`, for the product or the storefront.

Public, anonymous, GET only, mapped only in Development like the other routes of these modules:

| Method and path | Result |
| --- | --- |
| `GET /public/brands/{brandId}/products/{productId}/images/{imageId}` | Any image of the published version |
| `GET /public/brands/{brandId}/storefront/images/{imageId}` | An image in a shown block, the logo or the banner of the acknowledged version |

- Each handler checks `IActivityGate` for `PublicPublishing` and the brand, then eligibility and the restriction, then the exact version (`StorefrontVersion.Read()` for a storefront), then opens the file. Every refusal answers 404 `image_unknown`. Storage failure stays 503.
- Send images with `PrivateFileHttp.Image`. It ignores ranges and sends the whole file after the checks. No signed address, redirect or thumbnail exists.
- Error codes: `enforcement_exists`, `enforcement_ended` (409); `enforcement_unknown`, `product_unknown`, `brand_unknown` (404; keep the existing brand code if it differs); `enforcement_invalid`, `reason_invalid`, `note_invalid` (400). Lifting a warning answers `enforcement_ended`.
- Audit: `enforcement.recorded` with kind and target, and `enforcement.lifted`, with the brand as scope. Neither holds the reason or note.

### 5.4 Notice

- Event `seller.enforcement_changed.v1` with the action ID, version 1 for the action and 2 for the lift, and the brand ID. Seller raises it for both.
- `ReviewDecidedHandler` handles it with a new `OwnerTemplates` text, `enforcement_news`: news about the brand, sign in to read it.
- Operators get no notice, because an operator did it.

### 5.5 Portals

Follow `DESIGN.md` "Back office". All copy is Thai, and every status is a word.

```text
Admin
  Brand page, new part "มาตรการ"
    table: kind, target, reason, note, from, lifted   [ยกเลิกมาตรการ] on active rows
    [เพิ่มมาตรการ] → kind, target (brand / storefront), reason, note → confirm
    link: published storefront
  Product page, the same part for that product
  /brands/:id/storefront   read-only page with storefront-view

Brand
  Home, owner only    active actions first, then history. Not shown when empty.
  Product and storefront page    one line: hidden by an operator; publishing does not show it
```

- The confirmation names what disappears. The form says that the owner sees the reason and never the note.
- A new admin feature folder `features/enforcement` holds the table and form. `app` passes them into the brand and product pages, because features do not import each other.
- The storefront page renders in a frame, as the brand portal does, so that its styles stay apart.
- Cover loading, empty, error and conflict. Typed text stays after a conflict.

### 5.6 What later slices rely on

- R1-FS10 and R1-FS12 read `IVerifiedBrands`, `IPublishedProducts` and `IRestrictions` on every request. R1-FS12 must not serve a storefront while `HidesStorefront` is true, and runs TSP-04 (#92) before it adds any cache.
- R1-FS14 adds articles as a target, and runs CSP-SEO (#88) first.
- R1-FS18 refers to an action by ID and lifts it through the same use case.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Table, domain type, operator and owner routes, `IRestrictions`, both read contracts, `isRestricted`, permission, audit, event, email, API types | §§3, 5.1–5.4; `WithdrawApproval.cs`, `VerificationChanges.cs`, `VerifiedBrands.cs`, `PublishedProducts.cs`, `ReviewDecidedHandler.cs`, `ReviewTests.cs` | — | TF-12-TC01 to TC04; US-032; US-033; US-035; US-034 without images and the operator's view | U; I for Seller, Catalogue, Content and Notification, with `Smoke` for the migration and `Crash`; `api:check` | Every action hides and shows through the API, and the owner gets the email |
| C02 | Two public image routes, operator's storefront and image routes, API types | §§4 TF-21, 5.3; `PreviewStorefront.cs`, `QualifiedReferences.cs`, `OpenReviewedImage.cs`, `ReadAndRemoveStorefrontImage.cs`, `ImageTests.cs` | C01 | TF-21-TC01 to TC03; US-034-AC01 and AC02; images in US-032-AC01 and US-033-AC01 | I for Catalogue, Content and Http; `api:check` | An old address gives nothing after each kind of change |
| C03 | Both portals, then README, `docs/core-rules.md` and `DESIGN.md` where needed, final check | §5.5; `BrandPage.tsx`, `ListingPage.tsx`, `ReviewForm.tsx`, `HomePage.tsx` and `StorefrontFrame.tsx` of `roaster-portal` | C02 | Screens for all; recheck all | Lint, format, types, Vitest and build for both portals; manual check in §7; `node tools/verify.mjs` | Every criterion passes together |

In C03, `docs/core-rules.md` gets the new contract, the rule that only an operator lifts an action, and the public image routes.

## 7. Verification

Confirmed test seams, both existing:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Seller` | Allowed combinations, lifting | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests` | Access, isolation, hiding across modules, races, old image addresses | Page behavior, mail delivery |

| Criteria | Check |
| --- | --- |
| US-032 to US-035 | I, plus U for the rules |
| TF-12-TC01, TC03 | I. TC03 sends two requests at once. |
| TF-12-TC02 | I, with the in-process worker that `ReviewNoticeTests` builds with `BuildWorker` |
| TF-12-TC04 | I for response headers, and code review |
| TF-21-TC01, TC02 | I, one address checked before and after each change |
| TF-21-TC03 | I for headers and ranges. An unavailable database by hand. |
| Email and portals | Manual check |

No new portal tests are planned. Existing ones change only where behavior changed.

Manual check in C03, with AppHost running, by mouse and keyboard, at desktop width and 390 px: warn a brand, hide a product, hide the storefront, publish a corrected one and read it as operator, suspend and terminate the brand, open an image address that worked before, stop the database and try again, lift each action, and read the owner's and staff's screens and the email in Mailpit.

## 8. Decisions, approvals and risks

Decided by the project developer on 2026-12-31, as business owner or with the founder's agreement:

1. Nothing that an operator can hide is cached. TSP-04 and CSP-SEO move to the slices that need them.
2. People of a suspended brand can change facts, channels and the team, but not products or the storefront.
3. Only an operator shows a hidden storefront again, also after a corrected version.
4. One table in Seller holds every action.
5. A termination is a suspension under another name and can be lifted.
6. Evidence is a note for operators. There are no files.
7. The slice adds public image routes and no public pages.
8. The existing test seams are enough.

The project developer approved the rules, design, chunk plan, seams and replan on 2026-12-31, and asked to keep the slice lean. No real activity is authorized.

Risks:

- A wrong action hides something until an operator lifts it, and nothing limits how long that takes.
- Contract grounds, notice periods, appeal targets and retention are open (BRD-VAL-04/05, TVAL-19/20/23). Settle them before real brands join.
- Every image request reads the database and passes through the API. Cost and load are not measured until CSP-SEO.
- Copies that a visitor or another site already has cannot be taken back.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
