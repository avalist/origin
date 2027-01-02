---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R2-FS03
stories:
  "159":
    kind: story
    story_revision: 1
    depends_on: ["153"]
    dependency_revisions: {"153": 1}
  "160":
    kind: story
    story_revision: 2
    depends_on: ["159", "156", "158"]
    dependency_revisions: {"159": 1, "156": 1, "158": 1}
---

# R2-FS03 — Seasonal collections

## 1. Objective, scope and non-goals

An operator prepares a season, brands ask to join it with one product each, and the home page shows the approved products together with the label สปอนเซอร์.

| Item | Included outcome |
| --- | --- |
| US-069 (#159) | Operators create, change, open and close seasons that never overlap |
| US-070 (#160) | Owners join an open season with a campaign of a fourth type, and visitors see the season on the home page |

Also included: a season in the local seed.

Not included:

- Seasons made by brands, a separate page for a season, several products of one brand in a season.
- Ending a whole season early, and emails or notices about a season itself.
- Counting what is shown or clicked (R2-FS04), prices, payment.

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| US-069 | FEAT-18; PD-15; MKT-R02; [campaign stories](../plans/release-2-business-stories.md) |
| US-070 | FEAT-18; PD-09, PD-15, PD-16, PD-22; MKT-R01 to MKT-R09; the same stories |

- GitHub [#165](https://github.com/avalist/origin/issues/165) is the parent of #159 and #160. It was checked on 2027-01-02 and matches the registry.
- External prerequisites #153, #156 and #158 are closed, and their contracts are on `main`.
- [R2-FS01](slice-r2-fs01.md) has the rules for requests, and [R2-FS02](slice-r2-fs02.md) those for showing and stopping. They hold here too, apart from what §3 says.

Internal order: US-069 → US-070.

## 3. Business rules and acceptance

### A season

| Field | Rule |
| --- | --- |
| Name | 2 to 40 characters, one line |
| Text | 20 to 200 characters, one paragraph |
| First and last day | 7 to 31 days long. The first day is tomorrow at the earliest, and at most 365 days ahead. |
| Last day for requests | Today at the earliest, and the last day of the season at the latest. It can lie within the season. |
| Number of products | 1 to 10 |

- All fields are needed to save. All days are calendar days in Bangkok. The limits for days apply to a day that is new or changed, so that a running season can still be corrected.
- No two seasons share a day, whatever their state.

| State | Meaning | The operator can |
| --- | --- | --- |
| `draft` | Brands do not see it | change, open, delete |
| `open` | Takes requests until the last day for requests | change, close |
| `closed` | Takes no new requests. Approved products are still shown. | change, open again |

- Opening needs a last day for requests that has not passed.
- A season that was ever opened cannot be deleted. Once its last day is over, an opened season can only be read.
- Whether a season is upcoming, running or ended follows from the date on every read and is never stored.

### After the first approval

- The first and last day never change again, also if that campaign ends later.
- The number of products cannot go below those approved now. Name, text and the last day for requests can still change.

Before the first approval, requests follow the season: if its days change, they wait with the new days. The operator sees how many requests wait before saving. Nobody gets an email.

### Joining

- The owner asks with one product. The days are those of the season. The type and the season of a request cannot change.
- A brand has at most one request for each season that is not refused, cancelled or stopped. Drafts count here. After one of these ends, the owner can ask again while the season takes requests.
- The request counts towards the brand's 3 like any other campaign.
- Creating a request and sending it for the first time need a season that takes requests. A request that was sent before can be corrected and sent again until the season ends, also after the last day for requests or after closing.
- Operators can approve until the last day of the season ends. A product approved during the season is shown at once.
- Taking back an approved request works before the first day of the season, and cancelling until its last day ends, as for other campaigns.

### The number of products

- No more products are approved than the season allows. Of approvals at the same moment for the last place, one counts.
- Taking back, cancelling or stopping an approved request frees its place at once. Hiding a product does not.
- A full season still takes requests. The form says that it is full now and that a request can wait.
- Approving a new version of a product again needs no new place.

### On the home page

- On its days, the season shows its name, text, last day, the label and every approved product that can be shown, each time in a new random order.
- Each product follows the one check of R2-FS02: when its brand or product is hidden or changed, only that product leaves.
- A season without a product that can be shown is left out.

### Scenarios

```gherkin
Feature: US-069 Operator prepares a season

  Scenario: US-069-AC01 Prepare and open
    When an operator saves a season with all fields and opens it
    Then owners can choose it
    But before that they cannot see it

  Scenario: US-069-AC02 Limits
    When a field breaks a rule of §3
    Then nothing is saved, and the answer names the field

  Scenario: US-069-AC03 No overlap
    Given a season
    When another one is saved or moved so that they share a day, also two at the same moment
    Then only one of them has that day

  Scenario: US-069-AC04 After the first approval
    Given a season with an approved product
    When the operator changes its days, or sets a number below those approved
    Then it is refused
    But the name, text, last day for requests and a higher number can change

  Scenario: US-069-AC05 Close and open again
    When the operator closes an open season
    Then no brand can newly join, and approved products are still shown
    And the operator can open it again until the last day for requests has passed

  Scenario: US-069-AC06 Moved days
    Given a waiting request and no approval yet
    When the operator moves the season
    Then the request still waits, and owner and operator see the new days

  Scenario: US-069-AC07 Who
    When somebody without the permission to decide campaigns reads or changes seasons in the operator area
    Then it is refused

Feature: US-070 Brand joins a season

  Scenario: US-070-AC01 Join
    Given an open season
    When an owner asks to join with a product and an operator approves it
    Then the home page shows the product in the season on its days, with the label

  Scenario: US-070-AC02 One for each brand and season
    Given a request of the brand for the season that is not refused, cancelled or stopped
    When the owner creates another one, also two at the same moment
    Then no more than one exists
    But after it was refused, cancelled or stopped, the owner can ask again

  Scenario: US-070-AC03 No more requests
    When the last day for requests has passed, or the season is closed
    Then a request cannot be created or sent for the first time
    But one that was sent before and returned or taken back can be sent again until the season ends

  Scenario: US-070-AC04 During the season
    When an operator approves a waiting request on a day of the season
    Then the product is shown at once
    But after the last day nothing can be approved

  Scenario: US-070-AC05 Full
    Given a season with one place left and two waiting requests
    When operators approve both at the same moment
    Then one is approved, and the other still waits and is told that the season is full
    And after the approved one is stopped, the other can be approved

  Scenario: US-070-AC06 Stopping
    Given a running season with products of two brands
    When one product is hidden, gets a new version, or its campaign is stopped
    Then only the other is shown
    And without any product the season is left out

  Scenario: US-070-AC07 The same rules
    Then a request counts towards the 3 of the brand
    And staff are denied, and another brand's request looks unknown
```

## 4. Technical completion

Both items are stories, so their scenarios are the criteria. The limit on time of R2-FS02 §5.3 also holds while a season with 10 products runs.

## 5. Solution design

Names of new types can change during implementation. Routes, fields, codes and states cannot without a spec revision.

### 5.1 Data

Migrations in schema `campaigns`, without a change for any other module.

| Table | Change |
| --- | --- |
| `seasons` | New: `id` (key); `name`, `text`, `first_day`, `last_day`, `last_request_day`, `product_limit`, `status`, `version` (concurrency token), `first_approved_at` (nullable), `created_at`, `updated_at` |
| `campaigns` | New nullable `season_id` with a foreign key to `seasons` that refuses deletion. The check on `type` also allows `seasonal_collection`. |

- A season belongs to no brand, so its key has no brand ID.
- Overlap: `EXCLUDE USING gist (daterange(first_day, last_day, '[]') WITH &&)`, written as SQL in the migration, because EF Core cannot describe it. PostgreSQL needs no extension for it. A violation (`23P01`) becomes `season_overlap`.
- A check says that `season_id` is set exactly for `seasonal_collection`.
- A unique index on `brand_id`, `season_id` leaves out `refused`, `cancelled` and `stopped`. A violation becomes `campaign_season_taken`.
- Rolling back fails while seasonal campaigns exist. That is accepted for synthetic data.

### 5.2 Domain

- New type `Season` beside `Campaign`, with the rules of §3 as methods without I/O: fields, changes, states, and whether it takes requests. Its limits are constants.
- `CampaignType.SeasonalCollection`: code `seasonal_collection`, 1 product, no periods of its own. Code that reads `Periods[0]` or `Periods[^1]` must allow for that. `LongestPeriod` becomes 31, so that every query by first day also finds seasonal campaigns.
- `first_day` and `days` of a seasonal campaign stay null until it is approved. **Approve** copies them from the season, and **take back** clears them. They cannot differ later, because the days are fixed from the first approval. So phase, the limit of 3 and the queries for running campaigns work as they are.
- Answers show the days of the campaign, or those of the season while the campaign has none.
- Sent `firstDay` or `days` for this type are refused with the existing codes, and so is a `seasonId` for another type with `campaign_season_invalid`.

### 5.3 Changes and locks

- Every change of a season locks its row with `FOR NO KEY UPDATE`, then counts approved campaigns in a later statement, then compares `version`. Do not use `FOR UPDATE`: a brand that creates a request holds its campaigns and waits for the key of the season, which would deadlock with an approval.
- **Approve** of a seasonal campaign locks the season first and the campaign second. It then checks the version of the season that the operator saw, that the season is not over, and the number of approved campaigns, unless it approves again. The first approval sets `first_approved_at` without raising the version.
- **Create** and the first **send** read the season without a lock. A request that is sent in the moment of closing may still arrive, and an operator decides on it.
- Taking back, cancelling and stopping do not touch the season.
- Seasons do not ask the gate, so that they can be prepared before campaigns are allowed. Requests and approvals ask it as before.

### 5.4 Operator API

Under `/api/v1/admin`, with `campaign.decide`. Bodies refuse unknown fields.

| Method and path | Result |
| --- | --- |
| `GET /seasons` | All seasons, latest first day first, without pages |
| `POST /seasons` | Body: `name`, `text`, `firstDay`, `lastDay`, `lastRequestDay`, `productLimit`. 201 with the season. |
| `GET /seasons/{id}` | One season |
| `PUT /seasons/{id}` | The same body with `version`. 200 with the season. |
| `DELETE /seasons/{id}?version=` | 204, only for `draft` |
| `POST /seasons/{id}/open`, `/close` | Body: `version`. 200 with the season. |
| `GET /campaigns?seasonId=` | New filter, together with each `filter` |
| `GET /brands/{brandId}/campaigns/{id}` | New `season`. `sharing` is null for this type. |
| `POST /brands/{brandId}/campaigns/{id}/decide` | New `seasonVersion`, needed to approve a seasonal campaign. Another version answers `campaign_changed`. |

- A season has the fields of §5.1 in camel case without `createdAt`, and `phase` (`upcoming`, `running`, `ended`), `takesRequests`, `areDaysFixed`, `waitingCount` and `approvedCount`.
- `SentCampaignResponse` gains `seasonName`, null for other types.
- `problems` of a waiting seasonal request gains `season_full` and `season_over`. They replace `first_day_passed` for this type. Both prevent an approval.

| Code | Status | When |
| --- | --- | --- |
| `season_unknown` | 404 | |
| `season_changed` | 409 | Another version |
| `season_state_invalid` | 409 | The state or the date does not allow it |
| `season_overlap` | 409 | Another season has one of the days |
| `season_days_fixed` | 409 | A product was approved already |
| `season_limit_too_low` | 409 | More products are approved |
| `season_full` | 409 | Approving one more than allowed |
| `season_name_invalid`, `season_text_invalid`, `season_days_invalid`, `season_request_day_invalid`, `season_limit_invalid` | 400 | With the field |

Approving after the season ended answers `campaign_not_showable`, like a first day that has passed.

### 5.5 Brand API

| Method and path | Change |
| --- | --- |
| `GET /brand/campaigns/options` | `types` gains `seasonal_collection` with empty `periods`. New `seasons`: those that take requests, earliest first day first, each with `campaignId`, the brand's own request that is in the way, or null. `shared` leaves this type out. |
| `POST /brand/campaigns` | New `seasonId`, needed for this type |
| `GET /brand/campaigns/{id}` and the other answers with a request | New `season`, null for other types |
| `GET /brand/campaigns` | New `seasonName`, null for other types |

For owners a season has `id`, `name`, `text`, `firstDay`, `lastDay`, `lastRequestDay`, `productLimit`, `approvedCount` and `takesRequests`. It never says which brands take part.

| Code | Status | When |
| --- | --- | --- |
| `campaign_season_invalid` | 400, field `seasonId` | Missing, unknown, never opened, or given for another type |
| `campaign_season_taken` | 409 | The brand has a request for this season |
| `season_closed` | 409 | The season takes no new requests, or it is over |

### 5.6 The public answer

`GET /public/campaigns` gains:

```text
season: { name, text, lastDay, products } | null
```

- `products` has the existing product shape, in a new random order for each answer. `season` is null without products.
- The running seasonal campaigns all belong to one season, because seasons cannot overlap. Check every one with `ShownParts` and `CampaignProblem.Find`, and keep all that can be shown instead of the first.
- Closing a season does not matter here.

### 5.7 Audit and events

- Audit actions `season.created`, `season.changed`, `season.opened`, `season.closed` and `season.deleted`, with the target `season`. They hold status, days and the number of products before and after, and never the name or text.
- Campaigns keep their audit actions, events, notices and emails. Nothing new is sent.

### 5.8 Home page and shared view

- Take `SeasonalCollection.tsx` and the styles of `.season` from commit `7f4555a` and move them to `@origin/storefront-view`, beside `Spotlight`. They take plain data, with the last day already written out.
- The section stands where it was: after the newest products and before the shops.
- Up to five products stand in one row, and six to ten in two rows, each on a floor of its own. With fewer than five the section must not look unfinished. On phones all stand on one shelf that scrolls sideways, also by keyboard.
- `CampaignPreview` shows a seasonal request as the season with this one product.
- `pickVaried` counts the products of the season as paid ones, so that the rest of the page lets other products go first.
- No cache, `loading.tsx` or Suspense. The page works without JavaScript.
- `/for-brands` already describes this type correctly and does not change.

### 5.9 Portals

Follow `DESIGN.md` "Back office". All copy is Thai, and every state is a word. The Thai word for a season is `เทศกาล`.

```text
Admin: menu "เทศกาล" in "จัดการ", at /seasons
  List    name, days, state, products approved / allowed, waiting      [สร้างเทศกาล]
  Page    form: name, text, days, last day for requests, number        [บันทึก]
          [เปิดรับคำขอ] [ปิดรับคำขอ] [ลบ]
          links to the waiting and approved requests of this season

Brand: form for a new campaign
  type Seasonal Collection → season (radio) → product | preview
          days, last day for requests, "อนุมัติแล้ว N จาก M สินค้า"
```

Admin:

- While days are fixed, they are shown as text with the reason.
- Saving changed days while requests wait first asks, and says how many.
- A dialog before closing says that approved products are still shown. Deleting also asks.
- The request page shows the season, its places and the new problems. Its form sends `seasonVersion`.
- The campaign list shows the name of the season beside the type, and keeps `seasonId` in the address.
- Labels for the new audit actions and target.

Brand:

- Without a season that takes requests, the type says so and cannot be chosen. A season with an own request links to it instead.
- A full season says that it is full now, that a request can wait, and that it counts towards the 3.
- Before taking back an approved request, the dialog adds that the place becomes free for others.

Cover loading, error, lost access and conflict. Typed values stay after a refusal. Everything works by keyboard and at 390 px.

### 5.10 Local seed

`tools/seed-storefront.mjs` adds one open season that started three days ago, lasts 14 days and has approved products of five demo brands with cut-out covers. No shop passes 3 campaigns. It is added on its own, also when other demo campaigns already run, and only if no season has one of these days. It never changes other seasons or campaigns.

### 5.11 What later slices rely on

R2-FS04 counts seasonal campaigns like the others. Their approved days are those of the season, so a product that was approved later was not shown before its first `approved` decision.

## 6. Security and limits

- Name and text are plain text and are never rendered as HTML.
- Owners learn only how many products are approved. A season that was never opened looks unknown to them.
- The public answer names no other season, no number of places and nothing that waits.
- No scheduler or job opens, closes or ends a season.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. Nothing is merged before C05.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | `Season`, migration for `seasons`, operator API for seasons, audit, API types | §§3 A season, 5.1 to 5.4, 5.7; `Campaign.cs`, `CampaignsDbContext.cs`, `CampaignAccess.cs`, `DeleteCampaign.cs`, `CreateTaxonomyTerm.cs` (constraint to error) | — | US-069-AC02, AC03, AC07; AC01 and AC05 without brands | U; I for Campaigns, with `Smoke`; architecture tests; `api:check`, `api:compat` | Operators can prepare, open, close and delete seasons, and none overlap |
| C02 | Type `seasonal_collection`, migration for `campaigns`, options, creating, sending, approving, fixed days, problems, list filter, public answer, API types | §§3, 5.1 to 5.6; `CampaignContent.cs`, `CreateCampaign.cs`, `SendCampaign.cs`, `DecideCampaign.cs`, `CampaignProblem.cs`, `CampaignResponses.cs`, `GetPublicCampaigns.cs`, `CampaignRequests.cs` (tests) | C01 | US-069-AC01, AC04 to AC06; US-070 through the API | U; I for Campaigns, Catalogue and Notification, with `Crash` and `Smoke`; architecture tests; `api:check`, `api:compat` | A product can join, be approved, be shown and be stopped, and no season has too many |
| C03 | Shared season view, home page, seed | §§5.8, 5.10; `Campaigns.tsx`, `campaigns.css`, `HomePage.tsx`, `load-campaigns.ts`, `variety.ts`, `seed-storefront.mjs`, `seed-campaigns.sql` | C02 | Look of US-070-AC01 and AC06 | Existing Vitest, lint, format, types, build; M1 | The seeded season stands on the home page with the label |
| C04 | Brand portal: season in the form, reader, list and preview | §5.9 Brand; `CampaignFields.tsx`, `campaign-values.ts`, `CampaignReader.tsx`, `PreviewPane.tsx`, `labels.ts` | C03 | Screens for US-070 | Existing Vitest, lint, format, types, build; the brand part of M2 | An owner joins a season and understands every refusal |
| C05 | Admin portal: seasons, request page, list, labels; README, `docs/core-rules.md`, `DESIGN.md`; final check | §5.9 Admin; `TaxonomyPage.tsx`, `TermForms.tsx`, `AppLayout.tsx`, `SessionGate.tsx`, `CampaignPage.tsx`, `DecisionForm.tsx`, `CampaignsPage.tsx`, audit `labels.ts` | C04 | Screens for US-069; recheck all | Existing Vitest, lint, format, types, build; M2; `node tools/verify.mjs` | Every criterion passes together |

Integration checkpoints follow C02 (the whole API), C03 (API and home page) and C05 (everything).

In C05, `docs/core-rules.md` gets: seasons never overlap, their days are fixed from the first approval, a season allows a limited number of approved products, and a seasonal campaign takes its days from the season when it is approved. The rule that no count of campaigns is a limit gets this exception.

## 8. Verification and decisions

Confirmed test seams, both existing:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types, `tests/Modules.UnitTests/Campaigns` | Limits of the fields, midnight in Bangkok, which change each state allows, when requests are taken | Anything that needs the database |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Campaigns` | Overlap, races, the number of products, access, and what the public answer shows | Every page |

The project developer chose no new portal or `HomePage` tests for this slice. Existing ones must still pass, and their test data gets the new fields.

| Criteria | Check |
| --- | --- |
| US-069-AC01, AC05, AC06 | I, with the options of a brand. M2. |
| US-069-AC02 | U for each limit, I for one refusal with its field |
| US-069-AC03 | I, also two at the same moment |
| US-069-AC04 | U for the rule, I with a real approval |
| US-069-AC07, US-070-AC07 | I |
| US-070-AC01, AC06 | I for the answer, M1 for the page |
| US-070-AC02 | I, also two at the same moment |
| US-070-AC03, AC04 | U for the dates, I for closing and for an approval on a day of the season |
| US-070-AC05 | I, two approvals at the same moment, repeated several times |

| Manual check | Steps |
| --- | --- |
| M1 in C03 | With AppHost and the seed, at 390 px and desktop, by keyboard and without JavaScript: see the season with its label and last day, reload for another order, follow the links. Look at 1, 4, 5, 6 and 10 products, and at the page without a season. Measure R2-FS02 §5.3 with 10 products. |
| M2, the brand part in C04 and all of it in C05 | Create, change, open and close a season, and see each refusal. Move days while a request waits. Join as owner, return, correct and approve. Fill a season, stop a product and approve the next. Look at the new fields after a conflict, with campaigns paused, and at both previews. |

Commands are in the README.

### Decisions

Decided by the project developer on 2027-01-02:

1. Closing only ends new requests. Approved products are still shown, and the season can be opened again.
2. Brands can ask and operators can approve during the season. This narrows the shared rule that a campaign starts tomorrow at the earliest: for this type it holds for the season. The story texts do not change.
3. A season lasts 7 to 31 days.
4. A season has at most 10 products, and all approved ones are shown.
5. Requests follow a season whose days change before the first approval, without an email.
6. A full season still takes requests and says so.
7. A request that was sent once can be corrected and sent again until the season ends.
8. Tests use only the two seams above.

Approved with this spec:

9. A season starts at most 365 days ahead. Its name has 2 to 40 characters and its text 20 to 200.
10. Drafts of seasons also block their days, and only a season that was never opened can be deleted.
11. The days stay fixed after the first approval, even if that campaign ends.
12. An approval is refused if the season changed after the operator opened the request.
13. Seasons can be prepared and opened while campaigns are off.

The project developer approved revision 1 on 2027-01-02, with decisions 9 to 13, chunks C01 to C05 and the verification. This covers synthetic data only.

### Risks

- Without portal and `HomePage` tests, a missing label, a broken form or a wrong text is found only by eye in M1 and M2.
- An opened season without any approval keeps its days until they are moved or over.
- A brand that joins late is shown for fewer days. The form shows the last day.
- Every opening of the home page asks about up to 10 more brands during a season. R2-FS02 §5.3 has the limit and what to do.
- This slice authorizes no real activity. Gate L3-M, VAL-60 and VAL-61 stay open. BRD 1.3 and TDD 1.3 are not formally signed off, and approval here accepts them as the baseline for this slice only.
