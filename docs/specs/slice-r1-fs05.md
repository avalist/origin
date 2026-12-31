---
revision: 4
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS05
stories:
  "103":
    kind: spike
    story_revision: 2
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "71":
    kind: technical
    story_revision: 2
    depends_on: ["70", "103"]
    dependency_revisions: {"70": 2, "103": 4}
  "9":
    story_revision: 2
    depends_on: ["71", "5"]
    dependency_revisions: {"71": 4, "5": 2}
  "10":
    story_revision: 1
    depends_on: ["5"]
    dependency_revisions: {"5": 2}
  "11":
    story_revision: 2
    depends_on: ["9", "10"]
    dependency_revisions: {"9": 4, "10": 4}
  "12":
    story_revision: 1
    depends_on: ["11"]
    dependency_revisions: {"11": 4}
  "13":
    story_revision: 1
    depends_on: ["11"]
    dependency_revisions: {"11": 4}
  "14":
    story_revision: 2
    depends_on: ["9"]
    dependency_revisions: {"9": 4}
---

# R1-FS05 — Brand verification and external channel

## 1. Objective, scope and non-goals

An owner accepts the seller agreement, describes their business and submits it, with documents if they have any. An operator approves it, asks for corrections or rejects it. Owners add shop links themselves, and some go to a review queue. The result is a small set of approved facts that later slices can show in public.

Revision 4 makes verification lighter: documents are optional and have no expiry date, an approval lasts until an operator withdraws it, and the badge claims less. It changes US-009, US-011, US-012 and US-013. Everything else is delivered as revision 3 describes it.

| Item | Included outcome |
| --- | --- |
| TSP-15 (#103) | Local proof that private files can be stored and served safely |
| TF-08 (#71) | Private evidence storage with access checks, file checks and deletion |
| US-010 (#10) | The owner accepts one exact version of the seller agreement |
| US-009 (#9) | The owner submits business details, and documents if they have any |
| US-011 (#11) | An operator approves, asks for corrections, rejects, or withdraws an approval |
| US-012 (#12) | The owner sees the reason and submits a new version |
| US-014 (#14) | The owner adds external channels that count at once. Some are reviewed by an operator. |
| US-013 (#13) | Approved public facts and the meaning of the badge, shown as a preview |

Not included:

- Real documents, real agreements or real personal data. Everything here uses synthetic data.
- Public pages (US-024), outbound links (US-030), and approval of products or campaigns.
- Malware scanning. Uploads stay off outside Development until it exists.
- Storage of public media, such as product photos.
- Bank details, payees, and copies of evidence sent to anyone.
- Automatic checks of a channel. The server never opens an address that a user entered.
- Suspending a brand, appeals, periodic rechecks of a brand, and automatic deletion by age.
- Editing the checklist or agreement in the admin portal, and new Playwright flows.

### Evidence deferred to later items

| Evidence | Owner |
| --- | --- |
| Malware scanning | A new work item, required before uploads are enabled outside Development |
| S3 permissions, encryption, backup and CDN isolation on AWS | TF-18 (#81), TSP-17 (#105) |
| Storage and delivery of public media | The first slice that stores public media, with TF-21 for delivery |
| Retention, deletion and legal hold of evidence | BRD-VAL-05 and TVAL-15, before real data |
| Which documents the law requires, agreement text, badge wording and any recheck period | BRD-VAL-02 and TVAL-23, before real data |

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TSP-15 | TDD 1.3 §13.3; TVAL-15 |
| TF-08 | TDD 1.3 §§4.4, 7; TDD-PD03 |
| US-009 | BRD 1.3 §6 FEAT-01; PD-02, PD-22; BRD-D06; BR-01 |
| US-010 | FEAT-01, FEAT-14; BRD-D03, D06; BR-01; VAL-52 |
| US-011 | FEAT-01; PD-22; BRD-PD02; BR-01; BR-R1-01 |
| US-012 | FEAT-01; BRD-D06 |
| US-013 | FEAT-01; BRD-D03, D05; BR-01, BR-02 |
| US-014 | FEAT-01, FEAT-04; BRD-D05; BR-R1-06 |

External prerequisites are #5 and #70 at R1-FS04 revision 2, and #89 at R1-FS01 revision 4. Their code is on `main`. #5 and #70 are still open in GitHub, so confirm their delivery status before implementation.

TSP-15 joins this slice as a nonblocking evidence item. The technical owner accepted its result on 2026-12-29, so C01 can start. Revision 2 holds the design changes that came from it.

Internal order: TSP-15 → TF-08 → US-010 and US-009 → US-011 → US-012. US-014 needs only US-009's foundation, and US-013 needs US-011 and US-014.

## 3. Business rules and acceptance

### Shared rules

- Only the owner prepares, submits and sees verification, the agreement and channels. No staff right gives access to them. `evidence.access` stays reserved for complaint evidence.
- Accepting, saving, uploading, submitting and deciding need the `brand_onboarding` activity to be allowed for the brand. Reading, removing a file or channel, and withdrawing an approval do not, so a pause never blocks them.
- Submitted versions, decisions and acceptances are never changed or deleted.
- Reasons are 10 to 1,000 characters. The owner sees them, so the form says so.
- Approval of a brand never approves a product or campaign.

### Agreement

- Each version is a file in the repository with a number and a fixed fingerprint. A released version is never edited.
- The owner accepts by ticking a box that starts empty, after the full text is shown. The brand, person, version, fingerprint and time are recorded.
- The current owner must have accepted the current version before submitting, and again before approval if a new version came out in between. After an owner change, the new owner accepts for themselves.
- A new version does not end an existing approval. Operators see which brands have not accepted it.
- Version 1 is a placeholder and says that it has no legal effect. It cannot be accepted outside Development.

### Submission

A brand has at most one version in progress: a draft, or a submission that waits for a decision. The owner cannot change a submission while it waits.

| Part | Content |
| --- | --- |
| Business | Person or company, legal name, and for a company its 13-digit registration number |
| Scope | One or more categories, and one or more roles: maker, importer, reseller |
| Premises | Full address, and whether the full address may be public |
| Contact | Name, email and phone for operators. Public email and phone are optional. |
| Public name | The name that consumers will see |

The system never asks for a national ID number or bank details as text.

Provisional checklist, version 2:

| Document | Rule |
| --- | --- |
| Identity: company registration, or the owner's ID | Optional |
| Premises: proof of address or right to use | Optional |
| Food permit | Optional, and no reason is asked when there is none |
| Content rights: a confirmation that the brand may use its name, logo and photos | Confirmation required, file optional |

- Nobody enters an expiry date, and the system does not track one.
- An operator who needs a document asks for it with "needs correction".
- Files are PDF, JPEG or PNG, up to 10 MB each and 20 per version.
- A submission is refused while a business detail or the content rights confirmation is missing, or an upload is unfinished. It says which.
- The upload page asks the owner to cover religion and blood type on an ID card.

### Review

| Decision | Effect |
| --- | --- |
| Approve | The version becomes the brand's approved facts and scope |
| Needs correction | The owner sees the reason and what to fix |
| Reject | The owner sees why the brand does not qualify |

- After a correction or rejection, the owner can start a new version from the last one.
- An approval has no end date. It lasts until an operator withdraws it or approves a later version.
- The operator sees clearly when a submission has no documents, and can approve it all the same.
- While a changed version is reviewed, the earlier approval stays in force and is the only one used. A new category or role counts only after approval.
- An operator can withdraw an approval at once with a reason.
- A withdrawn approval counts as no approval, everywhere and at once.

### Channels

- A channel is one HTTPS address of a known type: website, Facebook, Instagram, LINE, TikTok, Shopee, Lazada or other. A brand has at most 10.
- A channel that the owner adds is `live` at once, unless a rule below puts it into review. Nobody proves ownership of the page, and there is no code and no expiry.
- A `live` channel is public while the brand's approval counts. One in `review` or `refused` is hidden everywhere.
- The system puts a channel into review when the owner adds it or changes its address, and one of these applies. The first is recorded as the cause.

| Cause | Rule |
| --- | --- |
| `open_review` | The channel was in review or refused before the change, or the brand's review of the new address never passed. Removing the channel and adding the address again does not avoid this. |
| `duplicate_address` | Another brand has a channel with the same address that is `live` or in `review`. That other channel stays as it is. |

- An operator can put any `live` channel into review, with a reason. It is hidden at once, also during a pause.
- An operator passes a channel in review, or refuses it with a reason. They see which other brands use the address, and can pass it all the same.
- Passing clears the open review of that address for that brand.
- Changing the address keeps the channel's ID, so a storefront that shows it follows the new address.
- Channels and brand approval are independent. Neither needs or ends the other.
- No text says that a channel was checked or verified, also after it passed a review.

### Public facts

| Public | Never public |
| --- | --- |
| Public name, categories and roles | Legal documents, and that any given document exists |
| Legal name of the seller | Registration number |
| District and province, or the full address if the owner chose so | Full address without that choice |
| Public email and phone | The contact given to operators |
| Live channels | Channels in review or refused |
| Date of the check, and what the badge means | Reasons, notes and history |

- Public facts exist only while the brand has a valid approval.
- The badge says that Coffee Collective reviewed the information that the brand gave, and on which date. It says that this does not confirm the seller's identity or location. It does not mention channels or documents. It says that this is no guarantee of product quality, refunds or official certification.

### Notices

- Every active operator gets a notice and an email when a brand is submitted, or when the system puts a channel into review.
- The owner gets an email when a brand is decided or withdrawn, and when an operator puts a channel into review, passes it or refuses it. It says only that there is a new result and asks them to sign in.
- These messages follow a decision already made, so they do not need the activity approval. They wait during a recovery hold.

### US-010 scenarios

```gherkin
Scenario: US-010-AC01 Owner accepts
  Given the current version that the owner has not accepted
  When the owner reads it, ticks the box and accepts
  Then the exact version, person and time are recorded and audited

Scenario: US-010-AC02 No silent acceptance
  When a request accepts without the version and fingerprint that were shown, or names an old version
  Then it is refused and nothing is recorded

Scenario: US-010-AC03 Staff cannot accept
  Given a staff member with every right
  When they read or accept the agreement
  Then access is denied and audited

Scenario: US-010-AC04 New version
  Given an approved brand that accepted version 1
  When version 2 becomes current
  Then the approval continues
  And the next submission or approval needs version 2 to be accepted
```

### US-009 scenarios

```gherkin
Scenario: US-009-AC01 Owner submits
  Given an owner who accepted the current agreement and filled in every required part
  When they submit
  Then the version is fixed, shows as waiting for review, and records its scope and checklist version

Scenario: US-009-AC02 Documents are optional
  Given a draft with every business detail and the content rights confirmation, but no documents
  When the owner submits
  Then it waits for review

Scenario: US-009-AC07 Something required is missing
  Given a draft without a required detail or the content rights confirmation, or with an unfinished upload
  When the owner submits
  Then it is refused and names each part to fix

Scenario: US-009-AC03 Only the right people see evidence
  Given a submitted document
  When staff, another brand's owner or a signed-out person asks for it
  Then they do not receive it
  And each time an owner or operator opens it, that is audited

Scenario: US-009-AC04 Unsafe file
  When the owner uploads a file that is too large, empty, or not really a PDF, JPEG or PNG
  Then it is refused with an explanation and is not kept

Scenario: US-009-AC05 Onboarding is not allowed
  Given brand onboarding is not approved, or is paused, for the brand
  When the owner accepts, saves, uploads or submits
  Then it is refused
  And they can still read what they entered and remove files from a draft

Scenario: US-009-AC06 No bank details
  When a request adds bank or payee details
  Then they are not stored or shown
```

### US-011 scenarios

```gherkin
Scenario: US-011-AC01 Operator approves
  Given a waiting submission, with or without documents, and the current agreement accepted
  When an operator approves it
  Then its scope takes effect without an end date, the owner is notified, and the decision is audited

Scenario: US-011-AC02 Operator does not approve
  Given a waiting submission
  When an operator asks for corrections or rejects it with a reason
  Then the owner is notified and any earlier approval still stands

Scenario: US-011-AC03 Approval is not possible
  Given the current agreement is not accepted
  When an operator approves
  Then it is refused with the cause

Scenario: US-011-AC04 Two operators decide at once
  When two operators decide the same submission
  Then the first decision counts and the second is refused

Scenario: US-011-AC05 Approval ends
  Given an approved brand
  When a year passes
  Then the brand is still approved
  When an operator withdraws the approval with a reason
  Then the answer is no, wherever it is asked

Scenario: US-011-AC06 Approval gives no more than its scope
  Given a brand approved for coffee only
  When another feature asks for its approved scope
  Then it gets coffee only, and no product is approved

Scenario: US-011-AC07 Someone without permission is denied
  Given a brand owner, or a person without an active operator session
  When they read or decide reviews
  Then access is denied
```

### US-012 scenarios

```gherkin
Scenario: US-012-AC01 Owner corrects and resubmits
  Given a submission that needs correction or was rejected
  When the owner reads the reason, changes a copy of it and submits
  Then a new numbered version waits for review

Scenario: US-012-AC02 History is kept
  Given a brand with several versions
  When an operator opens its history
  Then every version, document, decision, reason and operator is still there

Scenario: US-012-AC03 Change after approval
  Given an approved brand
  When the owner submits a changed address and a new category
  Then the earlier facts and scope stay in force until the new version is approved

Scenario: US-012-AC04 Owner cannot approve
  When an owner calls a decision function, or sends a status with a submission
  Then it is denied or ignored
```

### US-014 scenarios

```gherkin
Scenario: US-014-AC01 Channel counts at once
  Given an owner whose brand has no open review of the address
  When they add an address that no other brand uses
  Then the channel is live without an operator, and the change is audited

Scenario: US-014-AC02 Address of another brand
  Given brand A has a live channel
  When brand B adds the same address
  Then brand B's channel is in review, brand A's stays live, and operators get a notice

Scenario: US-014-AC03 Address changes
  Given a live channel
  When the owner changes its address
  Then the new address is live at once under the same ID, unless a rule puts it into review

Scenario: US-014-AC04 Operator review
  Given a live channel
  When an operator puts it into review and then passes or refuses it
  Then it is hidden from the first step until it passes, and the owner sees the reasons

Scenario: US-014-AC05 Unsafe address
  When an owner enters an address that is not HTTPS, holds a user name, port or IP address, or does not fit its type
  Then it is refused

Scenario: US-014-AC06 No way around a review
  Given a channel in review or refused
  When the owner changes its address, or removes it and adds the same address again
  Then the channel is in review

Scenario: US-014-AC07 Only one outcome
  When two brands add the same address at once, or two operators decide at once
  Then at most one of the two channels is live without a review, and only the first decision counts
```

### US-013 scenarios

```gherkin
Scenario: US-013-AC01 Preview shows only approved facts
  Given an approved brand with a newer draft and a refused channel
  When its owner or an operator opens the preview
  Then it shows only the approved version's public facts and the live channels

Scenario: US-013-AC02 Home address stays private
  Given an owner who did not choose to publish the full address
  When the preview is opened
  Then only district and province appear

Scenario: US-013-AC03 No approval, no badge
  Given a brand whose approval is missing or withdrawn
  When its public facts are asked for
  Then there are none

Scenario: US-013-AC04 Badge does not promise too much
  When the badge is shown
  Then it says that the brand's own information was reviewed and when
  And that this confirms no identity or location, and guarantees no quality or refund
```

## 4. Technical completion and evidence criteria

### TSP-15

Question: can private files be stored and served safely with an S3 API and our access checks? Timebox: 2 person-days, locally, with synthetic files. Decision owner: technical owner.

- **TSP-15-E01** — An S3 server that runs in a container and is still maintained works with the AWS SDK for .NET for storing, reading and deleting 10 MB files. Record the exact versions, memory use and settings. SeaweedFS is tried first.
- **TSP-15-E02** — Requests without credentials or with wrong ones are refused. The evidence credentials cannot read a second bucket, and that bucket's credentials cannot read evidence.
- **TSP-15-E03** — A session that has ended, a removed owner and another brand get no bytes on their next request, even with an address that worked before.
- **TSP-15-E04** — Renamed HTML, a truncated file, an empty file, a file over 10 MB without a declared length, and a file that is valid as two types are each refused, or served only as a download that a browser does not run.
- **TSP-15-E05** — Killing the API in the middle of an upload or deletion leaves nothing that cannot be found and removed.

Fallback: another maintained S3 server behind the same criteria, Garage first. If none passes, stop and revise this spec.

Result, accepted on 2026-12-29: SeaweedFS 4.59 met every criterion, so the fallback is not needed. The trial also found a case that the design missed: a file removed during an upload could leave its object behind if the API was then killed. Section 5.2 now covers it.

### TF-08

- **TF-08-TC01** — Modules store private files only through one contract in BuildingBlocks. Only its S3 implementation uses the AWS SDK, and an architecture test enforces it.
- **TF-08-TC02** — No storage address or credential reaches a browser. The API sends the bytes after checking the session, membership or permission, and the brand.
- **TF-08-TC03** — Size and real file type are checked before a file counts as stored. Files are always sent as downloads that browsers do not interpret or cache.
- **TF-08-TC04** — Object keys are random and hold no names. Original file names are not stored. No log, trace, metric, event or audit record holds file content, keys or submitted details.
- **TF-08-TC05** — Removing a file deletes its object even if a process stops midway, or if the file is still uploading and the API is killed after the object is stored. A file that belongs to a submitted version cannot be removed.
- **TF-08-TC06** — Outside Development, uploads are refused while no scanner is configured, and this slice has none to configure.
- **TF-08-TC07** — If storage is down, uploads and downloads fail with a stable code, and the rest of the API keeps working.
- **TF-08-TC08** — Local files are kept or thrown away together with the local database, and tests never touch the developer's files.

## 5. Solution design

Paths are new unless marked existing.

### 5.1 Structure

```text
src/
  BuildingBlocks/
    Files/                      # IPrivateFileStore, file type checks, S3 implementation
    Brands/                     # IVerifiedBrands, review events, IBrandOwnerAddress
  Modules/
    Seller/                     # existing
      Agreements/               # agreement text, one file per version
      Domain/                   # submission, approval, channel, checklist, agreement
      Features/                 # one folder per use case
    Notification/               # existing; review notices and owner emails
  Frontend/
    packages/ui/                # existing; gains Section and form guard parts
    apps/roaster-portal/src/features/{verification,channels}/
    apps/system-admin/src/features/reviews/
```

Existing files that change include `AppHost.cs`, `Permissions.cs`, `AuditActions.cs`, `SellerModule.cs`, `SellerDbContext.cs`, `NotificationDbContext.cs`, `EmailRequestedHandler.cs`, `NoticeTemplates.cs`, `DatabaseFixture.cs`, `Rules.cs`, `client.ts`, and `App.tsx`, `AppLayout.tsx` and `SessionGate.tsx` in both portals.

Contracts between modules:

| Contract | Implemented by | Purpose |
| --- | --- | --- |
| `IPrivateFileStore` | BuildingBlocks | Put, open and delete an object by key |
| `IVerifiedBrands` | Seller | Public facts and approved scope of a brand, or nothing. Later slices use it for every brand eligibility check and never cache it. |
| `IBrandOwnerAddress` | Seller | Address of the current owner, asked just before sending |

### 5.2 Private files

```text
upload:  check activity and draft -> read up to 10 MB, check type -> save row "uploading"
         -> put object, for at most 1 minute after the row -> mark "stored"
remove:  mark "removed" and add event, in one transaction
         -> worker deletes the object, but not within 5 minutes of the row if it was never "stored"
open:    check access -> save audit record -> stream the object
```

- The row comes before the object, so an interrupted upload is visible. The owner can remove it, and it counts towards the limit of 20.
- The API stops storing an object 1 minute after it saved the row, SDK retries included. The upload then answers `files_unavailable` and the row stays "uploading".
- If a file is removed while it uploads, the upload finds this when it finishes and adds the deletion event again. This alone is not enough, because the API can be killed first.
- So the deletion handler does not finish early for a file that was never marked "stored". Until 5 minutes after its row was saved, the handler throws `EventFailedException("upload_running")`, which is not permanent, and does not call storage. After that no upload can still be running, and the handler deletes the object. A file that was marked "stored" is deleted at once.
- The normal outbox retries do the waiting, and the outbox does not change. With the default settings, the fifth attempt at the latest is past the 5 minutes, and it comes within about 9 minutes. That is below the 15-minute alert and leaves three more attempts for a storage outage.
- Both times are constants next to each other, with a comment that says why the second must be well above the first. The margin covers clock differences between hosts.
- `seller.evidence_removed.v1` carries only the file ID. Deleting an object that is already gone counts as success. The handler checks its lease before the call.
- The type is decided from the content and must match the declared content type. A JPEG may have data after its end marker, because phones append images there. A JPEG or PNG with `%PDF-` in its first 1,024 bytes is refused, because PDF readers would open it.
- Downloads use `Content-Disposition: attachment` with a generated name, `X-Content-Type-Options: nosniff`, `Content-Security-Policy: sandbox` and `no-store`.
- The upload endpoint takes the raw file as the request body and has its own size limit. The document type is a query parameter.
- The endpoint counts the bytes it reads and refuses more than 10 MB. Kestrel also counts the framing of a body without a declared length, so its limit for this endpoint is 1 MB higher. Otherwise a file of exactly 10 MB would be refused.
- When a file is far too large, the connection can close before the browser reads the 413. The portal therefore checks the size before it sends the file.
- Settings are `Files:Endpoint`, `Files:EvidenceBucket`, `Files:AccessKey` and `Files:SecretKey`, for the API and the worker. Without them, uploads and downloads answer `files_unavailable`, and hosts still start.
- Outside Development, the endpoint must use HTTPS.
- AppHost starts the accepted S3 server, creates the bucket and passes separate credentials. `Postgres:KeepData` also decides whether its volume `origin-dev-files` is kept.
- Only AppHost and the test fixture have the setup credential that creates the bucket. The API and the worker get one that can only read, write and list in the evidence bucket.
- `/healthz` of the server answers before the bucket exists and can be written. Setup is complete only when a test object has been written to the bucket and deleted again.

Accepted local server and client:

| Part | Setting |
| --- | --- |
| Image | `chrislusf/seaweedfs:4.59`, digest `sha256:99e4fa17c0e5e449e75faa67957a6216b4c342f9c5ab868474c25d5f028c3aef` |
| Command | `server -dir=/data -ip=127.0.0.1 -ip.bind=127.0.0.1 -filer -s3 -s3.ip.bind=0.0.0.0 -s3.config=/etc/s3.json -s3.iam=false -s3.port.iceberg=0 -s3.port.lance=0 -master.volumeSizeLimitMB=1024` |
| Not used | The `mini` command. It opens the master, filer and admin ports on all interfaces without a password. |
| Ports | Publish only 8333. The S3 gRPC port 18333 also listens on the container network and cannot be bound elsewhere, so never publish it. |
| Credentials in `/etc/s3.json` | Setup: action `Admin`. Evidence: actions `Read:`, `Write:` and `List:` followed by the bucket name. |
| Memory | Up to 550 MiB under load. It also passed with a 384 MiB limit and `GOMEMLIMIT=384MiB`. |
| Client | `AWSSDK.S3` 4.1.100.2 with `ForcePathStyle` and `AuthenticationRegion` `us-east-1`. Default checksums work. |

### 5.3 Data

New tables in schema `seller`. Each has `brand_id`, and references between them include it.

- `agreement_acceptances`: version, fingerprint, account, time. Unique by brand, version and account.
- `submissions`: number, status (`draft`, `submitted`, `correction_required`, `rejected`, `approved`), the details in section 3, checklist version, acceptance used, submitted by and time, decision, reason, operator and time, `version`. Unique by brand and number. At most one `draft` or `submitted` row per brand.
- `evidence_files`: object key, content type, size, SHA-256, state (`uploading`, `stored`, `removed`), account, and the times it was created, stored and removed. The stored time stays empty if the upload never finished.
- `submission_documents`: submission, file, document type.
- `approvals`: submission, start, operator, end, who ended it and why. At most one per brand without an end.
- `channels`: type, address, removed time, `status` (`live`, `review`, `refused`), `review_cause`, `review_reason`, `review_by` and `review_at`, `decided_by`, `decided_at` and `decision_reason`, and `version` as concurrency token. The reason and ID of a review are null when the system started it. `address_version` goes.
- `channel_open_reviews`: brand and address, unique together. A row is there from the moment that address goes into review for that brand until it passes. Refusing, changing and removing the channel keep it.

Rules:

- An approval counts when it has no end. A channel counts when it is not removed and its status is `live`.
- Approving ends the earlier approval in the same transaction.
- Starting a new version copies the details and documents of the latest one. A file can therefore belong to several versions, and it can be removed only when no submitted version uses it.
- Changes to submissions, approvals and channels lock the brand row first, with the existing `LockBrandAsync`. Adding a channel or changing its address then takes the transaction lock on the address (`LockAddressAsync`), and looks for other brands only afterwards.
- The brand name and categories that an operator enters in R1-FS04 stay as they are, for internal use. Public facts and scope come only from the approved version.

Schema `notification`:

- `notices` gains an optional `brand_id`, so that a notice can link to its review.
- `emails` gains `owner_brand_id`, `owner_template` and `source_event_id`. The existing check constraint allows this third kind. The source event is unique.

### 5.4 Agreement and checklist

- `AgreementVersions` lists each version with its number, date, SHA-256 and whether it is a placeholder. The text is an embedded file. A unit test fails if a file does not match its fingerprint.
- `VerificationChecklist` holds only the current document types and rules, with number 2. The rules are `optional` and `confirmation`. Version 1 is described in revision 3 of this spec.
- A submission records the checklist number when it is submitted, not when the draft starts. So an open draft follows the current rules without a data change, and the column becomes empty for drafts.
- Approving checks no documents again. Files of a submitted version cannot change.
- Accepting sends back the version and fingerprint that were shown.

### 5.5 Channels

- Addresses are normalized before they are stored and compared: lower-case host, no fragment. They must use HTTPS and a public host name, with no user name, port or IP address, and be at most 500 characters. Known types accept only their own hosts.
- The operator page shows the address as text with its host clearly visible. Its link opens in a new tab with `noopener noreferrer`.
- Operator actions compare the channel's `version` and answer `channel_changed` if it moved on.

### 5.6 Notices and email

`channel_submitted` is raised only when the system puts a channel into review that was not in review before. `channel_decided` is raised when an operator puts one into review, passes it or refuses it. Both keep their fields, with the channel's `version` as `AggregateVersion`.

| Event | Effect |
| --- | --- |
| `seller.verification_submitted.v1`, `seller.channel_submitted.v1` | Notice and email to each active operator |
| `seller.verification_decided.v1`, `seller.channel_decided.v1` | Email to the owner. Also used for withdrawals. |

- Events hold IDs only. Operator notices keep `brand_onboarding` as their activity and do not name the brand in the text. The portal links to it.
- The owner's address is looked up just before sending, so it reaches the owner at that time. If there is none, the email is skipped.
- Failures use the existing retry rules and appear in Failed work.

### 5.7 API

Brand endpoints start with `/api/v1/brand`, and all of them need the owner:

| Method and path | Result |
| --- | --- |
| `GET /agreement`, `POST /agreement/accept` | Current text and state; accept it |
| `GET /verification` | Current approval, version in progress, latest decision, checklist |
| `POST /verification/draft` | Starts a version, copied from the latest one if there is one |
| `PUT /verification/draft` | Saves details, with the version seen. Parts can be incomplete. |
| `POST /verification/draft/files?type=` | Uploads a file |
| `PUT /verification/draft/documents` | Saves the rights confirmation, with the version seen |
| `DELETE /verification/draft/files/{id}` | Removes a file from the draft |
| `POST /verification/draft/submit` | Submits, or lists what is missing |
| `GET /verification/files/{id}` | Downloads a file |
| `GET /verification/public-preview` | Public facts, or none |
| `GET /channels`, `POST /channels`, `PUT /channels/{id}`, `DELETE /channels/{id}` | Lists, adds, changes or removes a channel. Each has its status, cause and reasons. Adding returns the ID and the status. |

Operator endpoints start with `/api/v1/admin`:

| Method and path | Permission | Result |
| --- | --- | --- |
| `GET /reviews` | `verification.read` | Paged waiting submissions and channels in review, oldest first. A filter shows brands that have not accepted the current agreement. |
| `GET /brands/{id}/verification` | `verification.read` | Approval, versions, documents, decisions and channels. A channel in review lists the other brands that use its address. |
| `GET /brands/{id}/verification/files/{fileId}` | `evidence.read` | Downloads a file |
| `POST /brands/{id}/verification/submissions/{submissionId}/decide` | `verification.decide` | Decision and reason, with the version seen |
| `POST /brands/{id}/verification/withdraw` | `verification.decide` | Ends the approval, with a reason |
| `POST /brands/{id}/channels/{channelId}/review` | `verification.decide` | Body: `version`, `reason`. Puts a live channel into review. |
| `POST /brands/{id}/channels/{channelId}/decide` | `verification.decide` | Body: `version`, `decision` (`passed` or `refused`), `reason` |
| `GET /brands/{id}/public-preview` | `verification.read` | The same as the owner's preview |

- The Operator role gets the three new permissions.
- An unknown ID and another brand's ID give the same 404.
- Error codes: `agreement_changed`, `agreement_required`, `submission_waiting`, `submission_changed`, `submission_decided`, `file_in_use`, `file_limit`, `channel_limit`, `channel_changed`, `channel_not_live`, `not_approved` (409); `submission_incomplete`, `file_type_invalid`, `file_empty`, `decision_invalid` (400); `uploads_disabled`, `agreement_placeholder` (403); `payload_too_large` (413); `files_unavailable` (503, a new error type); plus the existing activity, validation and security codes.
- Audit actions: `agreement.accepted`, `verification.submitted`, `verification.decided`, `verification.withdrawn`, `evidence.opened`, `evidence.removed`, `channel.added`, `channel.changed`, `channel.removed`, `channel.review_started`, `channel.decided`. Each has the brand as its scope and holds no submitted details or reasons.
- Adding, changing and deciding a channel need `brand_onboarding`. Removing one and putting one into review do not.
- Revision 3 removes the two routes for codes and checks, the operator routes `verify`, `refuse` and `withdraw`, and `checkedAt` of a channel in public facts. This breaks the contract on purpose. [R1-FS07 §4.4](slice-r1-fs07.md) says how that is handled.
- Revision 4 removes these on purpose, and `api:compat` against `main` fails until the branch is merged. Its output must name nothing else, and the PR says so.

| Where | Removed |
| --- | --- |
| `PUT /verification/draft/documents` | `documents`, `noFoodPermitReason` |
| `GET /verification` and `GET /brands/{id}/verification` | `expiresOn`, `neverExpires`, `noFoodPermitReason`, `validUntil`, `latestEndsOn`, and the approval status `expired` |
| `POST .../submissions/{submissionId}/decide` | `endsOn` |
| `GET /reviews` | Filter `approval_ending` and kind `approval` |
| Error codes | `evidence_expired`, `ends_on_invalid` for a brand approval, `document_missing`, `document_expired`, `expiry_missing`, `documents_invalid` |

- `@origin/api-client` gains a raw file upload with a longer timeout, and a file download. Both report problems like other calls.

### 5.8 Portals

```text
Brand portal, owner only
  Verification
    status and what to do next | reason of the last decision
    1 Agreement  2 Business  3 Premises and contact  4 Documents  5 Check and submit
    Public preview
  Channels
    table: type, address, status, reason   [add] [change] [remove]

Admin portal
  Reviews (menu, and a row on Home)
    table: brand, what, waiting since
  Brand page gains a section with status and a link to:
  Verification of one brand, full page
    Sections     | Version n: details, with changes since the approved version marked
     Submission  | Documents: type, [download], or "no documents attached"
     Channels    | Decision: approve / needs correction / reject + reason
     History     | Channels: address, status, [put into review] [pass] [refuse]
     Preview     | History of versions and decisions
```

- Both follow the back-office rules in `DESIGN.md`. All copy is Thai, and every status is a word.
- The brand portal moves to a data router, so that leaving a page with unsaved text can ask first. `Section.tsx`, `use-leave-guard.ts` and `use-open-form.ts` move from system-admin to `@origin/ui`, which both portals use.
- Withdrawing, rejecting, removing and submitting ask for confirmation.
- Loading, empty, error, stale version, paused onboarding, upload progress and failed upload are covered. A file that is empty or over 10 MB is refused before it is sent. Every page works by keyboard and at 390 px.
- The brand portal home shows the verification status to the owner.
- A feature does not import another feature. `app` joins them.
- The Documents step says that every document is optional and only the confirmation is needed. It keeps the advice to cover religion and blood type.
- Both portals show "approved since" a date and no end date.
- `VerifiedBadge` has this text. Title: "ตรวจทานข้อมูลแบรนด์เมื่อ {date}". Body: "Coffee Collective ตรวจทานข้อมูลที่แบรนด์ให้ไว้ แต่ไม่ได้ยืนยันตัวตนหรือที่ตั้งของผู้ขาย ป้ายนี้ไม่ใช่การรับประกันคุณภาพสินค้า การคืนเงิน หรือการรับรองจากหน่วยงานราชการ".

### 5.9 Migration and rollback

- Migrations add tables and optional columns only. Existing local databases can be migrated in place.
- To roll back, stop the worker first and deploy the earlier version. It ignores the new tables. Review events still waiting stay in the outbox, and the earlier worker would mark them as failed, so replay them after rolling forward.
- Files stay in storage after a rollback.
- The migration of revision 3 changes `channels`, adds `channel_open_reviews` and drops `channel_checks` with its history, so it cannot be undone. Only Development databases exist. For each channel that was not removed, the first match applies:

| Found, for the current address | Becomes |
| --- | --- |
| A check that waits | `review`, cause `open_review`, with an open review |
| A check that verified it, was not withdrawn and has not expired | `live` |
| The latest check was refused, or the verification was withdrawn | `refused`, with its reason and an open review |
| Another brand's channel has the same address | `review`, cause `duplicate_address`, with an open review |
| Anything else | `live` |

The migration of revision 4 cannot be undone either. Only Development databases exist. In this order, it:

1. Ends each approval whose `valid_until` has passed and that has no end: `ended_at` becomes `valid_until`, with a reason that says it expired under the earlier rule. Without this step, it would count again.
2. Makes `submissions.checklist_version` optional and clears it for drafts.
3. Drops `approvals.valid_until`, `submission_documents.expires_on` and `never_expires`, and `submissions.no_food_permit_reason`, also for versions that were already submitted. This is a one-time exception to the rule that submitted content is never deleted.

An approval that still counts then has no end date. Files, other details, decisions and reasons stay.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. If the work shows that a criterion, contract or design here must change, revise this spec first.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| E01 | Throwaway trial of storage, credentials, access and file checks, outside `src` | §§4 TSP-15, 5.2; `AppHost.cs` (Mailpit) | — | TSP-15-E01 to E05 | Trial run with recorded results | Done: the technical owner accepted the result on 2026-12-29 |
| C01 | `BuildingBlocks/Files`, AppHost storage, settings, `files_unavailable`, test fixture | §§4 TF-08, 5.2; `DatabaseFixture.cs`, `Rules.cs`, `Error.cs` | E01 accepted | TF-08-TC01, TC03, TC07, TC08 | Store tests against the real container; file type unit tests; architecture tests; `Smoke` | Files can be stored, read and deleted through the contract |
| C02 | All new `seller` tables, agreement text and endpoints | §§3 Agreement, 5.3, 5.4; `SellerDbContext.cs`, `InviteStaff.cs` | — | US-010-AC01 to AC03 | Seller tests; unit tests of the agreement list; `Smoke` for the migration; `api:check`; `api:compat` | An owner can accept, and nobody else can |
| C03 | Drafts, uploads, removal, downloads and submission for the owner | §§3 Submission, 5.2, 5.3, 5.7; `BrandTeam.cs`, `BrandLock.cs`, `RemoveStaff.cs`, `IEventHandler.cs`, `EventProcessor.cs` | C01, C02 | US-009-AC01 to AC06; TF-08-TC02, TC04 to TC06 | Seller and Outbox tests, including `Crash` and a file removed during an upload (section 7); brand A/B; marker search | A complete version can be submitted through the API |
| C04 | Operator reviews, decisions, withdrawal, new versions, `IVerifiedBrands` | §§3 Review and Public facts, 5.3, 5.7; `Permissions.cs`, `ApproveStage.cs` | C03 | US-011-AC01 to AC07; US-012-AC01 to AC04; US-010-AC04; US-013 API side without channels | Seller tests; unit tests of submission and approval rules | The whole review cycle works through the API |
| C05 | Channels, checks and channels in the public facts | §§3 Channels, 5.5, 5.7 | C04 | US-014-AC01 to AC06; US-013-AC01 to AC03 | Seller tests with two brands; unit tests of address rules | Only checked addresses appear in the preview |
| C06 | Events, operator notices, owner emails | §5.6; `StageNoticeHandler.cs`, `InvitationIssuedHandler.cs`, `EmailRequestedHandler.cs`, `NoticeTests.cs` | C04, C05 | Notification part of US-011-AC01, AC02 and US-014-AC01; TF-08-TC04 for events | Notification and Outbox tests with the real worker, including `Crash` | Each submission and decision reaches the test mail server without details |
| C07 | API client files, shared parts in `@origin/ui`, brand portal pages | §5.8; `client.ts`, `Section.tsx`, `use-open-form.ts`, `TeamPage.tsx`, roaster-portal `fake-api.ts` | C05 | Portal side of US-009, US-010, US-012, US-013 and US-014 | Lint, types, Vitest and build | An owner can finish every step, including error states |
| C08 | Admin portal: reviews, verification page, brand page section, home row, notice links | §5.8; `BrandPage.tsx`, `HomePage.tsx`, `NoticesPage.tsx`, system-admin `fake-api.ts` | C06, C07 | Portal side of US-011 to US-014; US-013-AC04 | Lint, types, Vitest and build | An operator can finish every decision, including error states |
| C09 | README, `docs/core-rules.md`, `DESIGN.md` and `docs/ARCHITECTURE.md` where affected | §§5, 7 | C07, C08 | Recheck all | Full section 7 run from a clean checkout | Every criterion passes together |
| C10 | Channel rules, migration, API, public facts, events and texts, API types. Deletes the check features and `ChannelCheck`. | §§3 Channels, Public facts and Notices, 5.3, 5.5–5.7, 5.9; `Channel.cs`, `AddChannel.cs`, `ChangeChannel.cs`, `ChannelChanges.cs`, `ChannelQueries.cs`, `VerifiedBrands.cs`, `ListReviews.cs` | — | US-014-AC01 to AC07; US-013-AC01 | Unit tests of channel rules; Seller, Content and Notification tests, with `Smoke` for the migration and `Crash`; `api:check` | Channels work through the API without a code |
| C11 | Brand portal: channels page, storefront choices wording, public preview and badge text. Deletes `ChannelCode.tsx`. | §5.8; `ChannelsPage.tsx`, `ChannelForm.tsx`, `PublicPreview.tsx`, `verified-badge.tsx`, `Channels.test.tsx` | C10 | Brand side of US-014; US-013 | Lint, format, types, Vitest, build for `roaster-portal` | An owner can add, change and remove, and sees why one is hidden |
| C12 | Admin portal: channels on the verification page, reviews table, labels. Deletes `VerifyChannelForm.tsx`. | §5.8; `ChannelsTable.tsx`, `ReviewsPage.tsx`, `Verification.test.tsx` | C10 | Operator side of US-014 | Lint, format, types, Vitest, build for `system-admin` | An operator can finish every action, including error states |
| C13 | Optional documents, approvals without an end, migration, API and API types | §§3 Submission and Review, 5.3, 5.4, 5.7, 5.9; `VerificationChecklist.cs`, `Submission.cs`, `Approval.cs`, `SaveSubmissionDocuments.cs`, `DecideSubmission.cs`, `ListReviews.cs`, `IVerifiedBrands.cs` | — | US-009-AC01, AC02, AC07; US-011-AC01, AC03, AC05; US-012-AC04; US-013-AC03 | Unit tests of submission rules; Seller, Catalogue and Content tests, with `Smoke` for the migration; a migration check that an expired approval stays ended; `api:check` | A brand can be submitted and approved through the API without a document, and stays approved |
| C14 | Brand portal: documents step, status and summary. Badge text in `@origin/ui`, with the test of the badge in both portals. | §§3 Public facts, 5.8; `DocumentsForm.tsx`, `EvidenceFiles.tsx`, `labels.ts`, `VerificationSummary.tsx`, `verified-badge.tsx` | C13 | Brand side of US-009, US-012 and US-013; US-013-AC04 | Lint, format, types, Vitest, build for `roaster-portal`; badge test of `system-admin` | An owner can submit without a document and sees no expiry anywhere |
| C15 | Admin portal: documents, decision form, status and review filters | §5.8; `DocumentsPanel.tsx`, `DecisionForm.tsx`, `StatusFacts.tsx`, `labels.ts`, `queries.ts` | C13 | Operator side of US-011 | Lint, format, types, Vitest, build for `system-admin` | An operator sees when there are no documents, and approves without a date |
| C16 | README, `docs/core-rules.md`, `DESIGN.md`, final check | §§5, 7 | C14, C15 | Recheck all of revision 4 | Manual check in §7, then `node tools/verify.mjs` | Every changed criterion passes together, and `api:compat` names only what §5.7 lists |

E01 and C01 to C12 are delivered. C13 to C16 are revision 4 and share one branch. After C13, types in the two portals fail until C14 and C15, which is expected on the branch. Nothing is merged before C16.

C10 to C12 are revision 3. After C10, types in the two portals fail until C11 and C12, which is expected on the branch. They share the branch, the documentation chunk and the final check with R1-FS07 (its C10), and nothing is merged before that.

C02 can run before or beside C01. Integration checkpoints follow C04 (submit to approval through the API), C06 (whole backend) and C09 (everything).

## 7. Verification

| Check | Command | Covers |
| --- | --- | --- |
| .NET build and tests | `dotnet test --configuration Release` | TF-08 and the API side of every story |
| API contract | `npm run api:check` and `npm run api:compat` in `src/Frontend` | API changes |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` and `build` in `src/Frontend` | Both portals and shared packages |
| Existing browser tests | `npm run test:e2e` in `src/Frontend` with AppHost running | Portals still load, are accessible and recover |
| Manual check | With AppHost running, by mouse and keyboard, at desktop width and 390 px: accept, fill in, upload, submit, ask for correction, resubmit, approve, submit and approve another brand without any document, change details, add a channel, add the same address for a second brand, put one into review, refuse and pass it, change it, open both previews, withdraw, pause onboarding | Main path of every story |
| Registry | `python docs/scripts/spec_index.py validate --all` | Spec metadata |
| Everything | `node tools/verify.mjs` | Final check for every item |

Test seams:

| Seam | Catches | Misses |
| --- | --- | --- |
| HTTP API with real PostgreSQL and real local storage | Access, brand isolation, transactions, rules, file handling | AWS behavior, how pages look |
| Real worker with Mailpit or the fake SMTP server | Notices, emails, deletion, crash recovery | Real mail providers |
| Domain types and validators as unit tests | Checklist, approval and address rules, agreement fingerprints | Anything that needs the database |
| Whole `<App />` of each portal with a fake API | Forms, states, wording, focus | Whether the real API answers the same |

TF-08-TC05 needs one test for a file removed during an upload that never finishes. While the row is new, the worker keeps the event waiting with `upload_running` and the object stays. Once the test has moved the row's created time back by 5 minutes, the worker deletes the object. The test worker retries after milliseconds, so this test needs a longer retry delay to keep attempts for the second part.

The time in tests comes from a fake `TimeProvider`, so that a test can let a year pass. TSP-15 results are reviewed by the technical owner, not by an automated check. The manual check result is reported in the C09 handoff.

## 8. Decisions, approvals and risks

### Confirmed on 2026-12-29

1. TSP-15 joins this slice as a nonblocking evidence item, limited to local proof.
2. The checklist is provisional, fixed and versioned in code. Its content is replaced by decision 18.
3. An approval stays in force while a changed version is reviewed. An operator can withdraw it at once.
4. Agreement texts are files in the repository. A new version must be accepted before the next submission or approval, and does not end an approval.
5. Files get type and size checks only. Scanning must be added before real data.
6. Only the owner and operators see verification documents.
7. Channels are proven with a code that a person checks. Replaced by decision 15.
8. Approvals and channels last at most 12 months. An approval also ends when a required document expires. Replaced by decision 15 for channels and 19 for approvals.
9. "Needs correction" and "rejected" are separate, and the owner can submit again after both.
10. Decisions are emailed to the owner. Submissions create a notice and an email for operators.
11. Channels are reviewed separately from the brand.
12. District and province are public. The full address is public only if the owner chooses.

Added in revision 2, also on 2026-12-29:

13. The TSP-15 result is accepted, with SeaweedFS 4.59 as the local server.
14. Storing an object stops after 1 minute, and the deletion of an unfinished upload waits until 5 minutes after its row was saved. The existing outbox retries do the waiting. Delayed events in the outbox were considered and not chosen, because they would change shared code.

Added in revision 3, on 2026-12-31:

15. Owners add channels that count at once. Codes, checks and the 12-month limit go.
16. The system reviews an address that another brand uses, and one whose review never passed. Operators can put any live channel into review. A channel in review is hidden in every case.
17. No text calls a channel verified.

Added in revision 4, confirmed by the project developer on 2026-12-31:

18. Identity, premises and food permit documents are optional. Expiry dates and the food permit reason go. The content rights confirmation stays.
19. An approval has no end date. Only a withdrawal or a later approval ends it.
20. The badge says that the brand's own information was reviewed, not that identity and location were checked.

These settle BRD-VAL-02 for synthetic data in this slice only.

### Approval

The technical owner approved revision 1 on 2026-12-29, including its criteria, design, test seams, chunk plan and the slice replan, and confirmed that the founder agrees to the business rules in section 3. This includes leaving public media storage to the first slice that needs it.

The technical owner accepted the TSP-15 result and approved revision 2 on the same day. Revision 2 changes how files are stored, checked and deleted (sections 4, 5.2, 5.3, 5.8, 6 and 7). It does not change the business rules in section 3.

The project developer approved revision 4 on 2026-12-31: the rules, the migration in section 5.9 with its one-time deletion, chunks C13 to C16, and use of the existing test seams. US-009 and US-011 move to story revision 2, because their earlier acceptance criteria asked for document expiry and evidence validity.

### Risks

- An operator could open an infected file. Until scanning exists, only synthetic files in Development are accepted.
- The checklist, roles and badge wording are provisional. A legal review may change the fields, which would need a new migration and checklist version.
- Operators judge documents by eye. The system does not check that a document is present, in date or genuine.
- A code proves control of a page on one day. The page can change hands later, before the next check.
- Files already downloaded cannot be taken back.
- If the API process is frozen for minutes while it stores an object, and is then killed before it adds the deletion event again, the object can still stay behind. Its row still names it.
- Evidence of rejected brands stays until BRD-VAL-05 sets a retention period.
- After an owner change, the earlier approval stays in force until an operator withdraws it.
- The local S3 server is not AWS. Permissions, encryption and backups are proven later.
- BRD-VAL-02, 04, 05 and 06, VAL-05, 06, 49, 52, 54, 58 and 59, and TVAL-15, 19 and 23 stay open. This slice authorizes no real activity or data.
- BRD 1.3 and TDD 1.3 are not formally signed off, and Architecture 0.6 cites older versions of them. Approval here accepts them as the baseline for this slice only.

The project developer approved the rules, chunk plan and test seams of revision 3 on 2026-12-31, as business owner or with the founder's agreement. The seams are the domain types and the HTTP API with PostgreSQL. Existing portal and notification tests change only where behavior changed.

Risks of revision 3:

- A brand can add a page that is not its own. Nobody notices unless the real owner also joins, or someone reports it. BRD-VAL-02 and TVAL-23 must settle this before real data.
- After a refusal, an owner can remove the channel and add a different address, which is live at once.

Risks of revision 4:

- A brand can be approved with details that nobody proved. The operator decides whether that is enough, and the badge says so.
- The law may require some documents, such as a food permit for some makers and importers. BRD-VAL-02 and VAL-54 must settle this before real data. A document can become required again with a new checklist version.
- Nothing prompts a recheck. Outdated details stay public until the owner sends a new version or an operator withdraws the approval.
