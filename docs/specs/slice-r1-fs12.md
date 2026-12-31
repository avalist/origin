---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS12
stories:
  "23":
    story_revision: 1
    depends_on: ["22", "32", "34"]
    dependency_revisions: {"22": 3, "32": 1, "34": 1}
  "24":
    story_revision: 1
    depends_on: ["79", "84", "13", "23"]
    dependency_revisions: {"79": 1, "84": 1, "13": 4, "23": 1}
  "29":
    story_revision: 1
    depends_on: ["79", "55"]
    dependency_revisions: {"79": 1, "55": 1}
  "30":
    story_revision: 1
    depends_on: ["14", "29"]
    dependency_revisions: {"14": 4, "29": 1}
---

# R1-FS12 — Public storefront and product page

## 1. Objective, scope and non-goals

A guest opens a shared link, sees a brand's published storefront and its products as they are now, and goes to the brand's own channel to buy.

| Item | Adds |
| --- | --- |
| US-023 (#23) | A permanent shop address, and publishing from the brand portal |
| US-024 (#24) | The public shop page |
| US-029 (#29) | The public product page |
| US-030 (#30) | Links out to the brand's channels |

Not in this slice:

- A homepage, product lists, taste picker, search or menu (R1-FS13, R1-FS14). Guests arrive by a link.
- Canonical addresses, sitemap, indexing, product slugs, and changing a shop address (R1-FS14, #87).
- A brand taking its own storefront down. Until this is planned, it can publish a smaller version or ask an operator to hide the page.
- Any cache of pages, data or images.
- Cart, reviews, events, roast dates and stock from the demo. They are not R1 capabilities.
- Consumer sign-in, favorites and follows (R1-FS15, R1-FS16).

## 2. Traceability and prerequisites

- GitHub [#23](https://github.com/avalist/origin/issues/23), [#24](https://github.com/avalist/origin/issues/24), [#29](https://github.com/avalist/origin/issues/29), [#30](https://github.com/avalist/origin/issues/30), all at source revision 1. [R1 plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) §4. [BRD 1.3](../BRD.md) FEAT-02, FEAT-04, FEAT-16, BR-R1-01, BR-R1-06, BR-R1-15, BR-R1-17. [TDD 1.3](../TDD.md) §§5.1 to 5.3.
- [Core rules](../core-rules.md) PD-04, PD-26, AP-D08, TDD-PD03, SR-PD04.
- The stories say "verified channel". BR-R1-06 replaced that: a channel is `live`, and no text calls it verified or checked.
- Every external prerequisite is closed on GitHub: #13, #14, #22, #32, #34, #55, #79, #84. The contracts named below exist on `main`.
- **TSP-04 (#92)** has no evidence. This slice uses that spike's own fallback, which is to cache nothing. The [replan](../plans/release-1.md#r1-fs12-replan-2026-12-31) removed #92 from the prerequisites of #24 and #29. It must be resolved before any slice adds a cache.

Internal order: US-023 → US-024, US-029 → US-030.

## 3. Business rules and acceptance

### Shop address

- The address of a shop is `/{slug}`, and of a product `/{slug}/products/{productId}`.
- The owner chooses the slug once, after confirming that it is permanent. Nobody can change it in this slice, and it is never given to another brand.
- It has 3 to 40 characters: `a-z`, `0-9` and single hyphens inside, with at least one letter. Capital letters are made small.
- It is unique. Reserved words are refused (§4.1).
- The brand must be approved. A brand without a slug cannot request publishing and has no public pages.
- Staff with `storefront.manage` see the slug, or that the owner must choose it.

### Publishing

- The editor publishes the saved version only. With unsaved changes, it asks to save first.
- The page says which of these is true: never published, waiting, published, published with newer saved changes, or failed with a reason. Waiting and failed are never shown as published, and an earlier published version stays public meanwhile.
- While an operator hides the storefront, publishing works and the page stays hidden, as in R1-FS09.
- No paid membership is asked for.

### What a guest sees

| Page | Shown when all of these hold |
| --- | --- |
| Both | `public_publishing` is allowed for the brand, the brand is approved and not hidden, and it has a slug |
| Shop | An acknowledged version exists and is intact, and no operator hides the storefront |
| Product | `IPublishedProducts` returns the product. The storefront does not matter. |

- Everything else gets the same "not found" page with status 404, whatever the reason.
- If the API fails or does not answer, the page has status 500 and shows no brand or product facts.
- A change counts for the next request. A page that is already open can stay as it is.

**Shop page:** the parts of the acknowledged version, then the seller's approved public facts with the `VerifiedBadge` text. Products are those that the brand chose, in its order, and still published.

**Product card:** cover, title, main taste, category, and one of these:

| Sizes | Card |
| --- | --- |
| Some are `available` | Lowest live price among those, with `เริ่มต้น` if their prices differ |
| Otherwise some are `coming_soon` | `เร็ว ๆ นี้`, no price |
| Otherwise some are `sold_out` | `หมดชั่วคราว`, no price |
| All are `discontinued` | No card |

**Product page:** images, title, main taste and other tastes, description, notes, claims, category facts, every size with its live price and availability, the seller, and links to buy. All facts come from the published version, except live price and availability. A product whose sizes are all discontinued keeps its page, says `เลิกจำหน่ายแล้ว`, and has no link to buy.

- Both pages tell search engines not to index them.
- No page asks for sign-in or promises stock, sale, delivery or refund.

### Links out

- A product page lists every live channel of the brand, only while at least one size is `available`. The one added first comes first, as `IVerifiedBrands` returns them.
- Beside the links: `การซื้อ ชำระเงิน จัดส่ง และคืนเงิน เป็นเรื่องระหว่างคุณกับร้าน นอก Coffee Collective เราไม่ได้ตรวจว่าช่องทางนี้เป็นของร้าน`. Each link names the channel type and the host that it leads to.
- The contact part of the shop page links the channels that the brand chose, with the same notice.
- A link opens a new tab through our redirect, which checks everything again. It takes IDs only, never an address.
- If the link is no longer allowed, the guest returns to the page they came from, which says that the channel cannot be used now.
- A click counts as intent, never as a sale. Failed counting never stops the visit.

### Scenarios

```gherkin
Feature: US-023 Publish the storefront

  Scenario: US-023-AC01 Choose a permanent address
    Given the owner of an approved brand without a slug
    When they confirm a free and valid slug
    Then it is stored with an audit record, and a second, different one is refused

  Scenario: US-023-AC02 Refused addresses
    When a slug is malformed, reserved, or taken by another brand, also at the same moment
    Then it is refused with a reason and nothing is stored

  Scenario: US-023-AC03 Who may choose
    When staff, a brand without approval, or someone from another brand tries to set it
    Then nothing changes

  Scenario: US-023-AC04 Publish the saved version
    Given a slug and a complete saved version
    When someone with storefront.manage publishes it
    Then the page says that it waits, and says published only after that exact version is acknowledged

  Scenario: US-023-AC05 Not ready or failed
    When the slug is missing, a part is incomplete, a reference no longer qualifies, or the request fails
    Then the editor says why, and an earlier published version stays as it was

  Scenario: US-023-AC06 Drafts stay private
    When a newer draft is saved, or a guest asks for a preview route
    Then no public page or answer shows any of the draft

Feature: US-024 Public shop page

  Scenario: US-024-AC01 See the shop
    Given a shop that may be shown
    When a guest opens its address, also without JavaScript
    Then they see the acknowledged parts, images, seller facts and the products that count now

  Scenario: US-024-AC02 Hidden and unknown look the same
    When the slug is unknown, nothing is published, or the brand, storefront or activity is stopped
    Then the next request gets the same 404 page, with no fact of the brand in the page or its metadata

  Scenario: US-024-AC03 Shown again
    When the last restriction ends
    Then the next request shows the acknowledged version again

  Scenario: US-024-AC04 Products that no longer count
    When a chosen product is unpublished, in review, hidden, discontinued or of an inactive brand
    Then it is absent, and the rest of the page stays

  Scenario: US-024-AC05 Card price
    Then each card follows the table in "What a guest sees", with live values

Feature: US-029 Product page

  Scenario: US-029-AC01 See the product
    Given a product that counts
    When a guest opens its address
    Then every fact is from the published version, with the live price and availability of each size

  Scenario: US-029-AC02 Nothing of a draft
    When the brand changes the title, claims, images or sizes in a draft
    Then the page and its metadata do not change

  Scenario: US-029-AC03 Live changes
    When the brand changes a live price or availability
    Then the next request shows it

  Scenario: US-029-AC04 Hidden products
    When the product or brand stops counting, or the product belongs to another shop
    Then the next request gets the 404 page

Feature: US-030 Visit the brand's channel

  Scenario: US-030-AC01 Go to the channel
    Given an available product and a live channel
    When a guest presses its link
    Then they have seen the notice, and arrive at the current address of the channel without signing in

  Scenario: US-030-AC02 No longer allowed
    When the channel was removed or is in review, the product has no available size, or either stopped counting
    Then the guest is not sent out

  Scenario: US-030-AC03 No open redirect
    When someone adds or changes an address in the link, or uses a channel of another brand
    Then they are never sent there

  Scenario: US-030-AC04 Count apart from sales
    Given visitor_events is allowed
    Then an opened page adds one view and an allowed redirect one click, bots and prefetches add none,
    and the visit works when counting fails or is not allowed
```

## 4. Solution design

Names of new types can change during implementation. Routes, columns, error codes, audit actions and settings cannot without a spec revision.

### 4.1 Slug, in Seller

- `seller.brands.slug`: `text`, null at first, with a unique index and a check of the format. One migration, nothing to fill in.
- `Domain/ShopSlug.cs` (new) holds format and reserved words. `Brand.ChooseSlug` accepts the same slug again and refuses another one.
- Reserved: `about`, `account`, `admin`, `api`, `articles`, `assets`, `auth`, `brand`, `brands`, `cart`, `carts`, `categories`, `category`, `chocolate`, `coffee`, `coffees`, `coffee-collective`, `collections`, `contact`, `craft-chocolate`, `discover`, `events`, `favorites`, `feed`, `following`, `help`, `home`, `journal`, `legal`, `login`, `logout`, `matcha`, `new`, `new-releases`, `news`, `origin`, `press`, `privacy`, `products`, `register`, `roasters`, `robots`, `search`, `shop`, `shops`, `sign-in`, `sign-up`, `sitemap`, `static`, `storefront`, `support`, `system`, `tastes`, `tea`, `terms`, `www`.
- Two brands that choose the same slug at once: the unique index decides. Map the violation as `CreateTaxonomyTerm.cs` does.
- Audit action `brand.address_chosen` in the same transaction, with the slug.
- `Storefront:Origin` (new setting) is the public address of the storefront, with the rules of `Brand:Origin`. AppHost sets `http://localhost:3000`.

### 4.2 Contracts between modules

In `src/BuildingBlocks/Brands`:

| Contract | Implemented by | Answers |
| --- | --- | --- |
| `IShopAddresses` (new) | Seller | The brand of a slug, and the slug of a brand. Never permission to show anything. |
| `IPublishedProducts.FindCardsAsync` (new method) | Catalogue | For given products that count: ID, title, category, main taste, cover image ID, availability, lowest available price, and whether prices differ |
| `IPublicStorefronts` (new) | Content | Whether the storefront of a brand is shown now |

- Do not add fields to `PublishedProduct`. It is part of existing API answers, and `api:compat` counts a new field as a break.
- The card rule is a pure function in `Catalogue/Domain/CardOffer.cs` (new), using `ProductVariant.DeriveAvailability`.
- `IPublicStorefronts` and `OpenPublicStorefrontImage` share one check in Content, so that page and images cannot differ.
- Nobody keeps an answer longer than the request.

### 4.3 API

| Route | Module | Result |
| --- | --- | --- |
| `GET /brand/shop-address` | Seller | `slug` or null, `url` or null, `origin` or null, `canChoose`. Needs `storefront.manage`. |
| `PUT /brand/shop-address` | Seller | Body `slug`. 204. Owner only, `brand_onboarding` and an approved brand. |
| `GET` and `PUT /brand/storefront/draft` | Content | As before, plus `publicationFailure`: the code of the newest request if it failed, or null |
| `POST /brand/storefront/publications` | Content | As before, plus `shop_address_required` (409) |
| `GET /public/shops/{slug}` | Content | Brand ID, slug, public facts, theme, blocks with cards and channels |
| `GET /public/shops/{slug}/products/{productId}` | Catalogue | Brand ID, slug, public name, seller facts, `storefrontShown`, published facts with labels, image IDs, sizes, channels |
| `GET /public/shops/{slug}/channels/{channelId}/visit` | Content | 302 to the channel |
| `GET /public/shops/{slug}/products/{productId}/channels/{channelId}/visit` | Catalogue | 302 to the channel |

- All are under `/api/v1`. The public ones are anonymous and get `private, no-store` and `nosniff` from the existing middleware.
- New codes: `shop_slug_invalid`, `shop_slug_reserved` (400), `shop_slug_taken`, `shop_slug_fixed`, `shop_address_required` (409), `page_unknown` (404). Every public refusal is `page_unknown`.
- `channels` in the product answer is empty unless a size is `available`. Terms carry the label of the published version.
- Read the product in this order: gate, brand, `IPublishedProducts`, then the content of exactly that `RevisionId`.
- **Visit:** check as for the page, then that the channel is among `IVerifiedBrands` channels now. For a product, also that a size is `available`. For the shop, that a shown contact part holds the channel. Call `ClickedOutAsync`, then answer 302 with the stored address.
- **Refused visit:** 302 to `/{slug}` or `/{slug}/products/{productId}` with `?channel=closed`, built from the stored slug and the parsed ID. The page itself then decides what to show. An unknown slug gets 404.
- **Views:** the two page routes call `ViewedAsync` after every check. Images and visits never do.

### 4.4 Storefront app

| Path | Content |
| --- | --- |
| `src/app/layout.tsx` | Site header and footer. `<main>` moves to the pages, because `@origin/storefront-view` brings its own. |
| `src/app/[shop]/page.tsx` (new) | Shop page |
| `src/app/[shop]/products/[productId]/page.tsx` (new) | Product page |
| `src/features/shop`, `src/features/product` (new) | Loading, seller panel, stage, sizes, links to buy |
| `next.config.ts` | Passes `/api/v1/public/:path*` to `API_HTTP`, so that images and visits work on the same origin locally. In AWS the edge routes `/api` (TF-18). No other API path passes. |

- `getApi()` also forwards the visitor's `User-Agent`, `Sec-Purpose`, `Purpose`, `X-Purpose` and `X-Moz`, and nothing else.
- `generateMetadata` and the page share one API call through React `cache()`, so that one visit is one view.
- No `'use cache'`, `revalidate`, `generateStaticParams`, `loading.tsx` or Suspense on these routes.
- Links between pages are plain `<a>`. `next/link` prefetches and keeps pages in the browser.
- `page_unknown` calls `notFound()`. Any other failure is thrown.
- Metadata: title, description, Open Graph title, description and cover, and `robots: noindex`. It must be in the `<head>` of the first response for every visitor. Next.js may stream it, so set `htmlLimitedBots` to match all user agents. `STOREFRONT_ORIGIN` gives the absolute address of the image.
- `@origin/storefront-view` gains optional `price`, `availability`, `href` for a product, and `href` and a notice for channels. Without them the output stays the same, so both portals do not change.

### 4.5 Design

Follow the demo: `site/index.html` for the header, footer, colour and type, `site/ban-tawan-sai/index.html` for cards and the seller panel, and `site/ban-tawan-sai/coffee/doi-chao-daeng.html` for the product page. Use the tokens of `@origin/ui` and [DESIGN.md](../../DESIGN.md), not the demo's stylesheet.

```text
Shop page                                  Product page, from 60rem
+ Coffee Collective  เว็บไซต์ตัวอย่าง ------+   +------------------+  Title
| banner | logo, shop name   (palette)  |   | taste-coloured   |  taste · notes
+----------------------------------------+   | stage, stays in  |  description
| greeting, story, gallery as chosen     |   | view             |  size | price | status
| [plate] [plate] [plate] [plate]        |   |     photo        |  [Shopee ↗] [LINE ↗]
|  title · taste · category              |   |                  |  notice beside the links
|  เริ่มต้น ฿320                           |   +------------------+  category facts
| channels, with the notice              |   other photos          seller, link to the shop
| ใครอยู่หลังร้านนี้: badge text, facts     |
+ green footer --------------------------+   Below 60rem: one column, stage first
```

- **From the demo:** inset panels, green footer with the wordmark, taste wall and floor behind each product, photo standing below the seam, pill buttons in Origin Green (cream on `intense`), quiet prices near body size.
- **Different on purpose:** photos of brands are not cut out, so they keep `object-contain` and small corners, without a shadow or label. Sizes are a list and not a choice, because nothing is ordered here.
- **Left out:** menu, search, cart, reviews, events, roast scale. The header has only the wordmark and `เว็บไซต์ตัวอย่าง`, which stays while the data is synthetic.
- The seller panel uses `VerifiedBadge` wording from `@origin/ui`, never the demo's `ตรวจตัวตนแล้ว`.
- Product pages link to the shop only when `storefrontShown` is true. Otherwise the name is text.
- Availability is always written in words. New tabs are announced in the link text. Focus, contrast 4.5:1, 390 px width and reduced motion as in DESIGN.md.
- States: no cover, one or many photos, long Thai titles, no channel (`ร้านยังไม่มีช่องทางที่เปิดให้ซื้อ`), sold out, coming soon, discontinued, closed channel, 404, API failure.

### 4.6 Brand portal

- Above the editor, one bar shows the address, the state of publishing, and the button `เผยแพร่หน้าร้าน`, or `ดูหน้าร้าน` once published.
- Without a slug the owner gets a field with `{origin}/` in front, and a dialog that says the address is permanent. Staff read that the owner must choose it.
- While a publication waits, read the draft again every 2 seconds, and stop after 1 minute with a button to check again.
- Texts for `shop_address_required`, `storefront_incomplete`, `storefront_empty`, `storefront_reference_invalid`, `storefront_changed` and each failure code. `ลูกค้ายังไม่เห็นหน้านี้` appears only while that is true.

### 4.7 Rollout and rollback

Deploy the migration, API and worker, portal, then the storefront. The column is optional, so earlier code runs with it. Brands that already have an acknowledged version stay without public pages until the owner chooses a slug. Going back keeps the slugs.

### 4.8 What later slices rely on

- R1-FS13 uses `FindCardsAsync` and the same card. R1-FS16 adds favorite and follow buttons to both pages.
- R1-FS14 (#87) decides indexing, canonical addresses, product slugs and changed shop slugs. Addresses of this slice must keep working or redirect.
- TF-18 (#81) routes `/api` on the storefront's host and must not cache pages or `/api/v1/public`.
- Whoever adds a cache resolves TSP-04 (#92) first.

## 5. Security and limits

- Nothing distinguishes a hidden brand, storefront or product from an unknown one. The slug itself is public knowledge.
- The redirect sends people only to an address that `ChannelAddress` accepted. Nobody proved that it belongs to the brand, and the notice says so.
- Brand text is rendered as text. Outgoing links have `rel="noopener nofollow"`.
- The portals' API paths are not reachable through the storefront's host.
- Public routes have no rate limit. Decide one before real visitors (TSP-19).

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Slug: column, rule, both routes, `IShopAddresses`, setting, audit, API types | §§3 Shop address, 4.1 to 4.3; `Domain/Brand.cs`, `ChangeChannel.cs`, `CreateTaxonomyTerm.cs` (unique index), `BrandPortal.cs`, `ChannelAddressTests.cs` | — | US-023-AC01 to AC03 | U; existing I for Seller, with `Smoke` for the migration; `api:check`, `api:compat` | An owner sets a slug once, and every refusal has its code |
| C02 | `shop_address_required`; portal bar, address, publishing | §§3 Publishing, 4.6; `PublishStorefront.cs`, `StorefrontPage.tsx`, `labels.ts`, `queries.ts` | C01 | US-023-AC04 to AC06 | Existing I for Content; existing Vitest, lint, types and build of the portal; M1 | The owner publishes from the portal, and every state is told apart |
| C03 | Public API: cards, shop, product, visits, counting, API types | §§3 What a guest sees, Links out, 4.2, 4.3, 5; `OpenPublishedImage.cs`, `StorefrontPage.cs`, `PublishedProducts.cs`, `ListingContent.cs`, `IMarketingCounts.cs` | C01 | US-024, US-029, US-030 through the API | U; existing I for Catalogue, Content and Reporting; architecture tests; `api:check`; M2 to M5 with `curl` | Each route answers only what may be shown now |
| C04 | Storefront shell and shop page, `@origin/storefront-view` | §§4.4, 4.5; `layout.tsx`, `shared/api.ts`, `Storefront.tsx`, `site/index.html`, `site/ban-tawan-sai/index.html` | C03 | US-024 | Existing Vitest, lint, types and build of all three apps; M2, M3, M6 | A guest sees the shop, and both portals look as before |
| C05 | Product page and links out; README, `docs/core-rules.md`, `DESIGN.md`; final check | §§3 Links out, 4.4, 4.5; `ContentPanels.tsx` of `system-admin`, the demo's product page | C04 | US-029, US-030; recheck all | Lint, types and build; M1 to M7; `node tools/verify.mjs` | Every criterion passes together |

In C05, `docs/core-rules.md` gets the permanent slug, the order of public checks, the redirect rule, and that public pages cache nothing.

## 7. Verification

The project developer confirmed one test seam on 2026-12-31:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain rules, `tests/Modules.UnitTests/Seller` and `/Catalogue` | Slug format, reserved words and choosing once; which price or word a card shows | Everything that needs the database, HTTP or a page |

New automated tests are written only there. Tests through the HTTP API, the brand portal and rendered pages were offered and not chosen. Existing tests must keep passing. Their shared setup may choose a slug, because publishing now needs one.

The rest is checked by hand against AppHost with synthetic data, using a production build of the storefront (`next build` and `next start`). Report each result with the command or steps in the session or PR.

| Check | Steps and expected result | Criteria |
| --- | --- | --- |
| M1 Publishing | As owner and as staff: choose a slug, try a taken and a reserved one, publish, save a newer draft, publish an incomplete one. Send two brands' requests for one slug at once. | US-023 |
| M2 Hide and show | Request both pages with `curl` twice, so that anything cached is warm. Then one at a time: hide the brand, storefront and product, pause `public_publishing`, move the product to review, make the brand inactive. The very next request is a 404 with no name or title in the HTML. Undo each, and the very next request shows the page. | US-024-AC02 to AC04, US-029-AC04 |
| M3 Races | Hide the storefront while a publication waits, and let the worker finish: still 404. Then lift it: the new version appears. Stop the API: status 500 without facts. | US-024-AC02, AC03 |
| M4 Live values and drafts | Change a live price and availability, and edit the draft's title, claims and image. Only the live values change on the page and in the metadata. | US-024-AC05, US-029-AC01 to AC03 |
| M5 Visits and counts | Follow each link. Try a removed channel, one in review, another brand's, a sold out product, and an added `?url=`. Compare `reporting` totals after a browser visit, a bot, a prefetch and with `visitor_events` closed. | US-030 |
| M6 Pages | Every state in §4.5 at 390 px and desktop, by keyboard, without JavaScript, and in all five palettes. Compare with the demo pages. | US-024-AC01, US-029-AC01 |
| M7 Headers | Both pages answer `no-store` and `noindex`, metadata is in the first `<head>`, and the build lists both routes as dynamic. | US-024, US-029 |

M2, M3 and M7 stand in for the evidence of TSP-04 on these pages. They show one state of the code, not that it stays so.

## 8. Decisions, approvals and risks

Decided by the project developer on 2026-12-31:

1. Nothing is cached, and #92 moves to the first slice that wants a cache.
2. The demo's look is used on the shop and product pages. No homepage.
3. Slugs for shops, product addresses by ID. The owner chooses the slug once.
4. All live channels with the notice beside them, one click.
5. Cards show the lowest available price.
6. A brand cannot take its storefront down in this slice.
7. New automated tests cover the slug and card price rules only.

8. Pages are `noindex` until R1-FS14.
9. A product page works while the storefront is hidden or not published.
10. A discontinued product loses its card and keeps its page, without links to buy.
11. A refused link returns the guest to our page with a message.
12. The reserved words in §4.1 and the notice in §3.

The project developer approved the draft on 2026-12-31: the business rules in §3 as business owner or with the Founder's agreement, and the design, chunks C01 to C05, verification and replan as technical owner. This covers synthetic data only.

Risks:

- No automated test covers the public routes, the redirect or the pages. A later change can show something hidden, or add a cache, without any check failing. Repeat M2, M3 and M7 after changing public routes, `next.config.ts` or the Next.js version. Reconsider this before anything is public.
- A slug can use another company's name. Nobody reviews it, and an operator can only hide the brand.
- A typing mistake in a slug is permanent until R1-FS14.
- Texts and claims are not reviewed by default (R1-FS07), so real publishing stays off.
- Without JavaScript, the page for an API failure can be empty. Its status is still 500.
- No cache means that every visit reads the database several times. Load is not measured.
- This slice authorizes no real activity. BRD-VAL-02, 03, 05 and 06 and TVAL-05, 10 and 23 stay open for real data.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
