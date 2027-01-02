# Core rules

## Project context and terminology

Coffee Collective is a Thai-first discovery and marketing platform for independent coffee, tea, matcha and craft chocolate brands. R1 is Discovery Foundation, R2 is the free Marketing Pilot, and R3 is the Paid Membership Pilot. The repository contains the platform foundation, with operator sign-in and its audit trail, consumer accounts with sign-in by provider, and by email code if that is turned on, stage controls, background work and operator notices, brand registration, invitations and team access, brand verification with private evidence and external channels, product terms, drafts, publishing and review, storefront editing and publishing, public shop and product pages with links to the brand's channels, search, filters, new releases and related products of all brands, warnings and hiding by operators, hiding for inactive brands, live price and availability, campaign requests, their approval, seasons that brands join, and their places on the home page in the Campaigns module, and a static coffee demo with sample roasters, reviews and browser-local carts. Use [DESIGN.md](../DESIGN.md) for the visual system of both.

## Shared business rules

| Rule ID | Shared rule | Source |
| --- | --- | --- |
| PD-04 | Purchases go through the brand's own external channel. Owners add channels without an operator, and some are reviewed. Never call one verified. Merchandise checkout, orders, payments and fulfillment are deferred. | [Product 0.7 §§3, 7, 9](PRODUCT.md), BR-R1-06 in [BRD 1.3](BRD.md) |
| PD-09 | Keep organic relevance independent of payment. Clearly label sponsored placement when campaigns are enabled. | [Product 0.7 §§4, 9](PRODUCT.md) |
| PD-15, PD-16 | An operator approves every campaign. Approved ones share a place by random turns, and no day is reserved. Only the owner asks for one, and a brand has at most 3 that wait or are approved and not over. It stays off in real use until L3-M. Decided 2027-01-01. | [Release 2 campaign stories](plans/release-2-business-stories.md), [Product 0.7 §5](PRODUCT.md) |
| PD-10 | Consumer access is free throughout the MVP. | [Product 0.7 §3](PRODUCT.md) |
| PD-22 | Invite brands for onboarding, and approve brands and campaigns before they appear. An approved brand publishes its own listings. A listing in review is hidden until it passes. Decided 2026-12-31. [R1-FS07 §3](specs/slice-r1-fs07.md) has the rules. | [Product 0.7 §§7, 9, 11](PRODUCT.md), BR-R1-12 in [BRD 1.3](BRD.md) |
| BR-05 | Keep complaint and remedy outcomes separate, with traceable decisions and controlled evidence access. | [Product 0.7 §§2, 9](PRODUCT.md) |
| BR-06 | Preserve complaint access across membership changes. | [Product 0.7 §§5, 9](PRODUCT.md) |
| PD-26 | Count outbound clicks as purchase intent. Measure monthly qualified engagement as distinct pairs of a signed-in consumer and a brand. Guests get no identifier and are only in the totals. Decided 2026-12-31. | [BRD 1.3 §6](BRD.md), [TDD 1.3 §8](TDD.md) |

## Architecture, security and integration constraints

| Rule ID | Shared constraint | Source |
| --- | --- | --- |
| AP-D01 | Keep business authority in a modular monolith. Use one business database per environment. Storefront content is versioned JSONB in the `content` schema, without a separate CMS (decided 2026-12-30). | [Architecture 0.6 §§1.2, 2, 3.1](ARCHITECTURE.md) |
| TDD-PD01 | Use shared relational catalogue fields, typed category attributes and allowlisted query projections. | [TDD 1.3 §§2, 4.2](TDD.md) |
| AP-D08 | Use current authoritative eligibility and exact approved revision across public surfaces, including governed media. Recheck restrictions, freshness and stage approval at the serving boundary. | [TDD 1.3 §§4.3, 5, 13.5](TDD.md) |
| TDD-PD03 | Separate private evidence from public media. Keep governed media behind current eligibility checks, with no direct origin or cache bypass. | [TDD 1.3 §§4.4, 5, 7](TDD.md) |
| SR-PD03 | Recovery starts with public and sensitive capabilities held closed until reconciliation and authorized reopening. | [TDD 1.3 §9.3](TDD.md) |
| SR-PD04 | Use synthetic data for internal checks. Require explicit stage approval for real onboarding, public capabilities and later paid activation. | [BRD 1.3 §10.1](BRD.md), [TDD 1.3 §13.5](TDD.md) |

## Engineering conventions and verification

- The backend is a modular monolith on ASP.NET Core and .NET 11. Business code lives in `src/Modules`, one project per module, composed through `IModule`. Modules never reference each other, and each owns its PostgreSQL schema, internal DbContext and migrations. Only MigrationService applies them. Neither the API nor the worker can change a schema. Architecture tests enforce the module boundaries.
- Business endpoints live under `/api/v1`. Every failure is an RFC 9457 problem with a stable `code` and a `traceId`, and never contains submitted values or internal details.
- A use case is a folder under `Features` with its command or query, validator, handler and endpoint, dispatched through `ISender`. Domain errors live in `Domain`.
- API endpoints deny access unless they are explicitly anonymous. Operator endpoints name a permission. Brand endpoints, under `/api/v1/brand`, require membership, ownership or a right. The server reads the session, account and role or membership on every request. In the operator and brand areas, requests that change something need a CSRF token and an allowed origin.
- The operator, brand and consumer areas have separate session cookies and origins, and a session works only in its own area. Every brand account uses an authenticator.
- The consumer area, `/api/v1/consumer`, checks that `Origin` is the storefront's and asks for no CSRF token. Its cookies use `SameSite=Lax`, because a `Strict` one is missing on the way back from a provider. So no GET there may change an account. Its endpoints use `RequireConsumer`.
- Consumers have accounts and sessions of their own, apart from operators and brands, also with the same email. An account holds a confirmed email, connected providers and nothing else about the person. A provider account is known by the provider's user ID, never by its email. Returning from a provider never opens or connects anything: the person presses a button.
- Codes by email are off unless `ConsumerEmailCodes:Enabled` is `true`, for signing in and for changing the email. An email is a way in only while they are on. While they are off, the last provider of an account cannot be disconnected. The pages read this from the API and have no setting of their own.
- Ask `IConsumerContext` who the signed-in consumer is. It also counts as use of the session, so public pages ask only once they know that the page is shown.
- Consumer actions are counted in `origin.consumer.accounts` and never audited, because audit records cannot be deleted.
- Every module that stores something about a consumer handles `identity.consumer_deleted.v1` and deletes it.
- While `consumer_accounts` is not allowed, signing in to an existing account, signing out, disconnecting a provider and deleting the account still work. Opening an account, adding or changing the email, and connecting a provider stop.
- Brand-owned data carries the brand ID in its keys and references, and handlers filter it by `IBrandContext.BrandId`. Another brand's ID gets the same answer as an unknown one.
- A change that must be audited appends its record in the same transaction. The API's database role can add and read audit records, never alter them.
- A real activity asks `IActivityGate` just before it acts, and never caches the answer: endpoints through `RequireActivity`, or the handler when it concerns one brand, and jobs before each effect. The gate already checks approval, environment, pause and recovery hold, so a feature never checks those itself.
- Use the module's outbox only for work that must survive a crash, such as email, file deletion or storefront publication. Save the event in the same transaction as the change. An event carries IDs, never personal data. A handler tolerates repeats and any order, leaves its changes unsaved so that they are saved with the receipt, and checks its lease before an external call. The shared outbox code does the rest.
- Ask `IVerifiedBrands` whether a brand is approved, for which categories and roles, and for its public facts. An approval has no end date, but an operator can withdraw it at any moment, so never cache the answer or use what an operator entered at registration. It approves no product or campaign, and does not mean that the seller's identity, location or documents were checked.
- Private files are stored only through `IPrivateFileStore`. The API sends their bytes after checking the caller, and no storage address or key reaches a browser. The row is saved before the object, and an outbox handler deletes objects. Uploads are refused outside Development until malware scanning exists.
- Only the latest version of a listing counts, and only while its status is `published` and `IVerifiedBrands` covers the category. Other modules ask `IPublishedProducts` each time. A version in review is hidden and no earlier one takes its place. `published` alone never allows showing a version in public.
- The live price and availability of the latest published version are the only public facts outside a version. They change at once, without a review, and are read together with that exact version. `revision_variants` keeps what was published. Every change is in the audit records as `listing.offer_changed`.
- A brand is inactive after 90 full days in Bangkok time without a signed-in day in the brand portal. `IRestrictions` then sets `HidesAllProducts`, and `IPublishedProducts` returns nothing for it. This follows from the date on every read, never from a job, event or search index. Only a confirmation by someone with `products.manage` ends it, and that never passes a review or lifts an operator's action.
- A channel counts while it is `live` and the brand's approval counts. `IVerifiedBrands` returns only those. No text calls a channel checked or verified, also after it passed a review.
- An open review ends only by passing. Publishing again, unpublishing, or removing and adding a channel does not clear it.
- Every change to a product draft or its images takes the draft lock, and so do publishing, unpublishing and reviewing. An image that any version uses is detached from the draft, and its bytes are never deleted by that.
- Every storefront save records a new version. Read only recorded versions, by brand and ID, through `StorefrontVersion.Read()`, which checks the hash. Never delete a content field or block type: refuse it on save and keep reading it.
- An acknowledged storefront version is a candidate, never permission to show it. A restriction does not clear it. The bytes behind a storefront image ID never change, and those of an image in a requested version are kept.
- Only an operator lifts an enforcement action. Nothing that a brand does, and no review or approval, shows a hidden brand, product or storefront again. `IVerifiedBrands` leaves out a hidden brand, and `IPublishedProducts` a hidden product. Whatever shows a storefront also asks `IRestrictions` and stops while `HidesStorefront` is true. Ask on every request and never cache the answer. The owner never sees the evidence note or who acted.
- A campaign reserves nothing. Approved campaigns of the same place and day share it by random turns, a brand first and then one of its campaigns, so no count of them is a limit and no text promises how often one is shown. Only a season has a limit, as the next rule says.
- No two seasons share a day, in any state. The days of a season are fixed from the first approval on, also if that campaign ends. A season allows a limited number of approved products, and all that can be shown are shown together. A campaign for a season has no days of its own: it takes them from the season when it is approved and gives them up when the owner takes it back. Every approval of one locks the season before the campaign. Closing a season only ends new requests, and seasons never ask `IActivityGate`.
- The approval of a campaign is tied to its content and to the exact version of each product that the operator saw. It is given up when the owner takes the campaign back. A new version of a product hides the campaign until an operator approves it again. `catalogue.listing_published.v1` only informs operators and never shows or hides anything. Whether an approved campaign is upcoming, running or ended follows from the date in Bangkok on every read, never from a job.
- Only an operator can stop an approved campaign for good (`stopped`), with a reason that the owner reads. The owner can cancel it. Neither comes back without a new request.
- Saving, sending and approving a campaign, also again, ask `IActivityGate` for `campaigns`. Reading, deleting a draft, taking back, cancelling, returning, refusing and stopping do not, so that a pause never traps a brand.
- Whoever shows a campaign, or says whether it can be shown, asks `ShownParts` and `CampaignProblem.Find` in the Campaigns module on every request and never caches the answer. They are the only place for this rule, which the home page, both portals and the list of outdated campaigns share. The home page shows only approved campaigns from `GET /public/campaigns`, and no made-up ones. A campaign is shown if it is `approved`, today is one of its days, the gate allows `campaigns` for the brand, its brand, products and image can be shown now, and each product still has the approved version.
- The address of a shop is `/{slug}`. The owner chooses the slug once. It never changes and is never given to another brand. A slug only finds the brand and never allows showing it. Ask `IShopAddresses`.
- A public page or link out checks in this order: the brand of the slug, `IActivityGate`, `IVerifiedBrands`, then `IPublishedProducts` for a product or `IPublicStorefronts` for a storefront. A product is read from exactly the version that `IPublishedProducts` returned. Every refusal is `page_unknown`, so that hidden and unknown look the same.
- Ask `DiscoverableProducts` in the Catalogue module for anything that lists, counts or suggests products of several brands. It is the only place that decides which ones can be listed. Ask for every request and never cache the answer.
- `products.first_published_at` is the moment when a version of the product first became `published`. It never changes, not by edits, new versions, taking down, hiding or showing again.
- The words that a search knows besides labels and codes are rows in `catalogue.search_words`. Only a migration changes them.
- What visitors search for is never stored, counted or logged, and never appears in traces, page titles or metadata. It is in the address, so keep the address of `/products` out of every output too.
- Public pages, answers and images are never cached, not even by the storefront or the browser. Resolve TSP-04 (#92) before adding any cache.
- Links to a brand's channel go only through the visit routes. They take IDs, never an address, check everything again and redirect to the stored address. A refused visit returns to our own page. Show the notice about buying outside Coffee Collective beside every such link.
- Public images are served only by the routes under `/api/v1/public`, which check the gate, the brand, the restrictions and the exact public version before each file. Every refusal is the same 404, and no response may be cached or name the storage.
- The content of submitted and published versions, decisions on a brand and agreement acceptances are never changed or deleted. A listing keeps its latest decision on the version, and the audit records keep that earlier ones happened. A released agreement text is never edited.
- Count what visitors do only through `IMarketingCounts`. Call it after every check for showing the brand or product, and after a favorite or follow is saved. Never store or log who did what, also not in an event. Counting never fails or changes a request. Which consumer engaged with which brand lives only in `reporting.pairs`, until the month closes.
- Only `Origin.BackgroundJobs` runs background work, with its own database login. The one exception is that the API saves its own marketing totals every 2 seconds, because they exist only in its memory. Missing or invalid `Operations` settings stop all real activity and background work.
- Logs, traces, metrics and console output never contain submitted values, secrets or database error messages.
- The API defines the contract. After changing it, run `npm run api:update` and commit the OpenAPI snapshot and TypeScript types. Web apps call the API only through `@origin/api-client`.
- `src/Frontend` is an npm workspace with the Next.js storefront, two React/Vite portals, `@origin/api-client`, `@origin/ui`, `@origin/account` and `@origin/storefront-view`. Lint blocks imports between apps and between features. The storefront must work without JavaScript. Its private pages send forms to route handlers through `answerForm` and never use server actions, which could show a private page again after signing out. Web apps make no role or permission decisions.
- Portal tests render the whole `<App />` and replace only the API, with `fake-api.ts`.
- Local runs keep their database and files. Anything that starts AppHost for a test passes `--Postgres:KeepData=false`, so that it never touches the developer's data.
- Pin exact versions in `global.json`, `Directory.Packages.props` and `src/Frontend/package-lock.json`. [R1-FS01](specs/slice-r1-fs01.md) records the accepted versions and the .NET upgrade dates.
- Run `node tools/verify.mjs` before handing off a change. It runs the checks that the change can affect, and `--all` runs every check. It is the only quality gate until CI exists. The [README](../README.md) lists the commands for setup, local running and single checks.
- The demo uses dependency-free Node.js generation in `tools/build.mjs`, catalogue and trust fixtures under `tools/`, and browser HTML, CSS and JavaScript under `site/`. Run `node tools/build.mjs` to regenerate pages and data. Set `OUT` to a scratch directory for a build check, and serve `site/` over HTTP for browser checks.
- Use `node --check <file>` for JavaScript syntax checks and `python docs/scripts/spec_index.py validate --all` for registry validation. The registry helper requires Python 3 and PyYAML. The repository has no CI workflow.

## Pilot limits

The controls above are built and stay on. Until the pilot ends, reuse them and do not extend them. Going past a limit needs an approved spec that names the need.

- **Activity gate and stage approval** — Approve a whole activity by default. Record an approval or pause for one brand only to restrict that brand further. It never allows what the whole activity does not. Add an `Activity` only when a slice brings a new kind of real activity.
- **Recovery** — Leave `RecoveryHold` at `off` and `RecoveryPeriod` unchanged in normal operation. Set the hold and change the period only when a database is restored. Build no further recovery automation or screens.
- **Versions and hashes** — Keep the recorded versions and hashes that exist. Add none to other data: use an ordinary row, with an audit record where one is required.
- **Outbox** — Work that the user can simply retry runs in the request, without an event. Add no second queue, scheduler or worker.
- **Database permissions** — Keep the three logins: migrator, API and worker. Add no login per module or feature. Revoke update or delete only on tables whose records must never change.

## Tracker and workflow configuration

See the project profile in [AGENTS.md](../AGENTS.md) and the [spec registry contract](specs/README.md). The registry uses actual tracker work-item IDs; the R1 plan's proposed identifiers stay in the planning document until confirmed and mapped.

## Source baseline

- [Product 0.7](PRODUCT.md) and [Architecture 0.6](ARCHITECTURE.md) record founder-confirmed direction. [BRD 1.3](BRD.md) and [TDD 1.3](TDD.md) record detailed R1 drafts. Formal sign-off, evidence closure, implementation and launch approval remain pending.
- The current demo's carts and sample reviews describe implemented demo behavior. Production direction defers those capabilities. The architecture document still cites BRD/TDD 1.1 and an earlier plan baseline in its scope summary, while [R1 plan 2.1](Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) explicitly traces to BRD/TDD 1.3. Reconcile those source references with the owners before approving affected specifications.
