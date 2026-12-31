---
revision: 2
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS06
stories:
  "15":
    story_revision: 1
    depends_on: ["4"]
    dependency_revisions: {"4": 4}
  "16":
    story_revision: 1
    depends_on: ["94", "11", "15"]
    dependency_revisions: {"94": 1, "11": 4, "15": 2}
  "17":
    story_revision: 1
    depends_on: ["16"]
    dependency_revisions: {"16": 2}
  "18":
    story_revision: 1
    depends_on: ["16"]
    dependency_revisions: {"16": 2}
  "19":
    story_revision: 1
    depends_on: ["16"]
    dependency_revisions: {"16": 2}
---

# R1-FS06 — Multi-category product catalogue

## 1. Outcome and authority

An operator maintains the terms a verified brand can use to describe products. An owner or authorized staff member prepares a private draft and sees what remains incomplete. Rounds 1–3 on 2026-12-29 confirmed the dictionary, governance, architecture and L0 synthetic scope. On 2026-12-29 the Founder confirmed the remaining draft rules and the project developer approved all four test seams, C01–C07 and publication of revision 1 in Round 4. Revision 2 adds the draft text limits and settles the attribute index in §4.2, as the project developer confirmed on 2026-12-30.

Use the R1 plan 2.1 §§3–4 and detailed BRD 1.3 FEAT-03/04, BR-R1-11/12 and TDD 1.3 §§4.2–4.4 over older references in Architecture 0.6 for this slice. Follow docs/core-rules.md, especially PD-22, TDD-PD01/03, AP-D08 and SR-PD03/04. This settles local design only. Formal sign-off and real activation remain separate.

GitHub avalist/origin #113 groups #15–19, all source revision 1. See docs/plans/release-1.md. Before C01 verify #4 operator MFA and #11 approved brand scope on main against slice-r1-fs02.md r4 and slice-r1-fs05.md r2. The developer accepted issue-94.md r1 E01–E05 in session on 2026-12-29 after Founder confirmation. PostgreSQL 17.12 with normalized aliases passed 60/60 cases and 20/20 top-five expectations. Search, filter, facet and related p95 were 30.46, 75.37, 29.90 and 88.84 ms at 20 readers. Literal matching missed eight top-five cases. Preserve display text and stable typed facts. Discovery owns alias policy and indexed projections, TSP-18 owns sizing and any trigram index.

Exclude submission, approval, freshness, public slugs, search, CMS, storefront, stock, purchases and live updates. Future review snapshots all content, claims, images, rights, terms and variant structure immutably. Only price and availability can later change under #63 against an acknowledged revision and stable variant. No draft can supply public content. BRD-VAL-02/03/05 and TVAL-21 remain open for real listings. Require legal classification, valid food, claims and rights evidence, expiry rules, malware scanning and explicit stage authority before real use. Unknown classifications block release.

## 2. Dictionary and completion

Use Seller's category codes without a project reference. Thai labels are primary. Keep stable codes separate from labels. Seed the following scoped terms. The origins are starter values from #94. Operators can extend lists within the fixed schema.

| Category | Required product attributes and initial choices | Variant choices | Optional tags |
| --- | --- | --- | --- |
| coffee | Origin เชียงราย or น่าน, process washed/natural/honey/anaerobic, roast light/medium light/medium/medium dark/dark | Whole bean or ground. Ground requires fine/medium/coarse grind, beans forbid grind | Fruity, floral, nutty, chocolate, caramel, spicy |
| tea | Origin เชียงราย or น่าน, type green/black/white/oolong/yellow/dark, processing steamed/pan-fired/roasted/oxidized/fermented | Loose leaf or tea bag | Floral, fruity, vegetal, honey, toasted, earthy |
| matcha | Origin Uji or Nishio, intended use whisking/latte/culinary. No grade field | Powder | Umami, grassy, creamy, nutty, sweet, bitter |
| craft_chocolate | Cacao origin จันทบุรี or ชุมพร, integer cacao percentage 1–100, type dark/milk/white | Bar, pieces or powder | Fruity, nutty, caramel, floral, earthy, spicy |

Each listed attribute is single-valued. Each format declares whether grind is required within the fixed coffee rules. Keep category codes and four taste group identities fixed. Allow label corrections, additions to extensible lists and retirement, with no physical removal, code reuse or change of meaning. Retain label history. Retired terms stay visible on affected drafts with a replacement warning. Allow unchanged references during unrelated edits, disallow new selection and block completion until replaced.

Save with a nonblank title and one approved category. Keep category fixed after creation to avoid discarding incompatible data. A complete draft also needs description, required attributes, at least one image with rights and a cover, one or more tastes with a primary and at least one valid variant. Claims, tags and notes are optional plain text. Missing sections can wait. Reject invalid supplied values and incomplete individual variant rows. Return missing requirements, never a legal clearance or approval.

## 3. Acceptance by story

~~~gherkin
Feature: US-015 Operator taxonomy (BRD-PD01/06, SR-PV07)
  Scenario: US-015-AC01 Maintain terms
    Given an operator with taxonomy.manage
    When they add, correct a label and retire a category term
    Then each change is audited and the retired term leaves selectable options while prior references stay readable
  Scenario: US-015-AC02 Protect the schema
    When an operator reuses a code or changes a term's category or meaning in place
    Then the change fails without rewriting references
  Scenario: US-015-AC03 Restrict management
    When a brand session or an operator without permission requests management
    Then no management data or mutation is available

Feature: US-016 Private draft (BRD-PD01/02/06/07, SR-PD01)
  Scenario: US-016-AC01 Resume work
    Given a verified owner or staff member with products.manage
    When they save a title and approved category then reopen and add description, attributes and claims
    Then the private draft retains the edits and lists missing sections without modifying any reviewed version
  Scenario: US-016-AC02 Enforce ownership and scope
    When another brand requests a draft or its image
    Then the result matches an unknown ID
    And loss of rights, approval, category scope or activity authorization prevents further access
  Scenario: US-016-AC03 Protect saved work
    When a save uses a stale version, unknown key, invalid type or incompatible term
    Then the editor receives a conflict or field error and saved data is unchanged
  Scenario: US-016-AC04 Manage images
    When an authorized editor confirms rights, uploads images, reorders them, selects a cover and removes an image
    Then the saved order and remaining cover are consistent and removed bytes are inaccessible immediately
  Scenario: US-016-AC05 Refuse unsafe uploads
    When rights are missing, bytes are invalid, a limit is exceeded or storage fails
    Then no usable attachment is added and any orphan is scheduled for cleanup

Feature: US-017 Variant structure (BRD-D09, BR-R1-12)
  Scenario: US-017-AC01 Maintain variants
    When an authorized editor adds two distinct packs and edits a price
    Then positive whole grams and exact THB prices round-trip with stable variant IDs
  Scenario: US-017-AC02 Reject invalid variants
    When weight or price is nonpositive, precision exceeds two decimals, grind is incompatible or a combination repeats
    Then the entire save fails without changing the existing variants

Feature: US-018 Taste (BRD-PD03/06)
  Scenario: US-018-AC01 Describe taste
    When an editor selects several of สดชื่น, หอมหวาน, นุ่มนวล and เข้มข้น with one selected primary, category tags and notes
    Then the profile persists and notes create no terms
  Scenario: US-018-AC02 Reject invalid classification
    When a nonempty selection lacks exactly one selected primary or uses an incompatible tag
    Then the save fails without changing the profile

Feature: US-019 Initial availability (BRD-D14, BR-R1-03/06)
  Scenario: US-019-AC01 Derive status
    When variants change
    Then the first present status wins in order Available, Coming Soon, Sold Out, Discontinued
    And no variants means incomplete with no status
  Scenario: US-019-AC02 Keep states separate
    When an editor submits an unknown status or a stock quantity
    Then the save fails and no review, publication, freshness or enforcement state changes
~~~

Apply US-016-AC02/03 to all #17–19 operations. No separate mutable product status.

## 4. Design

### 4.1 Boundaries and access

Create src/Modules/Catalogue with CatalogueModule, Domain, Features and Infrastructure/CatalogueDbContext following SellerModule and IModule. Wire the solution, WebApi, MigrationService, BackgroundJobs, test host, DatabaseFixture and architecture checks as applicable. Only MigrationService migrates. Use existing packages. L0 only, Development and isolated test hosts with synthetic data. Disable these routes elsewhere. No public endpoint. Use existing session, MFA, origin, CSRF, recovery hold and rate controls. Extend Permissions.All with taxonomy.manage. RequireBrandRight(BrandRights.ProductsManage), IBrandContext and current IVerifiedBrands.FindAsync govern every brand operation including image reads. Filter lists to current scope. Use brand-scoped IActivityGate with Activity.BrandOnboarding for private onboarding drafts, never PublicPublishing. Check again before attachment after upload. No extension of real onboarding authority.

### 4.2 API and persistence

Under /api/v1 add these routes. Dispatch validated commands and queries via ISender. Return server-calculated actions, active choices, missing fields and current versions. Keep failures RFC 9457 with code and traceId, no submitted values. Use 400 for field errors, 401/403 for session or scope, 404 for absent or foreign resources, 409 for stale writes or duplicate keys and 503 for unavailable storage. Reload after ambiguous writes before retry. Disable automatic mutation retries.

- /admin/taxonomy GET by category and field including retired terms, POST with category, field, stable code and Thai label. PUT /{termId} with expected version, label and retired flag. Validate fixed schema and format compatibility. Serialize conflicting edits, append history and audit in the transaction.
- /brand/products GET scoped summaries ordered by update time then ID with bounded paging, POST title and category returning 201 and draft ID. GET /options for allowed categories and active terms. GET /{id} returns the draft. PUT /{id} replaces editable fields with expected version, title, description, claims, typed attributes, taste IDs, primary, tags, notes, variants and ordered attached image IDs with cover. Require all existing sections on replacement. Preserve unedited data in the editor. Existing variant IDs must belong to this draft, new rows omit ID, explicit removal through omission after editor confirmation. Never accept owner, approval, computed status or storage keys.
- POST /brand/products/{id}/images multipart file, rights confirmation and expected version. GET and DELETE /{id}/images/{imageId} relative to /brand/products, DELETE with expected version. All mutations return updated version. First image becomes cover, removing cover selects first remaining. Require exact permutation on reorder.

Use catalogue schema with term uniqueness by category/field/code and brand-leading composite keys on products, drafts, variants, taste/tag joins and images. Index scoped list order and term usage in the taste, tag and variant tables. Do not index the attributes JSONB until a query needs it. Start with one mutable draft per product. Keep title, description, claims and notes relational, with at most 200, 5,000, 2,000 and 1,000 characters. The validators, columns and portal enforce the same limits. Use closed, versioned v1 .NET JSONB contracts for category attributes with server-selected discriminator, known term IDs and strict types. Preserve readers for older versions. Changed meanings require explicit mapping or exclusion. No arbitrary JSON queries. Store positive integer satang and grams with checked conversion and no rounding. Enforce unique weight, format and nullable grind per draft including null equality. Validate references against current terms under transaction locks. Advance a single draft version on every mutation, including media. Commit related rows, audit and outbox atomically. Log IDs and outcomes only. Additive migration seeds terms once. No backfill. Roll back by disabling routes and reverting hosts while retaining data and pending cleanup.

### 4.3 Private media

Use a dedicated private bucket and separately bound IPrivateFileStore using existing S3 infrastructure. Fail closed if missing or shared with evidence. Provision local AppHost resources only. No public delivery before TF-21. Never return keys or signed URLs. Follow Seller UploadEvidence and EvidenceRemovedHandler for reservation, cleanup and retries. Validate nonempty JPEG/PNG bytes and declared type, maximum 10 MB per image, ten per draft including concurrent reservations. Record rights actor and time. Commit pending metadata before upload, use random keys, revalidate scope, version and capacity before activation. Expire abandoned reservations and delete failed, stale and removed objects through durable idempotent worker cleanup, including delayed writes. Serve active bytes only via authorized API with private no-store and nosniff. No submitted file names in telemetry.

### 4.4 Thai-first portals

Under src/Frontend/apps add system-admin/src/features/taxonomy and roaster-portal/src/features/products. Wire app routes and navigation using server actions. Follow DESIGN.md, @origin/ui, TanStack Query, @origin/api-client and existing Verification.test.tsx patterns.

~~~
Admin    Category / field → active and retired terms → add, rename or retire
Brand    Products → title, category, availability, missing sections → open
Editor   Title and category                         Save draft
         Details and claims | Variants | Taste | Images
         Missing requirements linked to fields
~~~

Stack on mobile. Label controls, support keyboard ordering, focus the first invalid field and announce errors and save status. Show loading, empty, retry and access-loss states. Clear scoped caches on access change. Preserve unsaved inputs on conflict, offer reload with confirmation. Save pending edits before media operations. No submit or publish controls.

## 5. Ordered implementation chunk plan

Paths below are relative to §4 roots. Read the named sections and examples first. Each chunk also follows §6.

| ID | Scope and paths | Read first | Requires | Acceptance | Focused checks and done |
| --- | --- | --- | --- | --- | --- |
| C01 | CatalogueModule, taxonomy schema, seed, permission and management API | §§2,4.1–2, SellerModule, Permissions, DatabaseFixture | §1 pins | US-015-AC01–03 | U, I, Smoke, API. Fresh database exposes controlled terms and audited retirement |
| C02 | Product and draft schema, choices, scoped list, create, read and edit Features | §§2,4.1–2, BrandAccess, IVerifiedBrands, Seller ReviewTests | C01 | US-016-AC01–03 | U, I, Smoke, API. All four categories round-trip with isolation and conflict protection |
| C03 | Domain and Features for variants, price and derived availability, migration | §§2–4.2, C02 draft save | C02 | US-017-AC01–02, US-019-AC01–02 | U, I, Smoke, API. Mixed variants persist atomically and status follows edits |
| C04 | Taste selection, tags, notes and joins | §§2–4.2, C01 terms and C02 draft save | C02 | US-018-AC01–02 | U, I, Smoke, API. Round-trip all four categories without changing variants |
| C05 | Image lifecycle, storage configuration, AppHost and worker | §§4.1–3, UploadEvidence, EvidenceRemovedHandler, PrivateFileExtensions | C02 | US-016-AC02–05 | I, Smoke, Crash, API. Isolated storage, race, failed upload and cleanup verified |
| C06 | Admin taxonomy feature, navigation and app tests | §4.4, system-admin Verification.test.tsx and fake-api.ts | C01 | US-015-AC01–03 | P. Operator manages terms and handles conflicts in Thai |
| C07 | Brand list and editor, app tests and integrated journey | §§2–4, roaster-portal Verification.test.tsx, fake-api.ts | C03–C06 | US-015–019 all | P and full gate. Retire a term, correct a draft, reopen with images and confirm foreign access denied |

## 6. Verification and approved seams

- U — Domain rules and request validators via tests/Modules.UnitTests. Covers dictionary, money, combinations, taste and availability. Excludes persistence.
- I — HTTP through tests/WebApi.IntegrationTests/Catalogue with PostgreSQL and isolated storage. Covers access, validation, tenant keys, audit, conflicts and media. Worker effects and restart cover cleanup durability. Excludes browser rendering and production S3.
- P — Whole portal App with fake-api.ts. Covers navigation, accessible interactions, errors and conflict recovery. Excludes actual server authorization.
- Integrated browser journey through local Aspire with synthetic identities. Covers real wiring across portals and API. Excludes production load and real uploads.

Use README focused commands. During iteration filter integration namespace '*Catalogue*'. At every chunk end run integration excluding Smoke and Crash, restoring Smoke for migration/AppHost changes and Crash for transaction, worker, lease or outbox changes. Use --Postgres:KeepData=false in test AppHost. Run npm run api:update after API changes, commit snapshot/types, run api:check and api:compat against main. For P run frontend lint, format:check, typecheck, test and build. Finish C07 with browser checks and node tools/verify.mjs. Report results in session. No implementation until separate instruction.
