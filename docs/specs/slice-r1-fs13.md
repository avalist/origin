---
revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS13
stories:
  "27":
    story_revision: 1
    depends_on: ["78", "79"]
    dependency_revisions: {"78": 1, "79": 1}
  "28":
    story_revision: 1
    depends_on: ["27"]
    dependency_revisions: {"27": 1}
  "56":
    story_revision: 1
    depends_on: ["28", "29"]
    dependency_revisions: {"28": 1, "29": 1}
  "57":
    story_revision: 1
    depends_on: ["28", "29"]
    dependency_revisions: {"28": 1, "29": 1}
  "78":
    kind: technical
    story_revision: 1
    depends_on: ["55"]
    dependency_revisions: {"55": 1}
---

# R1-FS13 — Search, related products and new releases

## 1. Objective, scope and non-goals

A guest starts from a taste, a word or what is new, narrows the list, and reaches a product page of any brand. No sign-in, no paid rank, and nothing hidden shows up, not even in a count.

| Item | Adds |
| --- | --- |
| TF-15 (#78) | One query for products of all brands that may be shown now, and Thai and English text matching |
| US-027 (#27) | Tastes on the home page, and the product list by taste and tag |
| US-028 (#28) | Search, filters and sorting |
| US-056 (#56) | Related products on the product page |
| US-057 (#57) | The New Releases page |

Not in this slice:

- Editorial content, featured products, collections, brand lists, category landing pages, indexing and sitemap (R1-FS14).
- Favorites, follows, restock news and the feed (R1-FS16).
- Suggestions while typing, spelling correction, saved searches, and recording what people search for.
- Filters for grind, pack weight and cacao percentage.
- A screen for search words. Changing them needs a migration.
- `pg_trgm`, a search engine, and any cache.

## 2. Traceability and prerequisites

- GitHub [#27](https://github.com/avalist/origin/issues/27), [#28](https://github.com/avalist/origin/issues/28), [#56](https://github.com/avalist/origin/issues/56), [#57](https://github.com/avalist/origin/issues/57), [#78](https://github.com/avalist/origin/issues/78), all at source revision 1, under parent [#120](https://github.com/avalist/origin/issues/120). [R1 plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) §§4, 5.
- [BRD 1.3](../BRD.md) FEAT-04, FEAT-17, BR-R1-14, BR-R1-16. [TDD 1.3](../TDD.md) §§4.2, 5.1, 5.4. [Core rules](../core-rules.md) PD-09, AP-D08, TDD-PD01, SR-PD04.
- External prerequisites #29, #55 and #79 are closed on GitHub, and their contracts are on `main`.
- **TSP-06 (#94)** is accepted ([R1-FS06 §1](slice-r1-fs06.md)). Normalized text with synonyms on PostgreSQL passed 60 of 60 cases. Without synonyms, eight missed the first five. TSP-18 owns any trigram index.
- The four-category dictionary that TF-15 asks for is in [R1-FS06 §2](slice-r1-fs06.md).
- **TSP-04 (#92)** is still open. This slice caches nothing, so it does not block.
- R1-FS12 §4.8 expected this slice to use `FindCardsAsync`. That method reads one brand at a time, so this slice adds a query for all brands.

Internal order: TF-15 → US-027 → US-028 → US-056 and US-057.

## 3. Business rules and acceptance

### Which products appear

A product is **discoverable** when all of these hold at the moment of the request:

- its product page can be opened (R1-FS12 §3): `public_publishing` is allowed for the brand, the brand is approved for the category, not hidden and active, it has a shop address, and the latest version is `published` and not hidden
- at least one size is not `discontinued`

Lists, totals, filter options, their counts, related products and new releases use only discoverable products. A change counts for the next request.

A product is **buyable** when at least one size is `available`.

### Product list

- **Category:** one at a time, or all. **Everything else:** several values. Values of one filter widen the result, and different filters narrow it.
- **Always offered:** category, taste, brand, price, and `พร้อมขาย` for buyable products.
- **Offered after choosing a category:** its tags, its attributes and its formats.

| Category | Attributes |
| --- | --- |
| Coffee | Origin, process, roast |
| Tea | Origin, type, processing |
| Matcha | Origin, intended use |
| Craft chocolate | Cacao origin, type |

- **Taste** matches any taste of the product, not only the main one.
- **Price** is a range in whole baht, with one or both ends. One and the same size must be `available`, in the range, and in a chosen format. Without a price, a chosen format matches any size that is not `discontinued`, and together with `พร้อมขาย` the same size must be `available`.
- **Options** show a label and the number of products that they would give with the other filters as they are. Options without products are left out, except chosen ones.
- A value that nobody knows, also the address of a hidden shop, matches nothing. A filter that the chosen category does not have is ignored.

| Order | Rule |
| --- | --- |
| No search, `สลับร้าน` | Buyable first. Then, if tastes are chosen, products with one of them as main taste. Then the newest product of each brand, the second newest of each, and so on. |
| Search, `ตรงที่สุด` | How well it matches (below). Then buyable first, then newest. |
| `มาใหม่` | First publication, newest first |
| `ราคาต่ำไปสูง` | The price on the card, lowest first. Products without a price come last. |

- Ties always end with newest, then product ID. Nothing about money, membership or visitor behavior changes an order.
- 24 products on a page, with the total and numbered pages. The address holds the whole state, so a link or the back button gives the same list.
- With nothing found, the page says so, keeps the chosen values, and offers `ล้างทั้งหมด`.

### Search

- It looks in the title, tasting notes and brand name, and in the category, tastes, tags, attributes and formats of the published version. It does not look in the description or claims.
- Ignored: capital letters, Thai tone marks, `็`, `์`, punctuation, and repeated letters. Digits stay as they are.
- A term matches by its current Thai label, its English code, or a word from the list in §4.2. If a word is exactly one of those, only that counts. Otherwise, a word of at least 3 characters also matches terms that begin with it.
- Every word must match somewhere in the product. Thai has no spaces, so a word that matches nothing as a whole is split at known words: `กาแฟคั่วอ่อน` means `กาแฟ` and `คั่วอ่อน`.
- Best match first: the title is the whole search, begins with it, contains it, the brand name begins with it, every word matches without the notes, the rest.
- At most 100 characters and 8 words.

### Related products

- On a product page, up to 4 others of the same category that are buyable and share at least one taste or tag.
- Order: same main taste, number of shared tastes, number of shared tags, newest, ID. At most 2 from one brand, including the brand of the page.
- Never the product itself. Without any, the section is absent. It is the same for every visitor.
- Heading `รสใกล้เคียงกัน`. The card names the brand.

### New releases

- The date is the moment when a version of the product first became `published`. For a product that went to review first, it is when it passed. It never changes: not by edits, new versions, taking down, hiding or showing again.
- The page shows discoverable products from the last 90 days, newest first, 24 on a page, each with its date in Thailand, and its price and availability now.
- A product that was hidden in that time appears at its original date once it is shown again.

### Home page and header

- **Header on every page:** `สินค้าทั้งหมด`, `มาใหม่`, and the search box.
- **Home:** the four tastes as large words that lead to the product list, then the 4 newest releases without prices. If there are none, or they cannot be loaded, that row is absent and the page still works. It replaces the placeholder and its platform status.

### Scenarios

```gherkin
Feature: US-027 Discover by taste

  Scenario: US-027-AC01 Start from a taste
    Given discoverable products of several categories
    When a guest presses a taste on the home page
    Then the list has every product with that taste, those with it as main taste first, without signing in

  Scenario: US-027-AC02 Narrow by category and tag
    When the guest chooses a category and two of its tags
    Then the list has products with that taste, that category and either tag

  Scenario: US-027-AC03 Nothing hidden
    Given a product that stops being discoverable for any reason
    Then the next request has it in no list, total, option or count
    And a brand without other products is no option

  Scenario: US-027-AC04 Nothing found
    When no product matches
    Then the page says so and one press clears every choice

Feature: US-028 Search and filter

  Scenario: US-028-AC01 Thai and English
    When a guest searches by title, brand, tasting note, Thai label, English code or listed word,
      also with other tone marks, capital letters or no spaces
    Then matching products are found, the best match first

  Scenario: US-028-AC02 Filters fit the category
    Given tea is chosen
    Then tea filters are offered and coffee ones are not, and a coffee filter in the address is ignored

  Scenario: US-028-AC03 One size must fit
    Given a product with an available size for 500 and a sold out one for 200
    When the guest asks for at most 300 baht
    Then it is not in the list

  Scenario: US-028-AC04 Live values
    When a brand changes a live price or availability
    Then the next request filters, sorts and shows by the new one

  Scenario: US-028-AC05 Orders
    Then each order follows its table, pages repeat or skip nothing while nothing changes,
      and by default, among equally buyable products, every brand's newest comes before any brand's second newest

  Scenario: US-028-AC06 Unusable input
    When a search is too long, a price is not a number or the lowest is above the highest
    Then the visitor is told and no product is shown, and nothing that they typed is logged

Feature: US-056 Related products

  Scenario: US-056-AC01 See alternatives
    Given products of the same category that share a taste or tag
    When a guest opens a product page
    Then up to 4 buyable ones are shown in the given order, at most 2 from one brand, never the product itself

  Scenario: US-056-AC02 Hidden or unrelated
    When a related product stops being discoverable or buyable, or shares neither taste nor tag
    Then it is absent from the next request

  Scenario: US-056-AC03 Not available
    When there are none, or they cannot be loaded
    Then the rest of the product page works as before

Feature: US-057 New releases

  Scenario: US-057-AC01 Newest first
    Then products first published in the last 90 days are shown by that date with their live price and availability

  Scenario: US-057-AC02 The date stays
    When a brand edits, publishes again, or takes down and publishes a product
    Then its date and place do not change

  Scenario: US-057-AC03 After a review
    When the first version of a product passes its review
    Then its date is that moment, and before that it is nowhere

  Scenario: US-057-AC04 Hidden
    When a product stops being discoverable
    Then it is absent, and it returns at its original date
```

## 4. Technical completion: TF-15

| ID | Done when |
| --- | --- |
| TF-15-TC01 | One query decides what is discoverable for lists, totals, counts, related products and new releases, and agrees with the product page route for every condition in §3 |
| TF-15-TC02 | One database function normalizes both stored text and searches. Stored forms follow from the published version by themselves and cannot be out of date. |
| TF-15-TC03 | Every filter and order is one of a fixed list. Visitor input reaches SQL only as parameters. |
| TF-15-TC04 | The search cases in §8 pass for all four categories, in Thai and English |
| TF-15-TC05 | With 10,000 products and 20 readers at the same time, 95% of API requests of each kind take less than 500 ms, without errors |

## 5. Solution design

Names of new types can change during implementation. Routes, columns, error codes and the word list cannot without a spec revision.

### 5.1 Brands that may be shown

| Contract | Implemented by | Answers |
| --- | --- | --- |
| `IDiscoverableBrands` (new, `src/BuildingBlocks/Brands`) | Seller | Every brand that is approved, not hidden, active and has a slug: ID, slug, public name, approved categories, and products that an operator hides |
| `IActivityGate.FindAllowedAsync` (new method) | Operations | Which of the given brands an activity is allowed for, by the rules of `CheckAsync`. Any failure allows none. |

- Seller reuses `Approval.Counts`, `EnforcementAction.IsActive` and `BrandInactivity`, so that it cannot differ from `IVerifiedBrands` and `IRestrictions`.
- The new gate method goes past the pilot limit on purpose: a list needs the answer for every brand, and one query for each does not scale. It uses `StageDecision` and adds no rule, activity or state.
- Neither answer is permission by itself, and nobody keeps one longer than the request.

### 5.2 Catalogue data

One migration in schema `catalogue`:

- **`products.first_published_at`**, nullable. `PublishListing` sets it when the new version is `published`, and `DecideListing` when a version passes, both only while it is null and in the same transaction. Existing products get the earliest `passed_at`, or `submitted_at` of a version that never needed a review.
- **`catalogue.search_form(text)`**, immutable SQL, also used for the visitor's text. Checked on PostgreSQL 17.12 with Thai and English samples, apart from the exception for digits:
  1. `normalize(…, NFKC)`, then `lower`
  2. remove U+0E47 to U+0E4C and U+0E4E
  3. turn each run of spaces and punctuation into one space, and trim
  4. reduce a repeated character to one, except digits
- **`listing_revisions.search_title`** and **`search_notes`**, generated and stored from `title` and `notes` with that function. Changing the function later means creating the columns again.
- **`search_words`**: `category`, `field`, `code`, `word`, with all four as key. The field `category` stands for the category itself. The API can only read it.

Starter words. The category names and everything below are rows in `search_words`, one for each category that has the code.

| Field | Code: words |
| --- | --- |
| category | coffee: กาแฟ, coffee · tea: ชา, tea · matcha: มัทฉะ, มัจฉะ, มัชฉะ, matcha · craft_chocolate: คราฟต์ช็อกโกแลต, คราฟท์ช็อกโกแลต, ช็อกโกแลต, ช็อคโกแลต, โกโก้, คาเคา, chocolate, cacao, cocoa |
| taste | fresh: เปรี้ยว, bright · sweet: หวาน · smooth: นุ่ม, กลมกล่อม, balanced, mild · intense: เข้ม, bold, strong |
| process (coffee) | washed: ล้าง, เปียก, wash · natural: แห้ง, ตากแห้ง, เนเชอรอล · anaerobic: แอนาโรบิก, ไม่ใช้อากาศ |
| roast (coffee) | light: คั่วอ่อน · medium_light: คั่วกลางอ่อน · medium: คั่วกลาง · medium_dark: คั่วกลางเข้ม · dark: คั่วเข้ม |
| format | whole_bean: เมล็ดกาแฟ, beans · ground: กาแฟบด, ผงกาแฟ · loose_leaf: ชาใบ · tea_bag: ชาซอง |
| type | oolong: อูหลง · dark (tea): ผูเออร์, puerh · dark (chocolate): ดาร์ก · milk: นม |
| origin | chiang_rai: chiangrai · uji: อุจิ · nishio: นิชิโอ |
| intended_use | culinary: ทำขนม, เบเกอรี, baking |
| tag | fruity: ฟรุตตี้, fruit · floral: flower · nutty: นัตตี้, nut · chocolate: ช็อคโกแลต |

### 5.3 Catalogue queries

- **`Infrastructure/DiscoverableProducts.cs`** (new) is the only place that decides what is discoverable. It asks `IDiscoverableBrands`, then `FindAllowedAsync`, then selects `published` versions by pairs of brand and category, without hidden products and products whose sizes are all `discontinued`. Share the status, category and hidden conditions with `PublishedProducts`, so that one change affects both.
- Live values come from `revision_offers`, or from `revision_variants` without one, in the same query as the version.
- Filters use `revision_terms` and `revision_variants`. No copy of them, and no query into the attributes JSONB.
- One request reads brands first, then the page, total and counts in one read-only `RepeatableRead` transaction, so that they agree.
- **`Domain/SearchText.cs`** (new), without I/O, gets the normalized search and the normalized labels, codes and listed words, and returns what each word may match. It prefers the longest known run of words, then single words, then splits a word by the rule in §3.
- The price and word on a card come from `CardOffer`. Where SQL repeats its rule for sorting, a test compares both.

### 5.4 API

All under `/api/v1/public`, anonymous, `GET`, never cached. None counts as a view.

| Route | Parameters | Result |
| --- | --- | --- |
| `/products` | `q`, `category`, `taste`, `tag`, `brand` (slug), `origin`, `process`, `roast`, `type`, `processing`, `intendedUse`, `cacaoOrigin`, `format`, `minPrice`, `maxPrice`, `available`, `sort` (`newest`, `price`), `page` | `items`, `total`, `page`, `pageCount`, `filters` |
| `/new-releases` | `page` | `items`, `total`, `page`, `pageCount` |
| `/shops/{slug}/products/{productId}/related` | — | `items` |

- Filters take codes and repeat for several values. A card has product ID, brand ID, slug, brand name, title, category, main taste, cover image ID, availability, lowest price, whether prices differ, and the first publication.
- `filters` is a list of fields, each with its options: value, label, count, and whether it is chosen. Labels are the current ones. Brands are ordered by name, other options by count, then label.
- `search_invalid` (400): more than 100 characters, 8 words or 20 values of one filter, a price that is not a whole number from 0 to 1,000,000, a lowest price above the highest, an unknown `sort`, or a page outside 1 to 500. A page after the last one is empty.
- The related route first checks the page's own product with `PublicProducts.FindAsync`. Otherwise `page_unknown`. It is separate, so that the product page does not wait for it or fail with it, and its existing answer does not change.
- No discoverable brand gives an empty list, not an error.

### 5.5 Storefront app

| Path | Content |
| --- | --- |
| `src/app/layout.tsx` | Menu and search form in the header |
| `src/app/page.tsx` | Tastes and the newest releases. Remove `features/platform-status` with its test. |
| `src/app/products/page.tsx` (new) | Product list |
| `src/app/new-releases/page.tsx` (new) | New releases |
| `src/features/discovery` (new) | Loading, filters, pages, product grid |
| `src/features/product` | Related products |
| `@origin/storefront-view` | Exports its product card, with an optional brand name and date. Both portals stay the same. |

- `products` and `new-releases` are reserved slugs already, and fixed routes win over `[shop]`.
- Everything works without JavaScript: search and filters are `GET` forms with a button, and pages are plain links. Add no client component.
- The header form sends only `q`, so a new search starts without filters. The filter form keeps `q` and starts at page 1. Leave empty values out of links.
- The rules of R1-FS12 §4.4 apply: no cache, `loading.tsx`, Suspense or `next/link`, and `getApi()` for every call. Related products load at the same time as the product.
- On `/products`, `search_invalid` shows a message with the form and no products, with status 200. Any other failure on `/products` and `/new-releases` is thrown, so the page has status 500.

### 5.6 Design

Follow `site/coffees.html` for the list and `site/index.html` for the tastes and header, with the tokens of `@origin/ui` and [DESIGN.md](../../DESIGN.md).

```text
Home                                       Product list, from 60rem
+ Coffee Collective  สินค้าทั้งหมด มาใหม่ [ค้นหา]   + header ------------------------------+
| สดชื่น            | หอมหวาน              |   | สินค้าทั้งหมด   / ผลการค้นหา "…"        |
|      (taste wall) |                     |   | (สดชื่น)(หอมหวาน)(นุ่มนวล)(เข้มข้น)      |
| นุ่มนวล            | เข้มข้น               |   | filters   | 42 รายการ   เรียง [สลับร้าน v]|
+------------------------------------------+   | หมวด      | [plate] [plate] [plate]    |
| มาใหม่                       ดูทั้งหมด     |   | ร้าน       |  title, brand              |
| [plate] [plate] [plate] [plate]          |   | ราคา      |  taste · category, price   |
+ green footer ----------------------------+   | [ดูผล]    | ก่อนหน้า 1 2 3 ถัดไป         |

Below 60rem: the filters are a closed <details> above the results, and it says how many are chosen.
```

- Cards are those of the shop page. The brand name stands below the title. New Releases adds `เผยแพร่ครั้งแรก 12 ธ.ค. 2569`. Cards on the home page have no price.
- Taste colours always come with the word. Filters are real checkboxes and radio buttons in named groups, with counts in the label.
- States: first visit, chosen filters, nothing found, unusable input, one page, many pages, long Thai titles, no cover, sold out, coming soon, API failure.
- Focus, contrast 4.5:1, 390 px width and reduced motion as in DESIGN.md.
- Change DESIGN.md: The Quiet Price Rule allows sorting by price, low to high, on the product list only and never by default. Record the menu, home page and product list as built.

### 5.7 Rollout and rollback

Deploy the migration, API and worker, then the storefront. The columns and table are additions, so earlier code runs with them. Products that earlier code publishes meanwhile have no date: run the same fill-in statement again afterwards. Without a date, a product sorts as the oldest and is not in New Releases. Going back drops nothing that a person entered.

### 5.8 What later slices rely on

- R1-FS14 adds editorial content to the home page, decides indexing of lists and filtered pages, and uses `DiscoverableProducts` through a contract for featured products.
- R1-FS16 uses `first_published_at` for new releases in the feed, and adds favorite buttons to cards.
- TSP-18 measures real sizing and decides on a trigram index. TSP-19 decides a rate limit.

## 6. Security and limits

- Hidden and unknown look the same in results, counts, options and brand addresses.
- What people search for can be personal. It is never stored, counted or logged, and must not appear in traces. Check the API's and the storefront's output, because the search is in the address.
- The search is shown only as text. Titles and metadata of the list pages do not contain it.
- The limits in §5.4 bound the cost of one request. There is still no rate limit, and a list costs more than a product page. Decide one before real visitors (TSP-19).
- Synthetic data only. This slice authorizes no real activity.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Both contracts, migration, `DiscoverableProducts`, card answer, `/new-releases`, API types | §§3 Which products appear, New releases, 5.1 to 5.4; `VerifiedBrands.cs`, `Restrictions.cs`, `ActivityGate.cs`, `PublishedProducts.cs`, `PublishListing.cs`, `DecideListing.cs`, `20261231110622_LiveOffers.cs`, `Listings.cs` | — | TF-15-TC01, TC02; US-057 through the API | I for Catalogue, Seller and Operations, with `Smoke` for the migration; architecture tests; `api:check`, `api:compat` | New releases of all brands are listed by a date that never moves, and nothing hidden is among them |
| C02 | `/products`: search, filters, counts, orders, pages, API types | §§3 Product list, Search, 5.2 to 5.4; C01's `DiscoverableProducts.cs`, `CardOffer.cs`, `ListingContent.cs` (`TermsOf`), `CardOfferTests.cs` | C01 | TF-15-TC03, TC04; US-027, US-028 through the API | U; I for Catalogue; `api:check` | Every rule of the product list holds through the API |
| C03 | Related route, API types | §§3 Related products, 5.4; `PublicProducts.cs`, C01's `DiscoverableProducts.cs` | C01 | US-056-AC01, AC02 through the API | I for Catalogue; `api:check` | Related products follow the order and limits |
| C04 | Header, home, product list, new releases, card in `@origin/storefront-view` | §§3 Home page, 5.5, 5.6; `layout.tsx`, `features/shop`, `Storefront.tsx` (`Product`), `site/coffees.html`, `site/index.html` | C02 | US-027, US-028, US-057 | Existing Vitest, lint, format, types and build of all three apps; M1 to M3 | A guest gets from a taste, a word or new releases to a product, also without JavaScript |
| C05 | Related products on the product page; speed check; README, `docs/core-rules.md`, `DESIGN.md`; final check | §§5.5, 5.6, 8; `ProductPage.tsx`, `load-product.ts` | C03, C04 | US-056; TF-15-TC05; recheck all | M1 to M6; `node tools/verify.mjs` | Every criterion passes together |

C02 and C03 can run in either order. If M5 misses its target, C05 may add ordinary indexes in a migration without a spec revision. Anything else goes back to the project developer.

In C05, `docs/core-rules.md` gets: ask `DiscoverableProducts` for anything that lists products of several brands, `first_published_at` never changes, search words change only by migration, and searches are never stored or logged.

## 8. Verification

The project developer confirmed two test seams on 2027-01-01:

| Seam | Catches | Misses |
| --- | --- | --- |
| I: HTTP API with PostgreSQL, `tests/WebApi.IntegrationTests/Catalogue` | Hidden products in results, counts and related products, wrong matches, filters, orders and dates | Pages and load |
| U: domain rules and validators, `tests/Modules.UnitTests/Catalogue` | Splitting and matching of words, limits of input | Everything that needs the database |

| Criteria | Check |
| --- | --- |
| TF-15-TC01, US-027-AC03, US-057-AC04 | I: end one condition at a time (activity for all and for one brand, approval, category, brand hidden, product hidden, inactive, in review, taken down, all sizes discontinued). Each time, compare the list, total, options and new releases with the product page route. |
| TF-15-TC02, TC04, US-028-AC01 | I: a fixed set of products in all four categories. Each search names the products expected first and those that must be absent: exact title, part of a title, brand, note, label, code, listed word, other tone marks, capital letters, no spaces, two words, `100%`, nothing found. U for splitting. |
| US-027-AC01, AC02, US-028-AC02 to AC05 | I: filters alone and together, counts, one size that must fit, a live change, each order with ties, two pages |
| TF-15-TC03, US-028-AC06 | U for the limits, I for the error code |
| US-056-AC01, AC02 | I |
| US-057-AC01 to AC03 | I, with dates moved by SQL |

Write the happy path and the one or two cases that can really happen for each, not every combination. No new tests of pages are planned.

By hand against AppHost with synthetic data and a production build of the storefront. Report each result with its steps in the session or PR.

| Check | Steps and expected result |
| --- | --- |
| M1 Pages | Every state in §5.6 at 390 px and desktop, by keyboard, and without JavaScript. Compare with the demo. |
| M2 Journey | Taste on the home page → category → tag → price → product → related product → back. The address restores each list. |
| M3 Hide | Open each list twice. Hide a product, then its brand. The very next request of home, list, new releases and related has neither. Undo it, and they return at the same place. |
| M4 Failure | Stop the API: lists answer 500 without facts, and the home page shows the tastes. Let only the related route fail: the product page works. |
| M5 Speed | TF-15-TC05 with a throwaway script outside the checkout and a database of its own (`--Postgres:KeepData=false`): about 10,000 products of 50 brands with 3 sizes each. 20 readers, at least 100 requests each for search, filters, default list, new releases and related. Report the machine, 95th percentiles, errors and the query plan of the slowest. Never drop a failed request. |
| M6 Privacy | Search for a made-up word, then look for it in the console output and traces of the API and the storefront. It is nowhere. Lists answer `no-store` and `noindex`. |

## 9. Decisions, approvals and risks

Decided by the project developer on 2027-01-01:

1. The list can sort by price, low to high only and never by default. This changes The Quiet Price Rule in DESIGN.md.
2. The home page shows the four tastes and the newest releases, without prices.
3. Related products come from all brands, at most 2 from one.
4. New Releases goes back 90 days.
5. Search words are a fixed list, changed by migration.
6. Without a search, brands take turns, and what cannot be bought now comes last.
7. New automated tests at the public API and the domain rules.
8. Speed is measured once on the real API with 10,000 products.

The project developer approved the draft on 2027-01-01: the business rules in §3 with the Founder's agreement, and the design, the search words in §5.2, the new gate method, chunks C01 to C05 and the verification as technical owner. This covers synthetic data only.

Risks:

- No automated test covers the pages. M1 to M4 show one state of the code. Repeat M3 after changing public routes, `next.config.ts` or the Next.js version.
- Terms that operators add later match by label and code only. Common words that people use for them find nothing until a migration adds them.
- Removing tone marks and repeated letters makes some different words equal, and splitting Thai at known words can guess wrong. Exact titles still come first.
- Brands see competitors on their own product pages.
- A brand can publish a product again as a new one to get a new date. Operators can hide it.
- Prices are for a pack, not by weight, so sorting by price favors small packs.
- M5 measures one computer, not AWS. TSP-18 stays open.
- BRD-VAL-03, BRD-VAL-06, TVAL-05, TVAL-07 and TVAL-21 stay open for real data. BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
