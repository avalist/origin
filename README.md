# Coffee Collective

Platform foundation for Coffee Collective, alongside the existing static demo.

## Prerequisites

- .NET SDK 11.0.101. `global.json` requires this exact version.
- Node.js 24.24.0.
- Docker, running in Linux container mode. The local database and the integration tests need it.
- Python 3.13 with PyYAML 6.0.3, for the spec registry check only.

## Set up

```shell
dotnet restore
cd src/Frontend
npm ci
npx playwright install chromium
```

On Linux, use `npx playwright install --with-deps chromium` to install the browser's system libraries too. Run `npm ci` again whenever `package-lock.json` changes.

## Check everything

```shell
node tools/verify.mjs
```

This runs the checks that your change can affect and names each one that fails. It compares the working tree, including uncommitted and new files, with the point where the branch left `main`. Stop any running AppHost first, because the browser tests start and stop the local applications.

| Changed | Runs |
| --- | --- |
| Anything | Static demo and spec registry, which take seconds |
| A web app or a package in `src/Frontend` | Lint, format and browser tests, and the types, unit tests and builds of that workspace and those that use it |
| `@origin/api-client`, or shared files in `src/Frontend` | The checks above for the workspaces affected, and the API contract |
| Campaigns, Catalogue, Content, Notification, Operations, Reporting or Seller | Unit and architecture tests, the integration tests of that module, of the modules that use it and of rules that span modules, and the API contract |
| Identity, Audit, `src/BuildingBlocks` or a .NET host | Every .NET test, the API contract and the browser tests |
| `tools/verify.mjs`, package versions, or a file it does not recognise | Everything |

| Option | Effect |
| --- | --- |
| `--list` | Shows what would run, without running it |
| `--all` | Runs every check and every test. This also happens when nothing differs from `main`. |
| `--base <git ref>` | Compares the files and the API contract with another ref |

When a module starts to use another module's contract, event or test helper, add it to `alsoTest` in `tools/verify.mjs`. A module that is missing there runs every .NET test.

To run one part:

| Check | Command | Run in |
| --- | --- | --- |
| .NET build and tests | `dotnet test --configuration Release` | Repository root |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` or `build` | `src/Frontend` |
| Browser tests, with AppHost running | `npm run test:e2e` | `src/Frontend` |
| Spec registry | `python docs/scripts/spec_index.py validate --all` | Repository root |

Release builds treat warnings as errors.

For shorter runs during development, use these from the repository root. The integration tests need Docker.

The rules of the modules' domain types and request validators have unit tests, which need no Docker:

```shell
dotnet test --project tests/Modules.UnitTests/Modules.UnitTests.csproj --configuration Release
```

While writing code, run only the module you are changing, for example Seller:

```shell
dotnet test --project tests/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --configuration Release -- --filter-namespace '*Seller*'
```

At the end of each chunk, skip the slowest groups:

```shell
dotnet test --project tests/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --configuration Release -- --filter-not-trait Category=Smoke Category=Crash
```

This skips Aspire startup (`Smoke`) and worker crash recovery (`Crash`). Remove `Category=Crash` from the filter when changing transactions, the outbox, leases or the worker, and `Category=Smoke` when changing AppHost or migrations. Before opening a PR, run `node tools/verify.mjs`, which chooses the tests for the change.

Derive a test class that needs PostgreSQL from `DatabaseTest`. Each test then has a migrated database to itself while it runs, and test classes run in parallel. [Respawn](https://github.com/jbogard/Respawn) deletes the rows afterwards and the next test uses the same database. It does not undo changes to the schema or permissions, so a test must not make any that affect another test. A test of the migrations themselves uses `DatabaseFixture.CreateEmptyAsync`. Add a collection only if the class shares more than its database:

| Collection | For a class that |
| --- | --- |
| `Collections.Worker` | Runs workers, whose login has a connection limit for the whole server. `OutboxTest` sets it. |
| `Collections.Exclusive` | Changes a database role, stops other connections, replaces the console, or captures metrics or traces in memory |

## Run locally

```shell
dotnet run --project src/Aspire/AppHost
```

This starts PostgreSQL, Mailpit and a file server with an S3 API ([SeaweedFS](https://github.com/seaweedfs/seaweedfs)), applies the migrations, then starts the API, the background worker and the web apps:

| Application | Address |
| --- | --- |
| Storefront | `http://localhost:3000` |
| Brand portal | `http://localhost:3001` |
| System admin | `http://localhost:3002` |
| API | `http://localhost:5018` |

The Aspire dashboard shows every application's state and logs, and links to Mailpit, which catches every email. Nothing is sent outside your computer. The database is kept in the Docker volume `origin-dev-postgres`, uploaded files in `origin-dev-files`, and the generated passwords in `.aspire/secrets/origin-apphost` in your home folder. See [Local data](#local-data). The API reports its status at `/alive` and `/health`, and its documentation is at `/swagger` in Development only.

The dashboard uses the .NET development certificate. If the browser does not trust it, run `dotnet dev-certs https --trust`, or add `--launch-profile http` to the command above.

The storefront calls the API from its server and passes only `/api/v1/public`, for images and links out, and `/api/v1/consumer/providers`, for signing in with a provider, on to it. Each portal proxies `/api` to it.

| Setting of the storefront | Purpose |
| --- | --- |
| `API_HTTP` | Where the API is. Set it for `next build` too, because the build stores it for the paths that are passed on. |
| `STOREFRONT_ORIGIN` | The public address of the storefront, for images in link previews and for the page to return to after signing in. The default is `http://localhost:3000`. |

To run one web app alone, use `npm run dev --workspace @origin/storefront` in `src/Frontend`, with `API_HTTP` set if the API is not on port 5018.

### Local data

With the default Development AppHost running, kept volumes, and public publishing approved locally for all brands, run `node tools/seed-storefront.mjs` from the repository root. It needs local Docker, curl with AWS SigV4 and the installed frontend dependencies. It writes synthetic published data directly to PostgreSQL and the two image buckets, without creating portal accounts. Run it again to add only the shops that are missing, and to give shops that still show an earlier page of the seed the current one. A shop whose page was changed since stays as it is. A conflicting shop address or a shop without all its products stops the import. It also adds approved campaigns to the demo shops, unless some of an earlier run are still running, and one open season with products of five brands, unless another season has one of its days. They need `campaigns` approved locally for all brands, and the tool says so if it is not.

The 11 shops have 25 products each, in two sizes, and one link to buy on the reserved name `example.com`: five shops for coffee, and two each for tea, matcha and craft chocolate. Each shop has its own logo, photos, story and colours, from `tools/seed-shops.mjs` and `tools/seed-shops`. The photos there come from Pexels, as `sources.json` lists. Covers mix cut-outs, packs on solid backgrounds and AI-generated product photos in `tools/seed-photos`. Try [Thai search](http://localhost:3000/products?q=ดอยเช้าแดง), [tea](http://localhost:3000/products?category=tea), [page two of one shop](http://localhost:3000/products?brand=doi-mok&page=2) and [a published shop](http://localhost:3000/ban-tawan-sai). Publication dates span 125 days. Like other local brands, the shops become inactive after 90 days.

To update an existing local seed, run `node tools/seed-storefront.mjs --refresh-images`. This requires all 275 original published covers and unedited drafts. Each run uploads new files and leaves the previous files in local storage.

| To | Do |
| --- | --- |
| Run once with an empty database and no files, and leave the kept ones alone | `dotnet run --project src/Aspire/AppHost -- --Postgres:KeepData=false` |
| Always start empty | Set `Postgres__KeepData` to `false` in `src/Aspire/AppHost/Properties/launchSettings.json` |
| Delete the kept data | Stop AppHost, then `docker volume rm origin-dev-postgres origin-dev-files` |

Tests and `node tools/verify.mjs` always use an empty database and file server of their own. The two volumes and the passwords belong together, because each file belongs to a database row. Delete both volumes or neither, and delete them if the passwords are lost.

Kept data from before storefront content moved into the business database still works, but the migration deletes its storefront drafts and keeps the uploaded images. Such data can also hold an unused `cmsdb` database, which goes away when you delete the kept data.

## Sign in to the admin portal

The admin portal needs an operator account, and only a command on the server can create one. Add it once. It stays until you delete the local data.

With AppHost running, in PowerShell at the repository root:

```powershell
$db = docker ps --filter "name=^postgres-" --format "{{.Names}}"
$port = (docker port $db 5432).Split(':')[-1]
$password = docker exec $db printenv BUSINESS_APP_PASSWORD
$env:ConnectionStrings__businessdb = "Host=127.0.0.1;Port=$port;Database=businessdb;Username=business_app;Password=$password"
dotnet run --project src/Tools/OperatorCli -- add --email operator@example.test --by "your name" --reason "Local development"
```

The command prints a setup code once. It works for 30 minutes. Open `http://localhost:3002/setup`, enter the email and code, add the account to an authenticator app, and choose a password of 12 to 128 characters. Keep the recovery codes.

| Command | Effect |
| --- | --- |
| `add` | Creates an operator and prints a setup code. Brand accounts come only from invitations. |
| `reset` | For an operator or brand account: removes the password, authenticator, recovery codes and sessions, and prints a new setup code |
| `revoke` | For an operator or brand account: ends access on the next request. A revoked email cannot be added or reset again. |

Each command needs `--email`, `--by` and a `--reason` of 10 to 300 characters, and each is audited. Use synthetic accounts only. Five wrong passwords or codes lock an account for 15 minutes.

### Settings

The API and the background worker need the `Operations` settings with the same values. AppHost supplies values for local use.

| Setting | Purpose |
| --- | --- |
| `Operations:Environment` | A name such as `local`. An approval counts only in the environment it was recorded in. |
| `Operations:RecoveryHold` | `off`, `on`, or `except_case_access`, which still lets approved complaint and appeal access through |
| `Operations:RecoveryPeriod` | Any label. Change it after restoring a database, so that earlier approvals and waiting work do not start again by themselves. |
| `Email:Provider` | For the worker: `smtp`, or empty to turn email off |
| `Email:Smtp:*` | `Host`, `Port`, `Tls` (`StartTls` or `Implicit`), `UserName`, `Password`, `SenderAddress` and `SendingHost`. Development accepts only a mail server on the same computer. |
| `Files:Endpoint`, `Files:EvidenceBucket`, `Files:AccessKey` and `Files:SecretKey` | Private file storage with an S3 API, for the API and the worker. Set all four or none. Without them, uploads and downloads answer `files_unavailable` and everything else works. Outside Development the endpoint must use HTTPS. |
| `ProductImages:Endpoint`, `ProductImages:Bucket`, `ProductImages:AccessKey` and `ProductImages:SecretKey` | Private storage for product images, for the API and the worker. The bucket must differ from `Files:EvidenceBucket`, which must also be set. Otherwise product images answer `files_unavailable`. |
| `StorefrontImages:Endpoint`, `StorefrontImages:Bucket`, `StorefrontImages:AccessKey` and `StorefrontImages:SecretKey` | Private storage for storefront images, for the API and the worker. The bucket must differ from `Files:EvidenceBucket` and `ProductImages:Bucket`, which must both be set. Otherwise storefront images answer `files_unavailable`. |
| `Admin:Origin` | The admin portal's origin. Set for Development. Without it, the API refuses every admin request that changes something. |
| `Brand:Origin` | The brand portal's origin, for the API and the worker. AppHost sets it for local use. Without it, the API refuses every brand request that changes something, and invitation emails fail with `brand_origin_missing`. |
| `Storefront:Origin` | The public address of the storefront, for the API, with the same rules as `Brand:Origin`. AppHost sets it for local use. Without it, the brand portal shows the path of a shop without a link, the API refuses every consumer request that changes something, and it does not start if a provider is set up. |
| `ConsumerProviders:{Google, Line, Facebook, Microsoft}:ClientId` and `:ClientSecret` | For the API: the app registered with each provider. Set both or neither. A provider without them is not offered. |
| `ConsumerEmailCodes:Enabled` | Optional, for the API: `true` lets consumers sign in and change their email with a code by email. Off by default. The API does not start with any other value than `true` or `false`. |
| `ConsumerProviders:{name}:Authority` | The address of a simulated provider, accepted only in Development. AppHost sets it for Google, LINE and Microsoft. |
| `BrandInactivity:HideAfterDays` and `BrandInactivity:WarnDaysBefore` | Optional, for the API and the worker, with the same values. After how many full days without a sign-in all products of a brand are hidden (90), and how long before that its owner is warned (14). Neither starts if they are not positive or the warning is not shorter. |
| `DataProtection:CertificatePath` and `DataProtection:CertificatePassword` | A PKCS #12 certificate that encrypts the keys behind sessions and stored authenticator secrets. Outside Development, the API does not start without it. |
| `ForwardedHeaders:KnownProxies` | Addresses of proxies whose forwarded client address is trusted. Leave it unset when there is no proxy. Outside local use it must name the storefront's servers, or all consumers share one limit of 20 attempts a minute. |

If an `Operations` setting is missing or invalid, everything counts as held: no real activity is allowed and no background work starts.

On one machine all requests reach the API from the portal's proxy, so they share the limit of 20 sign-in attempts a minute. Both portals count towards the same limit.

## Invite a brand

The brand portal is for brand owners and their staff. Accounts start from an invitation:

1. In the admin portal, open แบรนด์ from the menu and register the brand. Approve onboarding for it or for everyone (see below), then invite its owner. Confirm the address with the brand first, because anyone who can read that mailbox can use the link.
2. Open the invitation email in Mailpit and follow its link to set up the account with an authenticator app. The link works once and expires.
3. The owner invites staff from the team page and chooses their rights.

To change the owner, invite the new one with a reason. To restore lost access, check the person's identity outside the system, run `reset` with their address and give them the setup code to enter at `http://localhost:3001/setup`.

## Verify a brand

Use synthetic data and files only. Uploads work only in Development, because files are not scanned for malware yet. Onboarding must be approved for the brand (see below).

1. In the brand portal, the owner opens ยืนยันแบรนด์, accepts the seller agreement, fills in each part and submits. Documents are optional, but the owner must confirm the right to use the brand's name, logo and photos. The agreement is a placeholder and can be accepted only in Development.
2. In the admin portal, open รายการรอตรวจสอบ from the menu, or the link in the notice. Approve the version, ask for corrections or reject it. A version without documents can be approved. To get one, ask for corrections. The owner reads the reason and can submit a new version.
3. The owner adds shops and profiles under ช่องทาง. They count at once, unless another brand uses the same address or an earlier review of it never passed. The operator passes or refuses those on the page of the brand, and can put any other channel into review with a reason. A channel in review is hidden. The server never opens an address, and nobody proves who owns the page. Reserved host names such as `.test` are refused, so use `example.com`.

The approval of a brand has no end date. It lasts until an operator withdraws it or approves a later version. Both portals preview what consumers may see.

## Prepare products

Product drafts work only in Development, with synthetic data. The brand must be approved, and onboarding must still be approved for it. Drafts are private.

1. In the admin portal, open คำที่ใช้กับสินค้า to add, rename or retire the terms that brands choose from.
2. In the brand portal, the owner, or staff with the product right, opens สินค้า and creates a draft with a title and an approved category. The category cannot change later.
3. Fill in the details, packs, tastes and images in any order. The page lists what is still missing. A retired term stays on the draft until it is replaced, and the draft is incomplete until then.

## Publish and review products

Publishing makes the current draft a numbered version that never changes. Consumers see it only as described in [Open the public pages](#open-the-public-pages). No product or claims document is checked. Only the latest version of a product counts.

1. In the brand portal, open a complete draft and publish it. The page says whether the version is published or must pass a review first, and why. The draft can always be edited, and changes nothing until it is published again.
2. In the admin portal, open สินค้า from the menu, or the link in the notice. Pass or refuse a version that waits. Passing needs a brand that is approved for the category, and no retired term in the version.
3. Under เผยแพร่แล้ว on the same page, find a published product and put it into review with a reason. It is hidden at once, and no earlier version takes its place.
4. The owner gets an email that there is news. The product page shows the reasons and every earlier version. The brand corrects the draft and publishes it again.

A version goes to review by itself while the brand has no product that ever passed, or when the product's previous version was in review or refused and never passed. Unpublishing does not clear this.

Unpublishing and putting a product into review also work while onboarding is paused. The products page does not open then, so the brand needs the link of the product itself.

### Change a live price or availability

On the page of a published product, change prices and availability under ราคาและสถานะขายที่แสดงอยู่. They take effect at once, without a new version or a review, and the published version keeps its own values. The draft follows where it still had the old value. If someone else changed them first, the save is refused and what you typed stays. Everything else needs a new version.

### Products of inactive brands

When nobody from a brand has used the brand portal for 90 full days, all its products are hidden. The owner gets an email 14 days before and another when it happens, if the brand has a published product. Signing in is not enough to bring them back: the owner, or staff with the product right, confirms on any page about products that the information is still current. Operators see the last active day in the list of brands and on the page of the brand.

To try it locally, set `last_active_on` in `seller.brands` to a day more than 90 days ago.

### Images and earlier versions

An image that was removed from a draft is kept while a version uses it. The migration of R1-FS07 revision 2 cannot be undone. To run earlier code, delete the [local data](#local-data) first.

## Edit a storefront

Storefront drafts work only in Development, with synthetic data. The brand must be approved, and onboarding must still be approved for it. No draft is public.

1. In the brand portal, the owner, or staff with the storefront right, opens หน้าร้าน and chooses one of three templates. The brand's name, its first 12 published products and first 8 live channels are already filled in. Nothing is stored before the first save.
2. Open a part in the list, or press it on the page beside the form, and change its text, pictures or choices. The page shows every change before it is saved, at desktop or phone width. A part can be hidden and keeps its content. A picture is uploaded only after the right to use it is confirmed.
3. Save at any time. The list says what an unfinished part still needs, and customers will not see that part until it is finished. If someone else saved first, the save is refused and what you typed stays on the page.

Changing the template keeps all content, but it can show parts again that were hidden. A product or channel that no longer qualifies stays in the draft, and the page leaves it out and says so.

### Publish a storefront

1. The owner chooses the shop's address once, at the top of หน้าร้าน. It is permanent, so check the spelling. Staff cannot choose it.
2. Press เผยแพร่หน้าร้าน to publish the saved version. This needs `public_publishing`, at least one shown part, and every shown part complete. A version that uses a hidden product or channel is refused.
3. The worker checks that exact version and acknowledges it, or the request fails, after two hours at the latest. The page says which one happened. An earlier published version stays public meanwhile.

A brand cannot take its storefront down. It can publish a smaller version, or ask an operator to hide the page.

## Write updates for followers

1. The owner, or staff with the right หน้าร้านและข่าว (`storefront.manage`), opens ข่าวจากร้าน in the brand portal. The brand must be approved and have a shop address, and `public_publishing` must be allowed.
2. An update is live at once for everybody who follows the brand. It has up to 500 characters of plain text and can name one published product. A brand can write 3 on one day in Bangkok, and deleted ones count.
3. Editing keeps the date and marks the update as edited. Deleting cannot be undone, and also works while the brand cannot write.
4. An operator opens ดูข่าวจากร้าน on the page of the brand to warn about an update or hide it. See [Warn or hide](#warn-or-hide-a-brand-product-storefront-or-update).

Followers also read about new products and products that are back in stock. Nobody writes those. A product is back in stock if it was on sale, had no available size for 24 hours, and has one again, at most once in 7 days. To see it locally, sell a product out, move `off_sale_since` in `catalogue.products` back by a day with SQL, and make it available again.

## Request and review campaigns

Campaigns work only in Development, with synthetic data, and only while `campaigns` is approved for the brand (see below). The home page shows approved ones on their days.

1. In the brand portal, the owner opens แคมเปญ and asks for a Product Launch, a Featured Product, a Brand Spotlight, or a Seasonal Collection while a season takes requests. Only products and storefront images that visitors can see now can be chosen, so `public_publishing` must be approved too. The form shows a preview, and how many campaigns of other brands share the place.
2. In the admin portal, open แคมเปญ from the menu, or the link in the notice. Approve the request, return it with a reason or refuse it with a reason. An approval counts only for the content and the product versions on the page. If one of them changed, close the form and look again.
3. The owner gets an email that there is news, and reads the reason in the portal. A returned request can be changed and sent again. A refused one is over.
4. The owner can take back a waiting request at any time, or an approved one before its first day. It then needs a new approval. Cancelling works until the last day ends.
5. On its days, the home page shows the campaign by random turns with the others of the same place. It is left out while its brand, a product or its image is hidden, or while campaigns are paused, and lost days are never added.
6. A new version of a product hides the campaign until an operator approves it again. Operators get a notice, and find the campaign under ต้องอนุมัติอีกครั้ง. Whoever publishes the version is warned first. A change of price or availability hides nothing.
7. An operator can stop an approved campaign for good, with a reason, before or during its days. This works while campaigns are paused.

A brand has at most 3 campaigns that wait or are approved and not over. While `campaigns` is paused, no campaign is shown, and saving, sending and approving stop. Everything else still works. Set `Campaigns:BookingDays` (60) and `Campaigns:OpenLimit` (3) for the API to change how far ahead a campaign can end and how many a brand can have.

### Prepare a season

A season shows approved products of several brands together on the home page. Seasons can be prepared while campaigns are paused.

1. In the admin portal, open เทศกาล from the menu and create one with a name, a text, 7 to 31 days, the last day for requests and 1 to 10 products. It starts tomorrow at the earliest. No two seasons share a day, and drafts count too.
2. Press เปิดรับคำขอ. Each brand can now ask to join with one product, until the last day for requests. A season that was opened once cannot be deleted.
3. Approve the requests under แคมเปญ, also while the season runs. The page of the season links to them. From the first approval on, the days of the season cannot change. A full season still takes requests, which wait until a place is free.
4. Press ปิดรับคำขอ to end new requests early. Approved products are still shown, and the season can be opened again until the last day for requests.

## Open the public pages

| Page | Address on the storefront | Shown while |
| --- | --- | --- |
| Home | `/` | Always. The stage at the top shows one product for each of the last seven days, by the day it was first published, and a link to `/new-releases` if there is none. Local demo products leave the stage a week after seeding. The row of newest products is left out if there are none or the API fails. The places with the label สปอนเซอร์ show approved campaigns: a launch takes the place of the normal product of its first day, a featured product stands beside its taste, and one brand has the spotlight. On its days, a season shows all its approved products together. Each opening picks again, and puts the products of the season in a new order. A place without a campaign is left out, and so are all of them if the API does not answer in 3 seconds. |
| For brands | `/for-brands` | Always. It explains what brands can ask for. |
| Product list and search | `/products` | Always. It lists the products whose own page is shown and that have a size that is not discontinued. |
| Brands | `/brands` | Always. The brands with a product on `/products`, by name, 12 on a page. `?category=` keeps those of one category. A brand without an open shop leads to its products. |
| New releases | `/new-releases` | Always. The same products, if they were first published in the last 90 days. |
| Shop | `/{address}` | The brand is approved and not hidden, `public_publishing` is approved, and a published storefront is not hidden |
| Product | `/{address}/products/{product ID}` | The same for the brand, and the product is published and not hidden. The storefront does not matter. |

Everything else gets the same 404 page. If the API fails, every page except the home page has status 500 and shows no facts. A product page leaves out related products if only those fail. Open a shop from `/brands`, from one of its products, by its address or with ดูหน้าร้าน in the brand portal. All pages ask search engines not to index them.

Links to a brand's channel go through `/api/v1/public/…/visit`, which checks everything again and then redirects. If the channel is no longer allowed, the visitor comes back to the page with a message.

### Change the words that a search knows

A search finds terms by their Thai label and English code, and by the words in `catalogue.search_words`. Add or remove rows of that table in a migration. A term that an operator adds later has no such words until then. The function `catalogue.search_form` removes what does not count, such as tone marks and capital letters. After changing it, create the generated columns `search_title` and `search_notes` again in the same migration.

## Sign in as a consumer

Opening an account works only while `consumer_accounts` is approved (see below). Use synthetic data only.

1. Open `http://localhost:3000/sign-in` and press LINE, Google or Microsoft. AppHost runs a simulated provider for them ([mock-oauth2-server](https://github.com/navikt/mock-oauth2-server)), which takes any user ID. The same ID is the same person. To send a confirmed email, add claims such as `{"email":"a@example.test","email_verified":true}` for Google, or `"xms_edov":true` instead for Microsoft. An email of LINE is never used.
2. Nothing is opened or connected before you press the button on the page after it.

Facebook is missing locally, because the simulated provider accepts an access token only in a header. The integration tests cover it with a server of their own.

Codes by email are off. To try them, set the environment variable `ConsumerEmailCodes__Enabled` to `true` in the terminal before you start AppHost. Then enter an email on `/sign-in` and read the code in Mailpit. The worker sends it. One code signs in, and opens the account if there is none.

| Page | Use |
| --- | --- |
| `/sign-in` | Sign in, or confirm who you are when signed in already |
| `/account` | The email, the providers, and signing out here or on all devices |
| `/account/email` | Add or change the email, with a code to the new address. The earlier one is told. Leads to `/account` while codes are off. |
| `/account/delete` | Delete the account for good. Favorites, follows and the record of which brands the consumer engaged with follow within a minute. |
| `/following` | What followed brands did in the last 90 days: new products, products back in stock, and updates |
| `/following/brands`, `/favorites` | Followed brands and saved products. The buttons to add one are on the pages of a product and a shop. |
| `/privacy` | A draft of the privacy notice |

Changing the email or a provider and deleting the account need a sign-in of the last 15 minutes. With codes on, one address gets at most 5 an hour and 10 a day. Safari refuses the cookies on `http://localhost`, so signing in works there only over HTTPS.

## Warn or hide a brand, product, storefront or update

1. In the admin portal, open the brand, or the product under สินค้า, and go to มาตรการ. For an update, open ดูข่าวจากร้าน there. Choose an action, then give a reason for the owner and an evidence note for operators only.
2. A warning hides nothing. The other actions hide their target from the next request on, and work while onboarding or publishing is paused. Suspending and terminating a brand have the same effect.
3. Only an operator can end an action, with a reason, on the same page. Each action stands alone, so something with a second active action stays hidden.
4. The owner gets an email that there is news, and reads the actions on the home page of the brand portal. Staff see only that the product, storefront or update is hidden.

ดูหน้าร้านที่เผยแพร่ on the brand's page shows the acknowledged storefront, also while it is hidden.

## Approve and pause activities

A real activity, such as publishing, works only with a current approval. In the admin portal, open ควบคุมกิจกรรม from the menu to approve, pause, reopen or revoke one, for everyone or for one brand. An approval of either is enough, and a pause of either stops the activity. To stop one brand while everyone is approved, pause that brand. The portal records what the operator enters about the founder's authorization and cannot verify it. Pausing and reopening send a notice and an email to every active operator.

The home page shows what needs attention. The other pages under ดูแลระบบ in the menu are:

| Page | Use |
| --- | --- |
| การแจ้งเตือน | Read your notices and mark them as read |
| งานที่ล้มเหลว | Find failed background work and replay one item with a reason. Follow the [runbook](ops/alerts/failed-background-work.md) first. |
| บันทึกการตรวจสอบ | Filter the audit records. Each read is audited too. |

## Change a web app

Inside an app's `src`, `app` holds the shell and routes, `features` holds one folder per feature, and `shared` holds code that features share. Lint blocks imports between features, from `shared` into a feature, and between apps. Call the API only through `@origin/api-client`. Interface text is Thai, and colours, type and corners come from `@origin/ui`, which follows [DESIGN.md](DESIGN.md).

The storefront must work without JavaScript. Get its API client from `getApi()` in a server component, which fetches for each request and never caches. Do not put main content behind `loading.tsx` or Suspense, because streamed content stays hidden without JavaScript.

A shop or product can be hidden at any moment, and the next request must get the 404 page. So the public pages use no cache, plain `<a>` instead of `next/link`, and `<img>` instead of `next/image`. Load a page and its metadata with one call through React `cache()`, because the API counts each answer as a view. No automated test covers this. After changing a public route, `next.config.ts` or the Next.js version, repeat checks M2, M3 and M7 of [R1-FS12](docs/specs/slice-r1-fs12.md#7-verification) and M3 of [R1-FS13](docs/specs/slice-r1-fs13.md#8-verification).

## Change the API

Business endpoints live under `/api/v1`, and those for brands under `/api/v1/brand`. An endpoint needs a signed-in session of its area unless it says `AllowAnonymous`. For operators, `RequirePermission` names the permission it needs. For brands, use `RequireBrandMember`, `RequireBrandOwner` or `RequireBrandRight`, and filter every query by `IBrandContext.BrandId`. For consumers, under `/api/v1/consumer`, use `RequireConsumer`. The API defines the contract, and the TypeScript types are generated from it. Run these in `src/Frontend`:

| Command | Purpose |
| --- | --- |
| `npm run api:update` | Regenerates the OpenAPI snapshot and TypeScript types. Commit both. |
| `npm run api:check` | Fails if the API, snapshot or types differ |
| `npm run api:compat -- --base main` | Fails if the API breaks the contract committed at that Git ref |

Every failure is an RFC 9457 problem with a stable `code` and a `traceId`. Return a `Result` and call `ToHttpResult`. Give each validation rule its own `WithErrorCode` and `WithMessage`, and never put submitted values in a message. Give optional request parameters a `= null` default, or they are exported as required.

An endpoint for a real activity also needs `RequireActivity`. If the brand is known only inside the handler, call `IActivityGate` there.

Before showing or allowing anything that needs an approved brand, ask `IVerifiedBrands` each time. It gives the public facts, with the approved categories and roles, or nothing. A suspended or terminated brand gives nothing.

## Change the storefront content

The Content module keeps each saved version as JSONB, and `src/Modules/Content/Domain/StorefrontContent.cs` holds its rules. Saved versions stay readable for good:

- Never delete a field or block type. Refuse it on save and keep reading it.
- Add only optional fields, and deploy what reads them before what writes them.
- Do not change how the content hash is made, because every read checks it.

`@origin/storefront-view` renders a storefront for the live page of the editor and for the public shop page. Keep it free of browser-only code, because the public storefront uses it on the server. Its palettes must match [DESIGN.md](DESIGN.md). It also holds the places that brands pay for: the launch of one day, the featured product, the brand spotlight and the season. A page that shows them imports `campaigns.css` of the package after its `styles.css`. Both portals preview a campaign with `CampaignPreview`.

The templates are in the brand portal, in `features/storefront/content-values.ts`. The API knows only their codes, which are permanent. The editor sends the page to `storefront-frame.html`, which reads nothing itself, so that the styles of the portal do not reach it. The admin portal has a page with the same name for reading a published storefront and for the preview of a campaign. The sample photos in `public/samples` are stock photos. Replace them before launch.

## Store private files

Use `IPrivateFileStore`, which only the module that owns the data calls. Save the row before the object, so that an interrupted upload can be found, and delete objects from an outbox handler. Read uploads and send downloads with `PrivateFileHttp`, after checking who asks. `UploadEvidence` and `DeleteEvidence` in `Seller` are the working example. Never log keys or names of files.

## Change the seller agreement

Never edit a released text. Add `agreement-<number>.txt` to `src/Modules/Seller/Agreements`, and its date and SHA-256 fingerprint to `AgreementVersions`. A unit test fails if they differ. Owners must accept a new version before their next submission or approval.

## Add background work

1. Implement `IIntegrationEvent` with a stable, versioned type name, and carry IDs instead of personal data.
2. Map the tables with `MapOutbox` in the module's `DbContext`, register it with `AddOutbox`, and add a migration.
3. Implement `IEventHandler` and register it with `AddEventHandler` and a stable name. It can run more than once and in any order.

`Notification` is a working example. After changing leases, retries or receipts, run the outbox tests with `--filter-namespace '*Outbox*'`.

## Count what visitors do

Call `IMarketingCounts` within the visitor's request, after every check for showing the brand or product. The `Reporting` module adds the facts up per brand and day, and remembers until 30 days after the month which signed-in consumers engaged with which brand. It counts only while the stage control `visitor_events` is approved, and it leaves out bots and prefetches, so forward the visitor's `User-Agent` and prefetch headers.

A failure never reaches the visitor. The metric `origin.marketing.failures` counts it, with the label `step`:

| Step | Meaning |
| --- | --- |
| `gate` | The stage control did not answer in time, so one fact was not counted |
| `pair` | One fact was counted, but not which consumer engaged with the brand |
| `save` | One attempt to save totals failed and will be repeated |
| `lost` | The number of counts that were given up, also at shutdown |

After restoring a database, replay the waiting `reporting.month_due.v1` events, or the pairs of those months stay. You can replay them at any time, because a month that is not due yet waits again.

## Add a migration

```shell
dotnet tool restore
dotnet ef migrations add <Name> --project src/Modules/<Module> -o Infrastructure/Persistence/Migrations
```

Only MigrationService applies these. The database logins of the API and the worker cannot change the schema.

## Static demo

```shell
node tools/build.mjs
```

This rewrites the pages in `site/`. Set `OUT` to write them to another directory.

## Layout

| Path | Contents |
| --- | --- |
| `src/BuildingBlocks` | Shared domain, result, messaging, HTTP, security, auditing, outbox, private file, stage control, module and persistence types |
| `src/Modules` | Business modules. A module never references another module. |
| `src/Web/WebApi` | API host |
| `src/Tools/OperatorCli` | Server command that adds operators, and resets and revokes accounts |
| `src/Frontend/packages/api-client` | OpenAPI snapshot, generated types and the typed fetch client |
| `src/Frontend/packages/ui` | Design tokens and shared components |
| `src/Frontend/packages/account` | Sign-in and account setup screens of both portals |
| `src/Frontend/packages/storefront-view` | Shows a brand's storefront, in the editor and on the public shop page, and the places for campaigns |
| `src/Frontend/apps/storefront` | Next.js storefront for customers |
| `src/Frontend/apps/roaster-portal` | Portal for brand owners and staff (`@origin/roaster-portal`) |
| `src/Frontend/apps/system-admin` | Portal for platform administrators |
| `src/Frontend/e2e` | Browser smoke tests |
| `src/Aspire/AppHost` | Local orchestration, the file server and the database role script |
| `src/Aspire/BackgroundJobs` | Background worker, which handles outbox events |
| `src/Aspire/MigrationService` | Applies every module's migrations once, then exits |
| `src/Aspire/ServiceDefaults` | Telemetry, health checks and HTTP resilience for .NET hosts |
| `tests` | Automated tests, including architecture rules |
| `ops/alerts` | Alert rules and runbooks |
| `site`, `tools` | Static demo and its generator, and `tools/verify.mjs` |
| `docs` | Product, architecture and delivery documents |

Package versions live in `Directory.Packages.props` and `src/Frontend/package-lock.json`. The current specifications are [R1-FS01](docs/specs/slice-r1-fs01.md) for the platform, [R1-FS02](docs/specs/slice-r1-fs02.md) for operator access and audit, [R1-FS03](docs/specs/slice-r1-fs03.md) for stage controls, background work and notices, [R1-FS04](docs/specs/slice-r1-fs04.md) for brand onboarding and team access, [R1-FS05](docs/specs/slice-r1-fs05.md) for brand verification and channels, [R1-FS06](docs/specs/slice-r1-fs06.md) for product terms and drafts, [R1-FS07](docs/specs/slice-r1-fs07.md) for product publishing and review, [R1-FS08](docs/specs/slice-r1-fs08.md) for storefront editing, [R1-FS09](docs/specs/slice-r1-fs09.md) for hiding brands, products and storefronts, and for public images, [R1-FS10](docs/specs/slice-r1-fs10.md) for inactive brands and live prices, [R1-FS12](docs/specs/slice-r1-fs12.md) for the public shop and product pages, [R1-FS13](docs/specs/slice-r1-fs13.md) for search, related products and new releases, [R1-FS15](docs/specs/slice-r1-fs15.md) for consumer accounts, [R1-FS16](docs/specs/slice-r1-fs16.md) for favorites, follows, updates and the feed, [R2-FS01](docs/specs/slice-r2-fs01.md) for campaign requests and approval, [R2-FS02](docs/specs/slice-r2-fs02.md) for campaigns on the home page, and [R2-FS03](docs/specs/slice-r2-fs03.md) for seasons.
