---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R2-FS02
stories:
  "157":
    kind: story
    story_revision: 2
    depends_on: ["155", "29", "57"]
    dependency_revisions: {"155": 1, "29": 1, "57": 1}
  "158":
    kind: story
    story_revision: 1
    depends_on: ["157", "32", "33"]
    dependency_revisions: {"157": 1, "32": 1, "33": 1}
---

# R2-FS02 — Campaigns on the home page

## 1. Objective, scope and non-goals

Visitors see approved campaigns on the home page, each with the label สปอนเซอร์. A campaign stops at once when it is over or no longer allowed. Nothing is released that cannot be stopped.

| Item | Included outcome |
| --- | --- |
| US-067 (#157) | The home page shows approved campaigns of the three types by random turns, and the made-up ones are gone |
| US-068 (#158) | Campaigns stop by themselves or by an operator, and can be approved again after a product changed |

Also included: the texts of `/for-brands` that no longer hold, and approved campaigns in the local seed.

Not included:

- Seasonal collections (R2-FS03). The home page has no season until then.
- Counting what is shown or clicked (R2-FS04).
- Weights, other pages, personal targeting, replacement days, refunds, prices, payment.

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| US-067, US-068 | FEAT-18; PD-09, PD-15, PD-16, PD-22; AP-D08; MKT-R01 to MKT-R09; [campaign stories](../plans/release-2-business-stories.md) |

- GitHub [#164](https://github.com/avalist/origin/issues/164) is the parent of #157 and #158. It was checked on 2027-01-01 and matches the registry.
- External prerequisites #29, #32, #33, #57 and #155 are closed, and their contracts are on `main`.
- [R2-FS01 §5.9](slice-r2-fs01.md) says what must hold for a campaign to be shown. This spec keeps it.

Internal order: US-067 → US-068.

## 3. Business rules and acceptance

### When a campaign is shown

All of this is asked again each time the home page is opened:

1. The campaign is `approved`, and today in Bangkok is one of its days.
2. `campaigns` and `public_publishing` are allowed for the brand.
3. The brand, every product and the image can be seen by visitors now, as in R2-FS01 §5.3. A product whose sizes are all discontinued cannot.
4. Every product still has the version that an operator approved.

When a cause ends, the campaign shows again on what is left of its days. Lost days are never added.

### Places and turns

| Place | Who shares it | If nobody can be shown |
| --- | --- | --- |
| One day of the stage, for each of the last seven days | Launches whose first day is that day | The normal product of that day, if any |
| Beside one taste | Featured Products with that approved taste | Left out |
| The spotlight | All running spotlights | Left out |

- Each place picks for itself: a brand at random, then one of its campaigns. Only campaigns that can be shown take part, so a hidden one never leaves a place empty while another could fill it.
- Every brand with at least one such campaign has the same chance in that place. The same brand can stand in several places at once.
- A launch stands on its first day, moves along the week with that day, and leaves after seven days.
- A product that a launch shows does not also stand on the stage as a normal product. The normal product that had to make room can still be in the row of newest products, and `/new-releases` never changes.
- Every launch shows the word สปอนเซอร์ in the open scene and also in the row of days while it is closed.

### After a new version of a product

- The campaign stays `approved`, still counts towards the limit of 3, and is hidden.
- Operators get a notice and an email. They find the campaign in a list of its own, look at the preview with the new version, and approve it again or stop it. The owner does nothing.
- Approving again keeps the days and the content, and fixes the new versions. A new main taste also moves a Featured Product to that taste. It is possible until the last day ends.
- A change of price or availability is not a new version. A version that goes to review and passes unchanged keeps its approval.
- Everyone who can publish the product is warned first. Staff read only that a campaign with this product will stop, and nothing else about it.

### Stopping by an operator

- An operator can stop an approved campaign before or during its days, with a reason of 10 to 1,000 characters. It is over for good (`stopped`), at once, and no longer counts.
- The owner gets an email that there is news, and reads the reason in the portal. Only a new request brings the campaign back.
- Stopping works while campaigns are switched off. Approving again does not.

### Scenarios

```gherkin
Feature: US-067 Visitor sees approved campaigns

  Scenario: US-067-AC01 On its days
    Given an approved campaign of each type
    When a visitor opens the home page on the first day, on the last day, and on the days before and after
    Then each is shown with the label on its days only
    And no made-up campaign is shown

  Scenario: US-067-AC02 Turns
    Given a brand with three campaigns and a brand with one in the same place
    When the home page is opened many times
    Then each brand is shown about half of the time

  Scenario: US-067-AC03 The stage
    Given a normal product and a running launch for the same day of the week
    When a visitor opens the home page
    Then the launch stands on that day with the label, open and closed
    And the normal product is still in /new-releases, in the same order

  Scenario: US-067-AC04 Own place
    Then a Featured Product appears only beside its approved taste
    And a Brand Spotlight shows the approved text, image and products

  Scenario: US-067-AC05 Nothing to show
    When a place has no campaign, or campaigns cannot be read
    Then the stage shows the normal product, the other places are left out, and the rest of the page works

  Scenario: US-067-AC06 Without JavaScript
    Then every place, label and link works

Feature: US-068 Campaigns stop when they must

  Scenario: US-068-AC01 The last day ends
    Given a running campaign and no working background jobs
    When the last day ends in Bangkok
    Then the next visitor does not see it

  Scenario: US-068-AC02 Something cannot be shown
    When the brand is hidden or inactive, or one of its products is hidden, in review or unpublished
      or the image leaves the storefront, or campaigns are paused
    Then the campaign is gone for the next visitor
    And another campaign of the same place can take the turn
    When the cause ends within the approved days
    Then the campaign shows again until its last day, and no later

  Scenario: US-068-AC03 A new version
    Given an approved campaign
    When a new version of its product is published
    Then the campaign is gone, and operators get a notice
    When an operator approves it again
    Then it shows the new version on the days that are left
    But a new price or availability changes nothing

  Scenario: US-068-AC04 Exactly what was seen
    When another version is published after the operator opened the page
    Then approving again is refused, and the page shows the current version

  Scenario: US-068-AC05 Warning
    Given a product in an approved campaign that is not over
    When the owner, or staff who can publish, publishes a new version
    Then they are warned first, and can stop
    And without such a campaign nobody is asked

  Scenario: US-068-AC06 Stopped by an operator
    When an operator stops an upcoming or running campaign with a reason
    Then it is gone at once, the owner reads the reason and gets an email, and the audit record says who, when and why
    And nobody can send, change, approve or take it back
    But without a reason it is refused

  Scenario: US-068-AC07 Who
    When somebody without the permission to decide campaigns tries to stop one or approve it again
    Then it is refused
```

## 4. Technical completion

Both items are stories, so their scenarios are the criteria. §5.3 has one limit on time.

## 5. Solution design

Names of new types can change during implementation. Routes, fields, codes, events and states cannot without a spec revision.

### 5.1 The public answer

`GET /api/v1/public/campaigns`, anonymous, in Campaigns, and like the rest of the module only in Development. Always 200 and never cached. It names no reason and no number, and holds no campaign ID.

```text
{ launches:  [{ firstDay, product }],     at most one for each of the last seven days
  featured:  [product],                   at most one for each taste
  spotlight: { brand: { slug, name, province }, imageId, imageAlt, text, products } | null }

product: { id, brandId, slug, brandName, title, category, primaryTaste, notes, coverImageId }
```

Pictures use the existing public routes for covers and storefront images, which check everything again. `ShownProduct` gains `CoverImageId` from the card that `ShownParts` already reads.

### 5.2 One check

- Put the rule of §3 "When a campaign is shown" in one place beside `ShownParts`. The public answer, the operator's page, the `outdated` list and the owner's page use it, so that they cannot differ.
- `Campaign` gains methods without I/O: whether it runs on a day, and whether its products still have the approved versions.

### 5.3 Picking

1. Read the approved campaigns with a first day from 13 days ago until today, and keep those that run today. The index on `status`, `first_day` serves this.
2. Keep the brands that `IDiscoverableBrands` lists and `IActivityGate.FindAllowedAsync` allows for `campaigns`.
3. For each place, put the brands in random order, and the campaigns of each brand too. Take the first one that passes §5.2. This gives every brand with a campaign that can be shown the same chance, and checks only as many as needed.
4. Ask about one campaign at most once in a request, and keep nothing afterwards.

The order is a pure function in `Domain` that takes a `Random`. The handler passes `Random.Shared`, and unit tests a seeded one.

With the local seed, half of 50 requests must answer within 500 ms. The storefront waits at most 3 seconds and then shows the page without campaigns. If it is slower, read the products of all brands together before changing any rule.

### 5.4 Data

One migration in schema `campaigns`: the check on `status` also allows `stopped`. No new table or column.

- `stopped` sets `ended_at` and keeps the approved versions, like `cancelled`.
- `decisions.decision` also takes `stopped`. Approving again adds another `approved` row.
- Rolling back fails while a campaign is `stopped`. That is accepted for synthetic data.

### 5.5 Operator API

| Method and path | Change |
| --- | --- |
| `POST /admin/brands/{brandId}/campaigns/{id}/decide` | `approved` also for an approved campaign that is not over and has a product with another version. `stopped` with a reason, for an approved campaign that is not over. `returned` and `refused` only for `submitted`, as before. |
| `GET /admin/campaigns?filter=outdated` | Approved, not over, and every product can be shown but one has another version than approved. Earliest first day first, all at once, `nextCursor` null. |
| `GET /admin/brands/{brandId}/campaigns/{id}` | `problems` also for an approved campaign that is not over |

- `problems` of an approved campaign: `product_not_shown`, `image_not_shown` and `brand_not_shown` as before, and the new `product_changed` with its product. `first_day_passed` stays only for `submitted`. `product_changed` does not prevent approving again. The others do.
- `sharing` uses the current taste while a Featured Product is outdated.
- Locks, the version of the request and the seen `revisionId` work as in R2-FS01 §5.4. So of stopping, cancelling, taking back and approving at the same moment, only the first counts.
- Anything else answers `campaign_state_invalid`. No new error code is needed.
- The audit action stays `campaign.decided`, with the status before and after and the reason. The event stays `campaigns.campaign_decided.v1`, which sends the existing email. Approving again therefore also sends it.

### 5.6 Brand API

| Method and path | Change |
| --- | --- |
| `GET /brand/campaigns/{id}` | New `problems`, as in §5.5. Status `stopped` and decision `stopped` with its reason. |
| `GET /brand/products/{productId}/campaign-use` | New, in Campaigns, for `products.manage`. Answers `{ stopsCampaign }`: whether an approved campaign of this brand that is not over has this product. An unknown product gets false. |

### 5.7 Events and notice

| Event | Raised | Effect |
| --- | --- | --- |
| `catalogue.listing_published.v1`, in `BrandEvents.cs`, with the version, brand and product | In the transaction in which a version becomes `published`, where `RecordPublicationAsync` is called in `PublishListing` and `DecideListing` | Handler in Campaigns |
| `campaigns.campaign_outdated.v1`, with the campaign and brand | By that handler, for each approved campaign that is not over and has the product, unless the version published now is the approved one | `ReviewNoticeHandler`: notice and email to operators, new template `campaign_outdated`, activity `campaigns` |

- The handler asks `IPublishedProducts` for the version, so that a late or repeated event does not report a campaign that was approved again.
- The notice is only a message. A lost one never shows or hides a campaign, and the list stays right without it.
- Thai notice: title `มีแคมเปญต้องอนุมัติอีกครั้ง`, text `สินค้าในแคมเปญมีฉบับใหม่เมื่อ {เวลา} แคมเปญจึงไม่แสดงจนกว่าจะอนุมัติอีกครั้ง`. It names no brand or product.
- Notices of this kind lead to `/campaigns?filter=outdated`. The others still lead to `/campaigns`. To tell them apart, `GET /admin/notices` also answers `template`, the code of the notice template, such as `campaign_outdated`.

### 5.8 Storefront

- `load-campaigns.ts` reads `/api/v1/public/campaigns` through `findExtra`. Without an answer there are no campaigns.
- `pickLaunches` also takes the launches. On the day that equals `firstDay` in Bangkok the launch stands instead of the normal product. Normal products that a launch already shows are left out first. `Launch` says whether it is sponsored, and `LaunchWeek` passes `isSponsored`.
- The stage still opens on the latest day with a product, sponsored or not.
- In the row of days, a sponsored pack has the visible word สปอนเซอร์ at every width, and the name of the radio button says it too.
- The spotlight takes its image from the public storefront image route.
- `pickVaried` keeps its rules with the new data.
- Delete `sample-campaigns.ts`, `SeasonalCollection.tsx` and the styles of `.season`. R2-FS03 can take them from commit `7f4555a`.
- No cache, `loading.tsx` or Suspense.

Texts of `/for-brands` that are no longer true:

| Now | Change to |
| --- | --- |
| Featured Product and Brand Spotlight: `ตกลงช่วงวันก่อนเริ่ม` | `7 หรือ 14 วัน` |
| Brand Spotlight: `ในพื้นที่ใหญ่ที่มีแบรนด์เดียว` | `ในพื้นที่ใหญ่ที่แสดงครั้งละแบรนด์เดียว` |
| Step `จองพื้นที่` with its text on limited places | `สลับกันแสดง`: `แคมเปญในตำแหน่งเดียวกันสลับกันทุกครั้งที่มีคนเปิดหน้าแรก เราจึงไม่รับประกันว่าจะแสดงบ่อยแค่ไหน` |
| `เราสัญญาเรื่องพื้นที่และช่วงเวลาที่ยืนยันแล้วเท่านั้น` | `แคมเปญที่อนุมัติแล้วจะสลับกันแสดงในช่วงวันของแคมเปญ เว้นแต่มีเหตุให้ต้องหยุด` |
| `ตัวอย่างบนหน้าแรกแสดงให้เห็นว่าแต่ละพื้นที่จะเป็นอย่างไร` | Left out |
| Links `ดูพื้นที่บนหน้าแรก` and `ดูตัวอย่างบนหน้าแรก` | `ดูหน้าแรก` |

### 5.9 Portals

Follow `DESIGN.md` "Back office". All copy is Thai, and every state is a word.

Admin:

- The list gains the filter `ต้องอนุมัติอีกครั้ง`.
- The page of an approved campaign that is not over says whether it can be shown now, and why not.
- Its form offers `อนุมัติอีกครั้ง`, only while a product has another version, and `หยุดแคมเปญ` with a reason. A dialog asks before stopping, because it is final.

Brand:

- The campaign page shows the state `ผู้ดูแลหยุดแล้ว` with the reason, and for an approved one why visitors cannot see it now. For a new version it says that operators already know and the owner has nothing to do.
- Pressing `เผยแพร่ฉบับใหม่` asks `campaign-use` first, each time. If it stops a campaign, a dialog says: `แคมเปญที่มีสินค้านี้จะไม่แสดง จนกว่าผู้ดูแลระบบจะอนุมัติอีกครั้ง วันที่เสียไปจะไม่ได้คืน`. Otherwise publishing goes on without a question.
- If the question cannot be answered, the dialog says that it is unknown whether a campaign will stop. Publishing is still possible.

Cover loading, error, lost access and conflict. Everything works by keyboard and at 390 px.

### 5.10 Local seed

`tools/seed-storefront.mjs` adds approved campaigns for the demo shops with their current product versions, tastes and storefront images:

- launches on several days of the week, with two brands on one of them,
- a Featured Product for each of the four tastes, with two brands in one,
- spotlights of two brands.

They start today or up to six days ago and last 7 or 14 days. A run adds them if no seeded campaign is running, also when all shops exist already, where the tool now exits early. It never touches other campaigns. `campaigns` must be approved locally, like `public_publishing`, and the tool never approves an activity.

### 5.11 What later slices rely on

- R2-FS03 adds its type to §5.2 and the public answer.
- R2-FS04 counts from the same answer, and decides then what the page must carry for it. `stopped` and `cancelled` keep `ended_at` and the approved days.

## 6. Security and limits

- The public answer holds only what the public pages of the same products and brand show, and the approved text. It says nothing about waiting, hidden or stopped campaigns.
- The text is plain text and is never rendered as HTML.
- Staff learn one yes or no for a product of their own brand.
- The reason for stopping goes to the owner and into the audit record, never into the email, the notice or logs.
- A page that is already open does not change. The next request does.
- No scheduler or job starts or ends a campaign.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. Nothing is merged before C04, so that no campaign can be shown that cannot be stopped.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | The one check, picking, `GET /public/campaigns`, API types | §§3, 5.1 to 5.3; `ShownParts.cs`, `Campaign.cs`, `CampaignsDbContext.cs`, `GetPublicShop.cs`, `CampaignRequests.cs` (tests) | — | US-067-AC01, AC02, AC04; US-068-AC01, AC02 through the API | U; I for Campaigns; architecture tests; `api:check`, `api:compat` | The answer has only what may be shown now, with fair turns |
| C02 | Home page, removal of made-up campaigns and season, `/for-brands`, seed | §§5.8, 5.10; `load-campaigns.ts`, `launches.ts`, `LaunchWeek.tsx`, `HomePage.tsx`, `variety.ts`, `ForBrandsPage.tsx`, `seed-storefront.mjs` | C01 | US-067-AC01, AC03 to AC06 | HomePage test; lint, format, types, build; M1 | Seeded campaigns stand in all three places with the label |
| C03 | `stopped`, migration, approving again, `problems`, filter `outdated`, `campaign-use`, both events, notice, API types | §§3 After a new version, Stopping, 5.4 to 5.7; `DecideCampaign.cs`, `CampaignProblem.cs`, `ListSentCampaigns.cs`, `PublishListing.cs`, `DecideListing.cs`, `ReviewNoticeHandler.cs` | C01 | US-068-AC03, AC04, AC06, AC07; AC05 through the API | U; I for Campaigns, Catalogue and Notification, with `Crash` and `Smoke`; architecture tests; `api:check`, `api:compat` | Every campaign can be stopped or approved again, and only the first of two changes counts |
| C04 | Both portals, notice link; README, `docs/core-rules.md`, `DESIGN.md`, the comment on `Activity.Campaigns`; final check | §5.9; admin `CampaignPage.tsx`, `DecisionForm.tsx`, `CampaignsPage.tsx`, `NoticesPage.tsx`; brand `CampaignReader.tsx`, `ProductPage.tsx` (`saveAndPublish`), both `labels.ts` | C02, C03 | US-068-AC05 and the screens for AC03, AC04, AC06; recheck all | Portal tests in §8; M2; `node tools/verify.mjs` | Every criterion passes together |

C02 and C03 can run in either order. Integration checkpoints follow C02 (API and home page) and C04 (everything).

In C04, `docs/core-rules.md` gets: the one check for showing, that a new version needs a new approval and `listing_published` only informs, that only an operator can stop a campaign for good, and that the home page no longer has made-up campaigns.

## 8. Verification and decisions

Confirmed test seams:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types, `tests/Modules.UnitTests/Campaigns` | Midnight in Bangkok on the first and last day, fair turns, which state allows stopping or approving again | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Campaigns` | Every cause that hides a campaign, a new version, races, events, access | Page behavior, mail delivery |
| Portal: the whole `<App />` with `fake-api.ts`, in both portals | Stopping after the dialog, approving again, the warning before publishing | Layout |
| HomePage: the component rendered with given data, new, in the storefront app | A launch without its label, a normal product that is not replaced, an empty place that stays | Layout, reading the API, the random choice |

| Criteria | Check |
| --- | --- |
| US-067-AC01 | U for the days, I for each type |
| US-067-AC02 | U with a seeded `Random` and many draws |
| US-067-AC03, AC05 | HomePage test, M1 |
| US-067-AC04 | I, M1 |
| US-067-AC06 | M1 |
| US-068-AC01 | U, and I with the clock moved and no worker |
| US-068-AC02 | I, one table of causes, with another brand that takes the turn |
| US-068-AC03, AC04 | I, with the notice. Portal test for approving again. |
| US-068-AC05 | I for owner, staff and another brand. Portal test with and without a campaign. |
| US-068-AC06, AC07 | U for transitions, I for the rest. Portal test for the dialog and the reason. |

| Manual check | Steps |
| --- | --- |
| M1 in C02 | With AppHost and the seed, at 390 px and desktop, with reduced motion and without JavaScript: reload `/` and see places change, open each taste and each day, read the labels, follow the links, stop the API, compare `/new-releases` before and after. Measure §5.3. Read `/for-brands`. |
| M2 in C04 | By mouse and keyboard: publish a new version of a product in a campaign as owner and as staff, follow the notice, approve again, stop with a reason, pause campaigns, hide a brand and show it again, and read both emails in Mailpit |

Commands are in the README.

### Decisions

Decided by the project developer on 2027-01-01:

1. After a new version, the system tells operators, who approve again or stop. The owner does not ask again.
2. Everyone who can publish a product gets the warning, and staff learn nothing else about the campaign.
3. The local seed adds approved campaigns.
4. Tests use the three seams of R2-FS01 and a new one that renders `HomePage`.

Approved with this spec:

5. Only campaigns that can be shown take part in the turns, and each place picks for itself.
6. A launch leaves no second copy of its product on the stage, and its label is also visible in the row of days.
7. An operator can stop a campaign before it starts too. Stopping works while campaigns are off.
8. The season leaves the home page until R2-FS03.
9. The new texts of `/for-brands` in §5.8.

Approved by the project developer during C04, on 2027-01-01:

10. `GET /admin/notices` also answers `template` (§5.7). The field is new and changes nothing that existed.

The project developer approved the draft on 2027-01-01: the business rules in §3 as business owner or with the Founder's agreement, and the technical design, chunks C01 to C04 and verification as technical owner. This covers synthetic data only.

### Risks

- A campaign can lose days while it waits to be approved again. The warning says so, and nothing is given back.
- With few visitors, turns can be uneven by chance. Watch the numbers in the pilot (VAL-61).
- Every opening of the home page asks about several brands. §5.3 has the limit and what to do.
- `/for-brands` still promises a report, which R2-FS04 brings. The page says that the pilot is not open yet.
- This slice authorizes no real activity. Gate L3-M, VAL-60 and VAL-61 stay open. BRD 1.3 and TDD 1.3 are not formally signed off, and approval here accepts them as the baseline for this slice only.
