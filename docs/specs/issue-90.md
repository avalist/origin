---
issue: "90"
kind: spike
revision: 1
story_revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
depends_on: ["91", "103"]
dependency_revisions: {"91": 4, "103": 2}
---

# TSP-02 — Payload brand separation, exact versions and private preview

## 1. Decision and scope

Can Payload hold storefront themes and blocks for many brands so that one brand never reaches another's content, an exact version can be read back unchanged, and drafts stay private? Spend at most **three person-days** on a throwaway trial with synthetic data on one computer. The project developer is the decision owner. Approval of this specification does not accept any result.

The result decides how R1-FS08 (#74, #21, #22) stores and reads content. If exact versions fail, the fallback in section 3 is tried under the same criteria.

Excluded:

- Production code, migrations, portal screens, the public storefront, real data and AWS.
- The operator sign-in bridge to Payload's admin screens. Admin stays off, and the bridge must be proven before R1-FS14 (#25) needs it.
- The final block and theme list, which the Founder decides for R1-FS08. The blocks here are test fixtures.
- Public caching and suspension across all pages, which TSP-04 (#92) covers, and shared-instance sizing, which TSP-11 (#99) covers.

## 2. Traceability and prerequisites

- [github:#90](https://github.com/avalist/origin/issues/90), source revision 1. [R1 plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) §6, [TDD 1.3](../TDD.md) §§4.3, 5.2, 5.3, 7.1 and 13.3, TDD-D04, TDD-D09, TDD-PD02 and SR-TD02. TVAL-01, 02 and 21, and BRD-VAL-03 and 08.
- [Core rules](../core-rules.md) AP-D01, AP-D08, TDD-PD03 and SR-PD04.
- TSP-03 (#91, [R1-FS02](slice-r1-fs02.md) revision 4) proved local sessions, CSRF and origins. That is enough here, because only our API calls Payload and no browser cookie reaches it.
- TSP-15 (#103, [R1-FS05](slice-r1-fs05.md) revision 2) proved private storage and access checks. That is enough here, because image bytes stay in that storage.
- Both are delivered on `main`. AWS networking and permissions stay with TF-18 (#81).
- Consumers: #74, #92 and #99. They stay blocked until the result is recorded and accepted.

## 3. Evidence and decision rules

| ID | Required observation |
| --- | --- |
| TSP-02-E01 | **Stack.** Payload 3.97.0 builds and runs in a container with Next.js 16.5.3, React 19.3.1, Node.js 24.24.0 and PostgreSQL 17.12. Record exact packages, licences, support policy, start time and memory. Migrations run as a separate step with automatic schema push off. State whether the running service can use a login that cannot change the schema. |
| TSP-02-E02 | **Closed surface.** Without the key, or with a wrong one, every Payload route refuses. Cover content, versions, single and bulk change and delete, duplicate, access, preferences, locked documents, jobs and every sign-in route, including first-user registration. Admin pages and GraphQL do not exist. With the key, only the operations that the trial needs work. |
| TSP-02-E03 | **Brand separation.** Signed in to the trial API as brand A, no request reads, changes, restores, previews or refers to brand B's content, versions, images or products. Try IDs in the path, query, body and nested blocks. A foreign ID gets the same answer as an unknown one. Payload also refuses a keyed request that names no brand, and one whose content belongs to a brand other than the one named. |
| TSP-02-E04 | **Exact version.** A recorded version ID returns the same content after 150 later saves, a publish, an unpublish, a restore, a service restart and a schema change. Each save yields its own version ID, even with two saves at once, a repeated request, or a lost response. Nothing linked from the version is silently newer than the version. |
| TSP-02-E05 | **Approval race.** With A acknowledged and B pending, A stays current. A late acknowledgement of A after B, one for a superseded intent, one with a mismatched content hash or listing revision, and one after suspension are all rejected. Payload's own published state never makes anything visible. |
| TSP-02-E06 | **Private preview.** The preview shows the exact saved draft on a desktop and a phone width. After sign-out, removal of the staff member or loss of the right, the next request gets nothing. The address works only with a session, and the response is not stored or indexed. |
| TSP-02-E07 | **Blocks and themes.** Valid fixtures round-trip unchanged. Unknown blocks, unknown keys, wrong types, HTML, scripts, styles, `javascript:` links and foreign references are refused, not dropped silently. An added optional field, a removed field and a retired block leave earlier versions readable and unchanged, or the failing case is recorded with the rule that avoids it. |
| TSP-02-E08 | **Result.** Present E01 to E07 with failures, limits, the recommended storage settings and the contract for #74. Record the project developer's decision to accept, revise or reject. |

A missing observation means inconclusive, not passed. Never relax a criterion after seeing a result.

- **E04 fails:** try the fallback from SR-TD02. Our API stores an immutable snapshot of the approved version in the Business database, tied to its brand, version and hash. Rerun E03 to E07 against it. Payload then holds drafts only.
- **E02, E03 or E06 fails:** fix it within the timebox and rerun, or reject. No fallback waives these.
- **E01 fails:** try the newest supported combination once, and record what it would change in our pinned versions.
- **Timebox reached:** stop, report what is missing, and ask for a decision. Storing content in our own module instead of Payload would change TDD-D04 and ADR-02, so it needs the Founder.

## 4. Trial design

Work outside the checkout, following the repository's version pins. Use a new PostgreSQL 17.12 container with its own throwaway volume, and never the developer's database. Turn off telemetry in Payload and Next.js. Remove only what the trial created. Keep keys out of output.

### 4.1 Parts

- **Trial CMS.** One Payload app with only its REST route. No admin or GraphQL route files. One collection holds storefront content, with a brand ID, a theme, a list of typed blocks and a save ID.
- **Trial API.** A small .NET 11 app with two synthetic brands, an owner and a staff member each, simple test sessions, and its own tables. It stands in for the real API and is the only caller of Payload.
- **Fixtures.** Images and products are rows in the trial API with an owner brand. No file storage is needed.

### 4.2 Access

- One service key, as decided on 2026-12-30. Payload checks it with a custom sign-in strategy that compares it with a secret from the environment, in constant time. No Payload user signs in with a password. Declare the sign-in collection explicitly, because Payload otherwise adds a default `users` collection with first-user registration.
- Our API is the authority on brands. The brand comes only from the session, never from the request. The Payload document ID comes only from the trial API's own binding of brand to document, never from the browser.
- As a guard against a forgotten filter, every call also names the brand in a header. Payload's access rules refuse a call without it and limit every operation, including versions, to that brand. The header is not proof of identity: whoever holds the key can name any brand.
- Payload's in-process API skips access rules by default. Do not use it for brand content, or pass `overrideAccess: false`.

### 4.3 Versions

These follow from the Payload 3.97.0 documentation and source, and E04 must confirm them:

- Payload keeps 100 versions per document by default and deletes older ones. Set `maxPerDoc: 0`.
- Autosave and unpublish rewrite an existing version. Leave autosave and scheduled publishing off, and do not use unpublish on a version that may be recorded.
- An update returns the document, not the ID of the new version. Send a unique save ID as content, then find the version by it. Look it up before a retry, so that a repeat does not create a second version.
- Reading a version also loads linked documents in their current state. Store image and product references as plain IDs that our API resolves, not as Payload relationships.
- Blocks are stored in separate tables by default, or as JSON with `blocksAsJSON`. Try both in the schema change cases, and recommend one.

The trial API records the version ID and a hash of the canonical content. Every read asks for that exact version and compares the hash. It never asks for the latest. Saving takes a lock on the binding row and compares the expected version first, because Payload does not detect stale saves. If the process stops between Payload's save and ours, the recorded version stays current and the unrecorded one is ignored.

Acknowledging an approval means that the worker read the exact version, checked its brand and hash, and recorded it only if the intent is still current. Test whether this needs Payload's published state at all.

### 4.4 Images, products and preview

- Payload holds no files. Our storage keeps image bytes, as decided on 2026-12-30. This narrows TDD §3.1 for brand images, where Payload owns media metadata.
- The API checks every image and product ID against the brand on save and again on read. An ID that is no longer allowed is left out of the preview with a note to the editor.
- The preview page asks the trial API, which checks the session, membership and right and then reads the recorded draft. No secret link and no preview token exist. Send `no-store` and `noindex`. Where the real preview page lives is decided in R1-FS08.

### 4.5 Block fixtures

Hero, story, gallery, product grid, announcement and contact, with a theme of one palette name, a logo and a banner. Each block carries a schema version. The .NET contracts are closed and refuse unknown keys, and Payload checks the same shapes again. Record any difference between the two.

## 5. Ordered chunk plan

All chunks cover #90 only. Budgets exclude time waiting for the owner.

| Chunk and budget | Scope | Read first | Direct prerequisite | Evidence | Focused check and completion |
| --- | --- | --- | --- | --- | --- |
| E01 · 0.75 pd | Trial CMS, database logins, migrations and route sweep | §§3, 4.1, 4.2; `src/Aspire/AppHost/postgres` (CMS database and role); `src/Frontend/apps/storefront/package.json` | #91, #103 | E01, E02 | Build and start from nothing. List every route Payload registers and call each without a key, with a wrong key and with the right one. |
| E02 · 0.5 pd | Trial API, two brands, bindings and references | §§4.2, 4.4; `src/BuildingBlocks/Security/BrandAccess.cs`, `src/Modules/Seller/Infrastructure/BrandContext.cs` | E01 | E03 | Run the full set of cross-brand attempts through the API and directly at Payload. |
| E03 · 0.75 pd | Exact versions, save IDs, concurrency and approval races | §4.3; TDD §§4.3, 5.2 | E02 | E04, E05 | Replay 150 saves, restarts, lost responses and late acknowledgements. Compare hashes. Try the fallback here if needed. |
| E04 · 0.75 pd | Block and theme contracts, schema changes and preview | §§4.4, 4.5 | E03 | E06, E07 | Run valid, invalid and schema change fixtures with both block storage settings. Revoke access and reload the preview. |
| E05 · 0.25 pd | Result, cleanup and owner decision | §3 and the results of E01 to E04 | E04 | E08 | Every criterion is answered, trial resources are gone, and the decision or blocker is recorded in the session or a PR. |

Test boundaries for the trial scripts:

- **The trial API over HTTP, as a signed-in brand.** Catches brand, version, race and preview faults. Misses what a holder of the key could do.
- **Payload's REST routes directly.** Catches open routes and missing brand guards. Misses our own access rules.

No code from the trial is copied into the repository. Validate this file with `python docs/scripts/spec_index.py validate --issue 90`. Neither that nor `node tools/verify.mjs` proves a result.

## 6. Decisions, follow-up and risks

Confirmed by the project developer on 2026-12-30:

1. TSP-02 is specified and run on its own, before R1-FS08.
2. Our API uses one service key for Payload, and .NET separates brands.
3. Brand images stay in our private storage. Payload holds only their IDs.
4. Payload's admin screens stay off. The operator bridge is proven before R1-FS14.
5. Every call names the brand, and Payload refuses calls that do not.

The project developer approved revision 1 on 2026-12-30, including its criteria, test boundaries and chunks E01 to E05. The result is recorded below.

### Result, accepted on 2026-12-30

The project developer accepted the result. Payload 3.97.0 can hold storefront content for many brands behind our API, and the snapshot fallback is not needed. E01 and E03 to E06 passed. E07 passed with the schema rule below. E02 passed 27 of 28 checks, with one accepted exception.

Accepted with the result:

1. **Exception to E02.** A path with a double slash, such as `/api//storefront-contents`, gets a 308 redirect from Next.js before our gate runs, even without the key. It returns no data, and following it gives 401.
2. **No publish step in Payload.** The worker reads the exact version, checks its brand and hash, and acknowledges it. Payload's published state has no effect on what is public. TDD §5.2 needs this change.
3. **Blocks are stored as JSON** (`blocksAsJSON`). With tables, deleting a block from the schema made every earlier version that used it unreadable.

Contract for #74:

- A gate in front of Payload allows only the operations and query options that we need. Payload answers some routes without a key when there is no gate.
- .NET and Payload both apply the closed block rules. Payload alone stores HTML and `javascript:` links, and drops some unknown keys silently. Only our API can check image and product ownership.
- Every save locks the brand's binding row. Without the lock, simultaneous saves deadlock in Payload.
- Set `maxPerDoc: 0` and keep autosave off. Do not use Payload's restore or `unpublishAllLocales`. To restore, read the exact version and save it under a new save ID.
- A slow save can leave two versions with one save ID. Take the oldest with the matching hash. Refuse a save ID that is reused with other content.
- Never delete a field or block from Payload or the .NET read contract. Mark it retired and refuse it on save. Add only optional fields, and deploy readers before writers.
- Fix the key order used for the hash, so that reordering .NET properties does not change it.
- Never replace the bytes behind an image ID. Set a database connection limit per service.

Not proven: AWS, load, browsers other than Chromium, and restoring the preview from the back-forward cache. With table storage, the restart test was not repeated after the final block rules were added.

R1-FS08 must decide whether the last approved version becomes public again by itself when a suspension ends. It did in the trial.

### Follow-up and risks

Follow-up:

- `cp-plan-stories` adds an evidence item for the operator bridge before R1-FS14.
- TDD §§3 and 5.2 record the image ownership, the single key, the admin decision and the removed publish step.
- `cp-to-spec R1-FS08` uses the accepted contract, and asks the Founder for the final themes and blocks. CMS trace correlation is still owed by TF-11 (#74).

Risks:

- Whoever obtains the key can read and change every brand's drafts. A private network, a separate key per environment and planned rotation reduce this. R1-FS08 must include them, and TF-18 the network.
- The findings in section 4.3 come from version 3.97.0. An upgrade can change them, so R1-FS08 should keep the E02 and E04 checks as tests.
- A local proof does not cover AWS, load or shared-instance limits.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this trial only.
