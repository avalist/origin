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
| `apps/cms` | The checks above for the CMS, the Content tests and the AppHost test |
| Catalogue, Content, Notification, Operations or Seller | Unit and architecture tests, the integration tests of that module, of the modules that use it and of rules that span modules, and the API contract |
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

The Content tests run the production build of the CMS, and fail if it is missing or older than its sources. `verify.mjs` builds it. Before you run .NET tests yourself, and after each change to the CMS, run this in `src/Frontend`:

```shell
npm run build --workspace @origin/cms
```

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

This starts PostgreSQL, Mailpit and a file server with an S3 API ([SeaweedFS](https://github.com/seaweedfs/seaweedfs)), applies the migrations, then starts the API, the background worker, the CMS and the web apps:

| Application | Address |
| --- | --- |
| Storefront | `http://localhost:3000` |
| Brand portal | `http://localhost:3001` |
| System admin | `http://localhost:3002` |
| API | `http://localhost:5018` |
| CMS, for the API and the worker only | `http://localhost:3003` |

The Aspire dashboard shows every application's state and logs, and links to Mailpit, which catches every email. Nothing is sent outside your computer. The database is kept in the Docker volume `origin-dev-postgres`, uploaded files in `origin-dev-files`, and the generated passwords in `.aspire/secrets/origin-apphost` in your home folder. See [Local data](#local-data). The API reports its status at `/alive` and `/health`, and its documentation is at `/swagger` in Development only.

The dashboard uses the .NET development certificate. If the browser does not trust it, run `dotnet dev-certs https --trust`, or add `--launch-profile http` to the command above.

The storefront calls the API from its server, and each portal proxies `/api` to it. The CMS has no pages and no sign-in. Without its key it answers only `/health`. Everything except storefront editing works while it is down.

To run one web app alone, use `npm run dev --workspace @origin/storefront` in `src/Frontend`, with `API_HTTP` set if the API is not on port 5018.

### Local data

| To | Do |
| --- | --- |
| Run once with an empty database and no files, and leave the kept ones alone | `dotnet run --project src/Aspire/AppHost -- --Postgres:KeepData=false` |
| Always start empty | Set `Postgres__KeepData` to `false` in `src/Aspire/AppHost/Properties/launchSettings.json` |
| Delete the kept data | Stop AppHost, then `docker volume rm origin-dev-postgres origin-dev-files` |

Tests and `node tools/verify.mjs` always use an empty database and file server of their own. The two volumes and the passwords belong together, because each file belongs to a database row. Delete both volumes or neither, and delete them if the passwords are lost.

Local data from before R1-FS08 has no database logins for the CMS, because they are created only in an empty database. `cms-migrations` then fails and storefront editing answers `cms_unavailable`. Delete the kept data once. This also deletes your local accounts, brands and files.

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
| `Cms:Endpoint` and `Cms:Key` | Address and key of the CMS, for the API and the worker. Set both or neither. Without them, storefront editing answers `cms_unavailable` and everything else works. Outside Development the endpoint must use HTTPS. |
| `Admin:Origin` | The admin portal's origin. Set for Development. Without it, the API refuses every admin request that changes something. |
| `Brand:Origin` | The brand portal's origin, for the API and the worker. AppHost sets it for local use. Without it, the API refuses every brand request that changes something, and invitation emails fail with `brand_origin_missing`. |
| `DataProtection:CertificatePath` and `DataProtection:CertificatePassword` | A PKCS #12 certificate that encrypts the keys behind sessions and stored authenticator secrets. Outside Development, the API does not start without it. |
| `ForwardedHeaders:KnownProxies` | Addresses of proxies whose forwarded client address is trusted. Leave it unset when there is no proxy. |

The CMS reads environment variables:

| Variable | Purpose |
| --- | --- |
| `CMS_KEY` | The key that the API and the worker send, at least 32 characters |
| `CMS_KEY_NEXT` | Optional second key that is accepted too. To replace a key without downtime, set the new one here, change `Cms:Key` in the API and the worker, then move it to `CMS_KEY` and clear this one. |
| `PAYLOAD_SECRET` | Payload's own secret, at least 32 characters |
| `PGHOST`, `PGPORT`, `PGDATABASE`, `PGUSER` and `PGPASSWORD` | Its database and login: `cms_app` to run, `cms_migrator` to migrate |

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

1. In the brand portal, the owner opens ยืนยันแบรนด์, accepts the seller agreement, fills in each part, uploads the documents and submits. The agreement is a placeholder and can be accepted only in Development.
2. In the admin portal, open รายการรอตรวจสอบ from the menu, or the link in the notice. Approve the version, ask for corrections or reject it. The owner reads the reason and can submit a new version.
3. The owner adds shops and profiles under ช่องทาง, gets a code, puts it on the page and asks for a check. The operator opens the address, enters the code found there and says where it was. The server never opens the address, so for local use read the code in the brand portal. Reserved host names such as `.test` are refused, so use `example.com`.

An approval lasts at most 12 months, and ends earlier when a required document expires or an operator withdraws it. Both portals preview what consumers may see.

## Prepare products

Product drafts work only in Development, with synthetic data. The brand must be approved, and onboarding must still be approved for it. Drafts are private.

1. In the admin portal, open คำที่ใช้กับสินค้า to add, rename or retire the terms that brands choose from.
2. In the brand portal, the owner, or staff with the product right, opens สินค้า and creates a draft with a title and an approved category. The category cannot change later.
3. Fill in the details, packs, tastes and images in any order. The page lists what is still missing. A retired term stays on the draft until it is replaced, and the draft is incomplete until then.

## Review products

An approval makes one version a candidate for publishing. Nothing is public yet, and no product or claims document is checked.

1. In the brand portal, open a complete draft and submit it. The submitted version never changes. The draft and its images are locked while it waits, and the brand can take the version back to edit them.
2. In the admin portal, open สินค้าที่ส่งตรวจสอบ from the menu, or the link in the notice. Approve the version, ask for corrections or reject it. Approving needs a brand that is approved for the category, and no retired term in the version.
3. The owner gets an email that there is a result. The product page shows the reason and every earlier version. The brand corrects the draft and submits it as the next version.

An approval lasts at most 12 months, and the operator can choose an earlier last day. It stops counting while the brand is not approved for the category. A newer approval does not end an earlier one, so withdraw a version that must not count any more. Withdrawing also works while onboarding is paused. The filter on the same page lists approvals that end within 30 days, and nobody is reminded of them.

An image that was removed from a draft is kept while a submitted version uses it. Do not run code from before R1-FS07 against a database that holds such images, because it cannot read their state. Delete the [local data](#local-data) first.

## Edit a storefront

Storefront drafts work only in Development, with synthetic data. The brand must be approved, and onboarding must still be approved for it. No draft or version is public.

1. In the brand portal, the owner, or staff with the storefront right, opens หน้าร้าน and uploads images to the library.
2. Choose a palette, a logo and a banner, and add up to 12 blocks. Only products with a current listing approval and verified channels can be added. Saving replaces the whole draft. If someone else saved first, the save is refused and what you typed stays on the page.
3. Open ดูตัวอย่าง to see the saved draft at desktop and phone width. It leaves out products and channels that no longer qualify, and says so.

The API can request publishing of the current version with `POST /api/v1/brand/storefront/publications`, when `public_publishing` is approved. The worker then checks that exact version and acknowledges it, or the request fails, after two hours at the latest. An acknowledged version is only a candidate. The portal has no button for this, and no page shows it yet.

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

## Change the API

Business endpoints live under `/api/v1`, and those for brands under `/api/v1/brand`. An endpoint needs a signed-in session of its area unless it says `AllowAnonymous`. For operators, `RequirePermission` names the permission it needs. For brands, use `RequireBrandMember`, `RequireBrandOwner` or `RequireBrandRight`, and filter every query by `IBrandContext.BrandId`. The API defines the contract, and the TypeScript types are generated from it. Run these in `src/Frontend`:

| Command | Purpose |
| --- | --- |
| `npm run api:update` | Regenerates the OpenAPI snapshot and TypeScript types. Commit both. |
| `npm run api:check` | Fails if the API, snapshot or types differ |
| `npm run api:compat -- --base main` | Fails if the API breaks the contract committed at that Git ref |

Every failure is an RFC 9457 problem with a stable `code` and a `traceId`. Return a `Result` and call `ToHttpResult`. Give each validation rule its own `WithErrorCode` and `WithMessage`, and never put submitted values in a message. Give optional request parameters a `= null` default, or they are exported as required.

An endpoint for a real activity also needs `RequireActivity`. If the brand is known only inside the handler, call `IActivityGate` there.

Before showing or allowing anything that needs an approved brand, ask `IVerifiedBrands` each time. It gives the public facts, the approved categories and roles, and the end date, or nothing.

## Change the storefront content

.NET (`src/Modules/Content/Domain/StorefrontContent.cs`) and the CMS (`src/Frontend/apps/cms/src/content-rules.ts`) apply the same rules, so change both. Only .NET checks that images, products and channels belong to the brand. Saved versions stay readable for good:

- Never delete a field or block type. Refuse it on save and keep reading it.
- Add only optional fields, and deploy what reads them before what writes them.
- Do not change how the content hash is made, because every read checks it.

`@origin/storefront-view` renders a storefront for the preview. Keep it free of browser-only code, because the public storefront will use it on the server. Its palettes must match [DESIGN.md](DESIGN.md).

Payload is pinned, and its behavior behind our gate was checked for that version only. After an upgrade, run the Content tests.

## Store private files

Use `IPrivateFileStore`, which only the module that owns the data calls. Save the row before the object, so that an interrupted upload can be found, and delete objects from an outbox handler. Read uploads and send downloads with `PrivateFileHttp`, after checking who asks. `UploadEvidence` and `DeleteEvidence` in `Seller` are the working example. Never log keys or names of files.

## Change the seller agreement

Never edit a released text. Add `agreement-<number>.txt` to `src/Modules/Seller/Agreements`, and its date and SHA-256 fingerprint to `AgreementVersions`. A unit test fails if they differ. Owners must accept a new version before their next submission or approval.

## Add background work

1. Implement `IIntegrationEvent` with a stable, versioned type name, and carry IDs instead of personal data.
2. Map the tables with `MapOutbox` in the module's `DbContext`, register it with `AddOutbox`, and add a migration.
3. Implement `IEventHandler` and register it with `AddEventHandler` and a stable name. It can run more than once and in any order.

`Notification` is a working example. After changing leases, retries or receipts, run the outbox tests with `--filter-namespace '*Outbox*'`.

## Add a migration

```shell
dotnet tool restore
dotnet ef migrations add <Name> --project src/Modules/<Module> -o Infrastructure/Persistence/Migrations
```

Only MigrationService applies these. The database logins of the API and the worker cannot change the schema.

The CMS has its own database and migrations. After changing its collections, run this in `src/Frontend/apps/cms` and commit the files in `src/migrations`:

```shell
npm run migrate:create -- <name>
```

`npm run migrate` applies them as `cms_migrator`, as a separate step before the CMS starts. AppHost runs it as `cms-migrations`. The login of the running CMS cannot change the schema.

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
| `src/Frontend/packages/storefront-view` | Shows a brand's storefront, for the preview now and the public storefront later |
| `src/Frontend/apps/cms` | Payload CMS, which stores storefront content behind the API |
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

Package versions live in `Directory.Packages.props` and `src/Frontend/package-lock.json`. The current specifications are [R1-FS01](docs/specs/slice-r1-fs01.md) for the platform, [R1-FS02](docs/specs/slice-r1-fs02.md) for operator access and audit, [R1-FS03](docs/specs/slice-r1-fs03.md) for stage controls, background work and notices, [R1-FS04](docs/specs/slice-r1-fs04.md) for brand onboarding and team access, [R1-FS05](docs/specs/slice-r1-fs05.md) for brand verification and channels, [R1-FS06](docs/specs/slice-r1-fs06.md) for product terms and drafts, [R1-FS07](docs/specs/slice-r1-fs07.md) for product listing approval, and [R1-FS08](docs/specs/slice-r1-fs08.md) for storefront editing.
