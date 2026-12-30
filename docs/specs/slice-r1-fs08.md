---
revision: 2
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS08
stories:
  "74":
    kind: technical
    story_revision: 1
    depends_on: ["71", "73", "90"]
    dependency_revisions: {"71": 2, "73": 4, "90": 1}
  "21":
    story_revision: 1
    depends_on: ["74", "11"]
    dependency_revisions: {"74": 2, "11": 2}
  "22":
    story_revision: 1
    depends_on: ["21"]
    dependency_revisions: {"21": 2}
---

# R1-FS08 — Storefront CMS editing

## 1. Objective, scope and non-goals

A brand chooses a ready-made template and fills in its pictures and words in a private storefront draft, and sees the page while editing. Someone without IT skills must be able to do this alone. Payload holds the content behind our API. An exact version can be requested for publishing and acknowledged by the worker. Nothing is shown in public.

| Item | Included outcome |
| --- | --- |
| TF-11 (#74) | Payload runs behind a closed gate, every save records an exact version, and the worker acknowledges only the version that was requested |
| US-021 (#21) | An owner or authorized staff member chooses a template, palette, logo and banner and sees the result while editing |
| US-022 (#22) | The same people fill in, hide and show six predefined parts with references to their own images, products and channels |

Revision 1 (chunks C01 to C08) is delivered. Its editor let the brand arrange blocks. Revision 2 replaces that editor and adds chunks C09 to C12. Git history holds revision 1.

Not included:

- A publish button, public pages, slugs and metadata (US-023 in R1-FS12).
- Public eligibility, suspension, moderation and public media delivery (R1-FS09).
- Payload's admin screens, the operator sign-in bridge and editorial content (R1-FS14).
- Prices on product cards (R1-FS10), version history or restore for brands, autosave and scheduled publishing.
- Free links, rich text, custom colours and custom code.
- New block types, a visual style per template, cropping, and editing the brand name, address or contact details, which stay in brand verification.
- AWS, private networking and secret storage (TF-18).
- New automated worker tests. See §8.

Everything is L0: Development and test hosts, synthetic data. The routes stay absent elsewhere.

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TF-11 | TDD 1.3 §§4.3, 5.2, 7.1; SR-TD02; TDD-PD02; accepted result of [TSP-02](issue-90.md) §6; comment on #74 for trace correlation |
| US-021 | BRD 1.3 §6 FEAT-02; BRD-D08; R1 plan 2.1 §4 |
| US-022 | FEAT-02; BRD-D08; TDD §5.2; R1 plan 2.1 §4 |

GitHub `avalist/origin` #115 is the parent of #21, #22 and #74. It matched the registry on 2026-12-30. All sources are at revision 1. Revision 2 was approved without a change to GitHub: #22 still says "adds/reorders", and it and the R1 plan disagree with this spec until someone with publication authority updates them.

External prerequisites are #71 and #11 (R1-FS05 revision 2), #73 (R1-FS03 revision 4) and #90 (revision 1). The first three are closed and on `main`. The project developer accepted the #90 result on 2026-12-30, and `issue-90.md` records it. Its GitHub issue is still open.

This slice also uses listing approvals from R1-FS07 revision 1, which are on `main`. That is a code dependency and not a registry prerequisite.

Internal order: TF-11 → US-021 → US-022.

## 3. Business rules and acceptance

### Access

- The owner and staff with `storefront.manage` can read, edit, preview and request publishing.
- Every route needs a brand with a valid approval, and `brand_onboarding` allowed for it. Requesting publishing needs `public_publishing` instead.
- A brand has one storefront. Before the first save it has the default palette and no blocks.

### Theme

| Code | Name | Surface | Floor | Text | Secondary text |
| --- | --- | --- | --- | --- | --- |
| `cream` (default) | ครีม | `#f5ede1` | `#e8dbc8` | `#2c1c14` | `#69543f` |
| `stone` | หิน | `#e9e8e4` | `#d9d8d2` | `#2a2a27` | `#55544e` |
| `indigo` | คราม | `#e0e6ef` | `#cdd6e4` | `#22304a` | `#47566f` |
| `straw` | ฟาง | `#f3e8c2` | `#e6d79f` | `#3b2f0c` | `#665520` |
| `forest` | ป่า | `#21402f` | `#2c5240` | `#fffdf9` | `#d3dac9` |

- Every text colour has a contrast of at least 5:1 on its surface and floor. Codes are permanent. Values can be tuned if contrast stays at 4.5:1 or more.
- A theme colours surfaces only. Buttons keep system colours, and are cream on `forest`. Product cards keep their taste colours.
- Logo and banner are optional. The page header shows them with the brand's approved public name, which cannot be edited here.

### Blocks

A block is what the editor shows as a part. Content without a template holds at most 12 blocks, with at most one `hero` and one `contact`. With a template, each type appears at most once. The table says what a complete block holds.

| Type | Content |
| --- | --- |
| `hero` | Heading, required, 80 characters. Text, optional, 300. |
| `story` | Heading, required, 80. Text, required, 3,000. One optional image with alternative text. |
| `gallery` | Heading, optional, 80. 2 to 8 different images, each with alternative text. |
| `products` | Heading, optional, 80. 1 to 12 different products. |
| `announcement` | Text, required, 200. |
| `contact` | Heading, optional, 80. 1 to 8 of the brand's verified channels. |

- Alternative text is required with an image and has at most 150 characters.
- Text is plain. Line breaks are allowed only in the text of `hero`, `story` and `announcement`. Text that contains an HTML tag or a control character is refused. No field holds an address or link.
- Unknown block types, unknown fields and wrong types are refused, never dropped.
- A product can be added only while one of its listing approvals counts. A channel can be added only while it is verified.
- A product or channel that stops qualifying stays in the draft and can be saved again there. The preview leaves it out and says so. It must be removed, qualify again or be in a hidden part before publishing can be requested.

### Templates and parts

| Code | Name | Order after the shop's name | Hidden at first |
| --- | --- | --- | --- |
| `products` | เน้นสินค้า | announcement, hero, products, story, gallery, contact | announcement, gallery |
| `story` | เน้นเรื่องราว | announcement, hero, story, products, gallery, contact | announcement, gallery |
| `gallery` | เน้นภาพ | announcement, hero, gallery, products, story, contact | announcement, story |

- Template codes are permanent. A template sets the order and what is hidden at first, nothing else.
- Each part exists at most once. Logo, banner, greeting (`hero`) and palette are always shown. The other five can be hidden.
- A first visit starts with the choice of a template. The system fills in the greeting `ยินดีต้อนรับสู่{brand name}`, or `ยินดีต้อนรับ` when that is over 80 characters. It also selects the first 12 approved products and the first 8 verified channels. Nothing is stored before the first save.
- Changing the template keeps all content. A part that is complete and shown stays shown.
- Products and channels are chosen with checkboxes. Existing choices keep their order and new ones go last. Later approvals are not added by themselves. The part says how many of the available ones are shown.
- Products, gallery and contact have no heading field. The page uses `สินค้าของเรา`, `บรรยากาศของร้าน` and `ช่องทางของร้าน`.

### Unfinished and hidden parts

- A draft can be saved with parts that are hidden or unfinished, and gets back exactly what was typed.
- A part is **complete** when it meets the required texts and minimum counts under "Blocks", including alternative text for each image.
- Customers never see a hidden or unfinished part. The editor names what is missing in one short sentence.
- Publishing can be requested when every shown part is complete, at least one is shown, and every reference in a shown part is valid. A hidden part does not stop publishing.
- Too long text, markup, unknown fields, and foreign or unknown references are still refused on save, also in hidden parts.

### Pictures

- A picture is added where it is used: choose a file, confirm the right to use it, and it is in place. The confirmation is one button per file and is stored as before.
- Earlier pictures can be reused. One that the draft does not use can be deleted there, after a question. This is needed because the library holds at most 30.
- The logo and banner need no alternative text. Story and gallery images do, asked as `ในภาพมีอะไร`.

### Drafts from before templates

They stay readable. Opening one shows the choice of template, which takes the first block of each type. If something would be left out, the page says how many blocks before the choice is made. The stored draft changes only on save, and earlier versions are never changed. Only synthetic drafts exist.

### Images

- A brand has a library of at most 30 JPEG or PNG images. Each needs a rights confirmation, stored with its person and time. The existing size and type checks apply.
- An image in the current draft cannot be removed. The brand saves a draft without it first.
- Removing an image that a requested or acknowledged version uses takes it out of the library and keeps its bytes. Otherwise the bytes are deleted.
- The bytes behind an image ID never change.

### Saving and publishing

- Saving replaces the whole draft and records a new version. A save based on an older version is refused, and the typed content stays on the page.
- Publishing can be requested only for the current version, when at least one part is shown, every shown part is complete and every reference in it is valid.
- A newer request replaces one that is still waiting. Until the newer one is acknowledged, the earlier acknowledged version stays current.
- An acknowledged version is a candidate. Showing it needs every current check in R1-FS09.
- When a suspension or other restriction ends, the last acknowledged version returns by itself if every check passes. A restriction therefore never clears the acknowledged version.

### Scenarios

```gherkin
Feature: US-021 Storefront theme

  Scenario: US-021-AC01 Choose a theme
    Given an approved brand and an editor with storefront.manage
    When they save a palette, a logo and a banner from the brand's library
    Then the draft holds exactly those choices and the save is audited

  Scenario: US-021-AC02 See the page while editing
    Given an open editor
    When the editor changes a text, picture, palette or part
    Then the page beside the form shows it before saving, at desktop or phone width

  Scenario: US-021-AC03 Only allowed choices
    When a save names an unknown palette, a colour value, markup, or an extra field
    Then it is refused and the draft is unchanged

  Scenario: US-021-AC04 Only the brand's own images
    When a save uses another brand's image, an unknown one or a removed one
    Then all get the same refusal and the draft is unchanged

  Scenario: US-021-AC05 Only the right people
    When another brand, staff without storefront.manage, or a brand without approval or stage approval opens, saves or previews
    Then access is refused

  Scenario: US-021-AC06 Access ends
    Given an open preview
    When the person signs out, leaves the team or loses the right
    Then the next request returns nothing, and no response was stored

  Scenario: US-021-AC07 Images
    When an editor uploads without a rights confirmation, sends another file type, exceeds 30 images, or removes one that the draft uses
    Then it is refused and the library is unchanged

  Scenario: US-021-AC08 Choose a template
    Given an approved brand without a saved storefront
    When its owner opens the storefront page and chooses a template
    Then the parts appear in the order of that template
    And the brand name, approved products and verified channels are already filled in

  Scenario: US-021-AC09 Change the template
    Given a draft with text and pictures
    When the owner chooses another template and saves
    Then the order changes and all content is kept

  Scenario: US-021-AC10 Add a picture in place
    When the owner chooses a file for the logo and confirms the right to use it
    Then it is the logo, without a visit to another part of the page
    And without the confirmation nothing is uploaded

Feature: US-022 Storefront blocks

  Scenario: US-022-AC01 Fill in and hide parts
    When an editor fills in, hides and shows parts and saves
    Then the draft holds them, and hidden parts keep their content

  Scenario: US-022-AC02 Invalid content
    When a save has text that is too long, markup, an unknown field or a repeated part
    Then it is refused, the field is named, and the draft is unchanged

  Scenario: US-022-AC03 Foreign references
    When a block refers to another brand's image, product or channel
    Then it gets the same answer as an unknown one and nothing is saved

  Scenario: US-022-AC04 A product stops qualifying
    Given a draft with an approved product
    When the approval ends
    Then the page leaves the product out, the editor says so, and the draft keeps it
    And publishing cannot be requested while that part is shown

  Scenario: US-022-AC05 Two editors
    Given two editors with the same version open
    When both save
    Then the first is saved, and the second is refused and keeps what they typed

  Scenario: US-022-AC06 The draft stays private
    When a draft is saved, or a version is requested or acknowledged
    Then no public route shows it

  Scenario: US-022-AC07 Save unfinished work
    Given a story with an image but no alternative text
    When the owner saves
    Then the save succeeds and the editor says what is missing
    And customers would not see the story

  Scenario: US-022-AC08 Request publishing
    When publishing is requested while a shown part is unfinished
    Then it is refused, and accepted once that part is hidden or complete

  Scenario: US-022-AC09 Undo
    When the owner undoes a change that is not saved yet
    Then the form and the page return to the state before it
```

## 4. Technical completion criteria for TF-11

| ID | Observable result |
| --- | --- |
| TF-11-TC01 | **Closed surface.** Without a key or with a wrong one, every Payload route refuses. With the key, only the operations in §5.2 work. No admin page, GraphQL or sign-in route exists. The known 308 redirect for a double slash returns no data. |
| TF-11-TC02 | **Brand guard.** Payload refuses a keyed call without a brand, and one for a document or version of another brand. |
| TF-11-TC03 | **Limited login.** The running CMS cannot change its schema. Migrations run first, as a separate step with their own login. |
| TF-11-TC04 | **Exact version.** A recorded version returns the same content and hash after later saves and a CMS restart. |
| TF-11-TC05 | **One save, one version.** Two saves at once, a repeated save and a lost response never lose or duplicate a recorded version. A save ID reused with other content is refused. |
| TF-11-TC06 | **Conditional acknowledgement.** Only the current request is acknowledged, after the worker reads that version and checks its brand and hash. A late, repeated, superseded or mismatched one changes nothing, and an earlier acknowledged version stays. |
| TF-11-TC07 | **Reconciliation.** A request that is not acknowledged within two hours ends as failed. Content whose brand or hash does not match is never returned. |
| TF-11-TC08 | **CMS down.** Reading, previewing and saving answer `cms_unavailable`, nothing is half saved, and the rest of the API and the worker keep running. |
| TF-11-TC09 | **Trace and redaction.** One trace ID links the API request to the CMS log line. Content, keys, submitted values and database messages appear in no log. |
| TF-11-TC10 | **Key rotation.** The CMS accepts a current and a next key, so a key can be replaced without downtime. |
| TF-11-TC11 | **Earlier versions.** A version saved before revision 2 returns the same content and hash after the CMS migration. |
| TF-11-TC12 | **New fields.** A version with a template, hidden parts and unfinished parts returns the same content and hash. |

## 5. Solution design

Names of new types and files can change during implementation. Routes, tables, codes, events, the content contract and settings cannot without a spec revision.

### 5.1 Parts

| Part | Place | Responsibility |
| --- | --- | --- |
| Content module | `src/Modules/Content` (new), schema `content` | Access, validation, versions, images, publication requests |
| CMS | `src/Frontend/apps/cms` (new workspace `@origin/cms`) | Payload 3.97.0 on Next.js 16.5.3, REST only |
| Storefront view | `src/Frontend/packages/storefront-view` (new) | Renders a resolved storefront. Used by the preview now and by R1-FS12 later. |
| Brand portal | `apps/roaster-portal/src/features/storefront` (new) | Editor, library and preview |

Add the module to both module lists, `Origin.slnx`, `DatabaseFixture.Modules` and the worker.

### 5.2 CMS

Packages: `payload`, `@payloadcms/db-postgres` and `@payloadcms/next` at 3.97.0, all MIT, and `graphql` 16.x, because Payload does not accept 17. C01 pins every version exactly.

- One collection, `storefront-contents`: `brandId` (unique), `saveId`, `schemaVersion`, `theme` and `blocks`. Set `blocksAsJSON`, UUID IDs, `push: false`, `telemetry: false`, `maxPerDoc: 0` and drafts without autosave or scheduled publishing. Every save is sent as a draft, and nothing is ever published in Payload.
- Declare the sign-in collection explicitly, with only the service-key strategy, as in `issue-90.md` §4.2. Never use Payload's in-process API for brand content.
- No admin or GraphQL route files. One route file runs the gate and then calls Payload. The gate checks the key in constant time, requires the brand header, and allows only these operations with the query options they need:

| Operation | Use |
| --- | --- |
| Find the document of the named brand | Recover a first save whose answer was lost |
| Create a document | First save |
| Update a document as a draft | Later saves |
| Find versions of a document by save ID | Get the version ID, and detect a repeat |
| Read one version by ID | Every read |

- Headers are `X-Cms-Key` and `X-Cms-Brand`. References are plain IDs, never Payload relationships.
- Payload applies the same block rules as .NET. Either one may refuse. .NET alone checks references.
- `GET /health` needs no key and returns only a status.
- The CMS refuses to start without `CMS_KEY` and `PAYLOAD_SECRET` of at least 32 characters. `CMS_KEY_NEXT` is optional.
- For each request the gate writes one JSON line with the trace ID from `traceparent`, a fixed operation name, status and duration. Payload's own logger must not print messages, content, SQL or stack traces.
- It listens on `127.0.0.1:3003` locally, uses at most 10 database connections, and has Next.js telemetry off.

**Database.** In `01-roles-and-databases.sql`, a new role `cms_migrator` owns `cmsdb`. `cms_app` gets CONNECT, and default privileges for rows and sequences only, with a connection limit of 20. Payload migrations are committed in `apps/cms/src/migrations` and run by a new AppHost resource, `cms-migrations`. The CMS waits for it. The API and worker do not wait for the CMS.

If Payload cannot run with the limited login, stop C01 and return to `cp-to-spec`. The #90 result does not say whether it can.

**Existing local data.** The role script runs only on an empty database, so developers must once delete `origin-dev-postgres` and `origin-dev-files` as the README describes. This removes local accounts, brands and files. The implementer asks before deleting them.

### 5.3 Data

One migration in schema `content`. Every table is keyed by `brand_id`, and references include it.

| Table | Content |
| --- | --- |
| `storefronts` | `document_id`, `version` as concurrency token, `current_version_id`, `acknowledged_publication_id`, `publication_generation`, `updated_at` |
| `storefront_versions` | `id`, `number`, `cms_version_id`, `save_id` (unique per brand), `content_hash`, `schema_version`, saved by and at |
| `version_images` | Version and image |
| `images` | `object_key`, `content_type`, rights confirmed by and at, `state` (`Pending`, `Active`, `Detached`, `Removed`) |
| `publications` | `id`, `version_id`, `generation`, `status` (`pending`, `acknowledged`, `superseded`, `failed`), requested by and at, finished at, `failure_code` |

- A partial unique index allows one `pending` publication per brand.
- The migration revokes UPDATE, DELETE and TRUNCATE on `storefront_versions` and `version_images` from `business_app`, and DELETE and TRUNCATE on `publications`.
- The outbox and receipt tables follow the other modules.

### 5.4 Content contract, version 1

- Closed .NET types refuse unknown fields. A block has `id` (UUID), `type`, `schemaVersion` and its fields.
- The hash is SHA-256 over UTF-8 JSON with no spaces, property names in ordinal order, arrays in their own order, and fields without a value left out. It covers `schemaVersion`, theme and blocks, not the save ID. Payload's own extra fields are removed first.
- Never delete a field or block type from either side. Mark it retired, refuse it on save and keep reading it. Add only optional fields, and deploy readers before writers.

**Revision 2.** `schemaVersion` stays 1, because only optional fields are added.

| Change | Rule |
| --- | --- |
| `theme.template` | Optional: `products`, `story` or `gallery`. With it, each block type may appear once. |
| `blocks[].hidden` | Optional, and only `true`. A shown block leaves it out, so that one state has one hash. Refused on `hero`. |
| Required texts, `imageAlt`, `images`, `productIds`, `channelIds` | May be missing. An empty text or list is still refused, so missing has one form. A gallery may hold one image. |
| `images[].alt` | Stays a required field, and may be an empty text while the gallery is unfinished. |

- The server does not check the order against the template. The editor writes it, and the page shows the stored order.
- In `StorefrontContent.cs` and `StorefrontBlock.cs`, `Check()` keeps the rules for saving, and a new completeness check holds the rest. `content-rules.ts` needs only the rules for saving.
- The way the hash is made does not change.

- One Payload migration adds the template column to the document and version tables. Blocks are stored as JSON (`blocksAsJSON`) and need no column.
- An empty `alt` must read back as empty, and a missing `hidden` as missing. A Payload checkbox can turn a missing value into `false`, which breaks the hash of every earlier version. TF-11-TC11 checks this.

### 5.5 Saving and reading

A save carries the version it is based on, a save ID made by the browser, and the whole content.

1. Check access and validate the content.
2. Open a transaction, create the `storefronts` row if it is missing, and lock it with `FOR UPDATE`.
3. If the save ID is already recorded: return that result when the hash matches, otherwise `save_id_reused`.
4. Compare the version. Check references, allowing products and channels that the current version already holds.
5. Find the brand's document and any version with this save ID. Create or update only if there is none.
6. Take the oldest version with this save ID and the matching hash, read it back, and check its brand and hash.
7. Record the version and its images, move the pointer, add the audit record and commit.

- The CMS calls inside the lock share a limit of 10 seconds. The lock covers one brand only. Unsafe calls are never retried automatically.
- If the process stops between steps 5 and 7, the recorded version stays current. A repeat with the same save ID finds the unrecorded version.
- Every read names the recorded version ID and checks brand and hash. A mismatch answers `cms_content_invalid`, returns no content and logs the storefront ID.
- Image removal takes the same lock, so an image cannot be removed while a save adds it.

### 5.6 Images

- Follow `Features/ProductImages` in Catalogue: reserve the row, store the object, finish under the lock, recheck the right after the upload, and delete objects from an outbox handler. The reservation handler must return early for `Active` and `Detached`.
- A third bucket, `storefront-images`, has its own login. Extend `PrivateFileExtensions` with a keyed `StorefrontImages` store that shares the code of `AddProductImages`. Its bucket must differ from both others.
- `Pending` and `Active` images count towards the limit of 30. Uploading does not change the draft version.
- A `Detached` image can be read only through the version that uses it. No route does that in this slice.

### 5.7 References to other modules

- New contract `IApprovedProducts` in `BuildingBlocks/Brands`, implemented by Catalogue: list a brand's products with a counting approval in pages, find some by ID, and open a product's cover image. It returns the product ID, revision ID, title, category, primary taste code and whether there is a cover. If several versions count, it uses the highest number. R1-FS10 decides the public one.
- `PublicBrandChannel` gains the channel's `Id`. This is additive in the public preview answers of R1-FS05. A selected channel always shows its current verified address.
- The public name comes from `IVerifiedBrands`.
- No answer is cached or copied into the draft.

### 5.8 API

Under `/api/v1/brand/storefront`. Unknown and foreign IDs give the same answer. Bodies refuse unknown fields and are limited to 256 KB, except uploads.

| Method and path | Result |
| --- | --- |
| `GET /` | Version number, content, palettes, latest publication status and acknowledged version number |
| `PUT /` | Body: `version`, `saveId`, `content`. 200 with the same shape. |
| `GET /preview` | Resolved view: public name, theme, blocks with product and channel facts, and `omitted` with block, kind and ID |
| `GET /products` | Products that can be added, in pages |
| `GET /products/{productId}/cover` | Cover image of a product that counts |
| `GET /channels` | Verified channels |
| `GET /images` | Library, with whether the draft uses each image |
| `POST /images` | Form: `file`, `rightsConfirmed`. 201 with the ID. |
| `GET /images/{imageId}` | Image bytes |
| `DELETE /images/{imageId}` | 204 |
| `POST /publications` | Body: `version`. 202 with ID and status. |

- All answers send `no-store`. Image answers also send `nosniff`. Preview answers also send `X-Robots-Tag: noindex`.
- Error codes: `storefront_changed`, `save_id_reused`, `image_in_use`, `image_limit`, `storefront_reference_invalid` (409); `palette_unknown`, `block_invalid`, `block_limit`, `text_markup`, `text_too_long`, `text_required`, `image_unknown`, `product_not_available`, `channel_not_available`, `storefront_empty`, `rights_required`, `image_invalid` (400); `image_unknown` (404 on image routes); `storefront_scope_denied` (403); `cms_unavailable`, `cms_content_invalid`, `files_unavailable` (503); plus the existing activity and security codes. Field errors use paths such as `blocks[2].heading`.
- Audit actions: `storefront.saved`, `storefront.image_added`, `storefront.image_removed`, `storefront.publish_requested`, `storefront.acknowledged`, `storefront.publish_failed`. They hold IDs and version numbers, never content. The worker records itself as actor type `system`.
- Settings for the API and worker: `Cms:Endpoint` and `Cms:Key`, both or neither. The endpoint needs HTTPS outside Development. `StorefrontImages:*` follows `ProductImages:*`.

**Revision 2:**

| Route | Change |
| --- | --- |
| `GET /`, `PUT /` | Content gains the fields above. The answer gains `publicName`, the approved name, and `templates`, the codes that can be chosen. |
| `POST /publications` | New code `storefront_incomplete` (409) for an unfinished shown part. `storefront_empty` applies when nothing is shown. References in hidden parts are not checked. |
| `GET /preview` | Leaves out hidden and unfinished blocks. `omitted` covers shown blocks only. |

- No route, table, event or audit action is added. There is no EF migration.
- A gallery image without alternative text uses an empty `alt`. Making the field optional would break `api:compat`, which was tried on the current snapshot on 2026-12-30. `api:compat` must pass in C09.
- Images in hidden parts count as used, and stay protected from deletion.

### 5.9 Publishing

- A request locks the storefront, compares the version, checks every reference again, marks a waiting publication `superseded`, raises the generation and adds two events: `content.storefront_publish_requested.v1` now, and `content.storefront_publish_overdue.v1` two hours later. They hold the publication ID, generation and brand ID.
- The worker handler ends quietly if the publication is no longer pending. It checks `public_publishing`, the brand's approval and the lease, reads the exact version, and checks brand and hash. It then locks the storefront and checks again that the publication is pending and current, and that the gate and approval still allow it, before it acknowledges.
- CMS outages are retried by the outbox. A closed gate, a brand without approval, or invalid content ends the publication as `failed` with a code.
- The overdue handler ends a publication that is still pending as `failed` with `not_acknowledged`. The outbox gives up after about an hour, so nothing is still trying by then.
- Versions in Payload that we never recorded are ignored. Nothing deletes them.

### 5.10 Portal

Follow `DESIGN.md` "Back office", `@origin/ui` and `ProductPage.tsx`. All copy is Thai.

```text
First visit: three templates, each drawn with this shop's own name and products   [use this one]

หน้าร้าน   "ลูกค้ายังไม่เห็นหน้านี้"
+ Template name            [change] +   desktop | phone
| Logo, pictures, greeting          |   +-----------------------------+
| Colours                           |   | the page as customers will  |
| Products                  [shown] |   | see it; pressing a part     |
| Story        what is missing [on] |   | opens its fields            |
| Gallery                  [hidden] |   +-----------------------------+
| Contact / Announcement            |
+-----------------------------------+
note or error                                          [undo]  [save]
```

- One part is open at a time. Below 64rem, the form and the page are two tabs, and pressing a part on the page opens its fields.
- Words such as บล็อก, ธีม, ฉบับร่าง and คลังภาพ do not appear in the editor.
- Every part can be opened with a real button in the list and on the page. Hiding a part is a labelled switch. Changes keep focus, and a status is never shown by colour alone.
- Undo covers unsaved changes in the open form, with typing in one field as one step. It does not bring back a deleted picture.
- Stale versions, lost answers, the leave guard, CMS outages and lost access keep the behavior of `StorefrontPage.tsx`.
- `/storefront/preview` redirects to `/storefront`. Remove `PreviewPage`, `BlockList`, `ReferenceList` and `Library` once nothing uses them.

Live page and shared behavior:

- `@origin/storefront-view` gets the three default headings and keeps the stored order. It stays free of browser-only code. It also needs a way for its caller to mark parts and add a control to each, with unchanged output when that is not used.
- The live page stays in `storefront-frame.html`, so portal styles do not reach it. The editor sends the unsaved view into the frame, and the frame sends back which part was pressed. Both accept messages only from their own origin and window. The frame no longer reads the preview itself.
- The editor builds the view from the form and the existing product, channel and image reads.
- When access is lost, the editor empties the frame. The frame shows nothing when the browser restores it from memory, until the editor sends a view again.
- Cover loading, empty, error, lost access, stale version, CMS down, and each kind of reference that no longer qualifies. Typed content stays after every failure. A repeat after an unknown result reuses the save ID.
- The frame is a second Vite entry, `storefront-frame.html`, so that portal styles do not reach it. It has its own `noindex`. Phone width is 390 px.
- `@origin/storefront-view` has no browser-only code, so Next.js can render it on the server. It takes the resolved view and image addresses as input. It renders text only as text, skips an unknown block type, and loads its palettes from its own stylesheet, which matches `DESIGN.md`.
- The admin portal's audit and failed-work labels gain the new actions and events.

### 5.11 Rollback

Migrations only add tables, roles and one bucket. To roll back, stop the worker and deploy the earlier version. The CMS database can stay. Local databases from before this slice must be recreated, as §5.2 says.

**Revision 2.** Deploy the CMS migration, then the API and worker, then the portal. After the first save with a new field, earlier code cannot read that draft and answers `cms_content_invalid`. Going back then means recreating the synthetic drafts. This is acceptable at L0 only.

## 6. What later slices rely on

- R1-FS09 reads `acknowledged_publication_id`, adds restrictions and current eligibility, and serves images through TF-21. It must not clear the acknowledged version when a restriction starts.
- R1-FS12 adds the publish button on the existing route and renders `@origin/storefront-view`. It must leave out hidden and unfinished parts and explain `storefront_incomplete`.
- An acknowledged version is never permission to show it. No cross-module contract for reading it exists yet, because nothing uses one.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | `apps/cms`: collection, gate, brand guard, logging, migrations. Roles, AppHost resources, port 3003. A test helper that starts the built CMS. `tools/verify.mjs`. | §§4, 5.2; `issue-90.md` §§4.2, 4.3, 6; `AppHost.cs`, `01-roles-and-databases.sql`, `DatabaseFixture.cs`, `DatabaseRoleTests.cs`, `apps/storefront` | — | TF-11-TC01 to TC03, TC09 (CMS side), TC10 | P; `Persistence`; `Smoke`; lint, types and build of the CMS | The CMS starts from an empty database with the limited login, and only the allowed operations work |
| C02 | `src/Modules/Content`: tables, content contract, validation, hash, CMS client, save and read. Palettes. | §§3, 5.3 to 5.5, 5.8; `CatalogueModule.cs`, `ProductAccess.cs`, `EditProduct.cs`, `ModuleListTests.cs` | C01 | TF-11-TC04, TC05, TC08, TC09; US-021-AC01, AC03, AC05; US-022-AC02, AC05 | U; I for Content; `ArchitectureTests`; `Smoke`; `api:check`, `api:compat` | A theme and text blocks can be saved and read back exactly |
| C03 | Image library, third bucket and login | §§3 Images, 5.6; `Features/ProductImages`, `PrivateFileExtensions.cs`, `FileStorage.cs`, `ImageTests.cs` | C02 | US-021-AC04, AC07; image part of US-022-AC03 | I for Content, Files and Catalogue; deletion by hand (§8); `Smoke`; `api:check`, `api:compat` | Images can be added, used and removed safely |
| C04 | `IApprovedProducts`, channel ID, reference checks, pickers, resolved preview | §§3 Blocks, 5.7, 5.8; `ListingReviews.cs`, `ListingApproval.cs`, `VerifiedBrands.cs`, `PreviewPublicFacts.cs` | C03 | US-021-AC06; US-022-AC01, AC03, AC04 | I for Content, Catalogue and Seller; `api:check`, `api:compat` | The preview answer is complete and private through the API |
| C05 | Publication requests, acknowledgement and overdue handling | §§3 Saving and publishing, 5.9; `ImageCleanup.cs`, `EventProcessor.cs`, `OutboxTest.cs`, `StageControlTests.cs` | C04 | TF-11-TC06, TC07; US-022-AC06 | U for the publication rules; I for Content; existing `Outbox` tests; `Smoke` and `Crash`; worker check by hand (§8); `api:check`, `api:compat` | Only the requested version is ever acknowledged |
| C06 | `packages/storefront-view`, frame entry, preview page, palettes in `DESIGN.md` | §§3 Theme, 5.10; `packages/ui/src/styles.css`, `tokens.test.ts`, `DESIGN.md`, `vite.config.ts` | C04 | US-021-AC02, AC06; US-022-AC01, AC04 | Lint, format, types, unit tests, builds; a look in the browser at both widths | A saved draft can be previewed in all five palettes |
| C07 | Editor, library, menu, admin labels | §5.10; `ProductPage.tsx`, `ImageFields.tsx`, `AppLayout.tsx`, `SessionGate.tsx` | C06 | Brand side of US-021 and US-022 | Lint, format, types, existing Vitest, build | A brand can finish every task, including error states |
| C08 | README, `docs/core-rules.md`, `docs/TDD.md` §§3 and 5.2, `docs/ARCHITECTURE.md` | §§3 to 6, 8; `issue-90.md` §6 "Follow-up" | C05, C07 | Recheck all | Manual check in §8, then `node tools/verify.mjs` | Every criterion passes together |

Revision 2 follows:

| Chunk | Scope | Needs | Criteria | Checks | Done when |
| --- | --- | --- | --- | --- | --- |
| C09 | Content contract, completeness, publish and preview rules, CMS rules and migration, API types. Smallest portal edits that keep it compiling. | — | TF-11-TC11, TC12; US-022-AC02, AC04, AC07, AC08 | U, I and P for Content; `Smoke`, because of the migration; `api:update`, `api:check`, `api:compat`; portal types | Unfinished and hidden parts survive a save, and cannot be published by mistake |
| C10 | `storefront-view` and the live frame | C09 | US-021-AC02, AC06 | Lint, types, unit tests, builds; look at both widths | An unsaved view shows in the frame, and pressing a part is reported |
| C11 | Template choice, parts, pictures in place, undo, old drafts; removal of the old editor | C10 | US-021-AC01, AC08 to AC10; US-022-AC01, AC05, AC07, AC09 | Portal tests in §8; lint, types, build | Every task works by mouse, keyboard and touch, including the error states |
| C12 | README, `DESIGN.md` "Back office", `docs/TDD.md` §5.2 | C11 | Recheck all | Manual check of revision 2 in §8, then `node tools/verify.mjs` | Every criterion passes together |

C01 to C08 are delivered, and their rows describe revision 1. Integration checkpoints of revision 2 follow C09 and C11.

C05 can run before or after C06 and C07. Integration checkpoints follow C02 (API with real Payload), C05 (whole backend) and C08 (everything).

C08 records in the TDD that brand images stay in our storage, that our API uses one service key, that Payload's admin is off and that Payload has no publish step. It changes the core rule on migrations to include the separate CMS step.

## 8. Verification

Confirmed test seams for new tests:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators, `tests/Modules.UnitTests/Content` | Block, text and palette rules, hash order, and which publication changes are allowed | Anything that needs a database or Payload |
| I: HTTP API with PostgreSQL and real Payload, `tests/WebApi.IntegrationTests/Content` | Access, brand isolation, exact versions, conflicts, audit | Page behavior |
| P: Payload's routes directly, same folder | A route or operation that an upgrade opens, a missing brand guard | Our own access rules |
| Portal: the rendered page with `fake-api.ts`, as in `Products.test.tsx` (confirmed for revision 2) | Starting from a template, hiding a part without losing it, adding a picture only after confirmation | Layout and the frame |

The project developer did not choose the worker seam. Existing tests there must still pass, and change only where a contract or fake answer requires it. To keep the acknowledgement rules testable, put them in a domain type without I/O: given the publication, the current generation, and the brand and hash that were read, it decides to acknowledge, ignore or fail. The worker handlers only load, call it and save.

- Tests use a production build of the CMS. The helper starts it once per run, only when a test asks for it, against the run's own `cmsdb`. Tests share it and use their own brand IDs. If the build is missing or older than its sources, the helper fails and names the command. A test that restarts or stops the CMS starts its own copy.
- `verify.mjs` treats `apps/cms` as affecting the Content tests, builds the CMS before the .NET tests, and adds port 3003 to its list. The Content tests also run for changes to Catalogue and Seller.
- Keep long runs short by running independent projects and test folders at the same time, within the worker login's connection limit.

| Criteria | Check |
| --- | --- |
| TF-11-TC01, TC02, TC10 | P |
| TF-11-TC03 | `DatabaseRoleTests` and `Smoke` |
| TF-11-TC04, TC05, TC08 | I |
| TF-11-TC06, TC07 | U: pending, repeated, superseded, late, mismatched and overdue. I: a new request supersedes a waiting one. Manual worker check below. |
| TF-11-TC09 | P with marker values in content, key and a failing request. I for the shared trace ID. |
| US-021-AC01, AC03 to AC05, AC07; US-022-AC02 to AC05 | I, plus U for rules. Manual check for messages and kept input. |
| US-021-AC02, AC06; US-022-AC01 | I for the answer and access. Manual check for ordering and the look. |
| US-022-AC06 | I: anonymous requests are refused. Review confirms that no public route was added. |

Manual worker check in C05, with AppHost running and the API called directly:

1. Request a version. It becomes acknowledged.
2. Stop the CMS, request, save a new version and request that. Start the CMS. Only the newer request is acknowledged.
3. Replay a handled publish event. Nothing changes.
4. Stop the CMS, request, pause publishing, and start the CMS. The request fails with a code, and the earlier acknowledged version stays.
5. Change the stored content of a requested version directly in `cmsdb` before the worker reads it. The request fails and nothing is acknowledged.
6. Bring the overdue event of a waiting request forward in the local database. The request ends as `not_acknowledged`.

Manual deletion check in C03: remove an image that no requested version uses, and confirm that its object is gone and the others remain. Repeat in C05 with an image of a requested version, and confirm that its object stays.

Manual page check in C08, with AppHost running, by mouse and keyboard, at desktop width and 390 px: upload images, choose each palette, add all six blocks, reorder, save, preview at both widths, edit in two windows, withdraw a product's approval and preview again, remove a used and an unused image, stop the CMS and save, sign out with the preview open and go back in the browser. Report each result in the handoff of its chunk.

Revision 2 checks: TF-11-TC11 and TC12 with I and P. US-022-AC02, AC04, AC07 and AC08 with U and I. US-021-AC08 to AC10 and US-022-AC01 and AC07 with the portal seam. US-021-AC02, AC09 and US-022-AC09 also by hand.

Manual check in C12, at desktop width and 390 px, by mouse, touch and keyboard: first visit, all three templates, all five palettes, hide and show, unfinished save and reload, a full library, edit in two windows, an ended approval, CMS down, and sign out with the page open.

Usability check in C12: two people who run a shop and do not work in IT, without help, change the logo, write the introduction and hide one part. The founder judges the result. It informs the next change and does not block the merge. This replaces the C08 page check for the new editor.

Commands are in the README. While writing code, filter with `--filter-namespace '*Content*'`. At the end of each chunk, run integration tests without `Smoke` and `Crash`, adding them where the plan says so. After an API change, run `npm run api:update` and commit both files. Run `node tools/verify.mjs` before the PR.

## 9. Decisions, approvals and risks

Confirmed on 2026-12-30:

1. Five curated palettes, plus logo and banner. No custom colours.
2. All six block types, at most 12 blocks, plain text without links, and contact details only from verified channels.
3. Only products with a counting listing approval can be added.
4. The last acknowledged version returns by itself after a suspension if every check passes.
5. The preview lives in the brand portal and uses a shared view package.
6. Publishing exists in the backend, with no button and no public route.
7. A separate `cms_migrator` login. Local data is recreated once.
8. Automated tests use real Payload.
9. A third private bucket with its own login, and a library of 30 images.
10. The CMS reports with one structured log line per request, not with spans.
11. New tests use the domain, HTTP API and Payload route seams only.

The project developer approved revision 1 on 2026-12-30, and approved the business rules in §3 as business owner or with the founder's agreement. The approval covers the criteria, design, chunks C01 to C08, publication, and the added channel `Id` in the R1-FS05 contract.

These settle BRD-VAL-03 and TVAL-02/21 for storefront blocks and themes with synthetic data in this slice only. They stay open for real content, and this slice authorizes no real activity.

Confirmed on 2026-12-30 for revision 2:

1. The layout is fixed. The brand fills in, hides and shows parts, and cannot add, repeat or reorder them. This replaces the brand's own ordering in decision 2.
2. Three templates made of the existing blocks.
3. "Profile" means the shop's introduction on the storefront. Verified details stay in brand verification.
4. Unfinished drafts can be saved, and completeness is checked when publishing is requested.
5. The portal seam is added, which changes decision 11.
6. The page is shown live beside the form, which replaces the separate preview page.

The project developer approved revision 2 on 2026-12-30: the business rules, acceptance and BRD wording as business owner or with the founder's agreement, and the design, rollback limit, chunks C09 to C12 and the portal seam as technical owner. GitHub was left unchanged on request.

Risks:

- Whoever obtains the CMS key can read and change every brand's drafts. Separate keys per environment and rotation reduce this. The private network comes with TF-18.
- Plain text can still name a shop address, a price or a health claim. Nobody reviews it before R1-FS09 adds moderation, so real publishing must stay off.
- A save holds a database connection while it waits for the CMS, for at most 10 seconds.
- Every save keeps a version for good, and removed images of requested versions are kept until BRD-VAL-05 sets a retention period.
- Payload upgrades can change the behavior that #90 found. The P and I tests must pass before any upgrade.
- No automated test runs the publish and image deletion handlers. A later change can break them unnoticed, so repeat the manual worker checks after changing them. R1-FS09 should reconsider this before anything is public.
- The portal tests cover three behaviors. A later change can break the rest of the editor unnoticed.
- The CMS build makes affected test runs slower.
- Load, AWS and browsers other than Chromium are not proven.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
