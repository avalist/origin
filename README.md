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

This runs every check, starts and stops the local applications for the browser tests, and names each check that fails. Stop any running AppHost first. The API contract is compared with `main`; use `--base <git ref>` to choose another ref.

To run one part:

| Check | Command | Run in |
| --- | --- | --- |
| .NET build and tests | `dotnet test --configuration Release` | Repository root |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` or `build` | `src/Frontend` |
| Browser tests, with AppHost running | `npm run test:e2e` | `src/Frontend` |
| Spec registry | `python docs/scripts/spec_index.py validate --all` | Repository root |

Release builds treat warnings as errors.

## Run locally

```shell
dotnet run --project src/Aspire/AppHost
```

This starts PostgreSQL, applies the migrations, then starts the API and the web apps:

| Application | Address |
| --- | --- |
| Storefront | `http://localhost:3000` |
| Roaster portal | `http://localhost:3001` |
| System admin | `http://localhost:3002` |
| API | `http://localhost:5018` |

The Aspire dashboard shows every application's state and logs. Passwords are generated for each run and the database starts empty each time. The API reports its status at `/alive` and `/health`, and its documentation is at `/swagger` in Development only.

The dashboard uses the .NET development certificate. If the browser does not trust it, run `dotnet dev-certs https --trust`, or add `--launch-profile http` to the command above.

The storefront calls the API from its server, and each portal proxies `/api` to it. To run one web app alone, use `npm run dev --workspace @origin/storefront` in `src/Frontend`, with `API_HTTP` set if the API is not on port 5018.

## Change a web app

Inside an app's `src`, `app` holds the shell and routes, `features` holds one folder per feature, and `shared` holds code that features share. Lint blocks imports between features, from `shared` into a feature, and between apps. Call the API only through `@origin/api-client`. Interface text is Thai, and colours, type and corners come from `@origin/ui`, which follows [DESIGN.md](DESIGN.md).

The storefront must work without JavaScript. Get its API client from `getApi()` in a server component, which fetches for each request and never caches. Do not put main content behind `loading.tsx` or Suspense, because streamed content stays hidden without JavaScript.

## Change the API

Business endpoints live under `/api/v1`. The API defines the contract, and the TypeScript types are generated from it. Run these in `src/Frontend`:

| Command | Purpose |
| --- | --- |
| `npm run api:update` | Regenerates the OpenAPI snapshot and TypeScript types. Commit both. |
| `npm run api:check` | Fails if the API, snapshot or types differ |
| `npm run api:compat -- --base main` | Fails if the API breaks the contract committed at that Git ref |

Every failure is an RFC 9457 problem with a stable `code` and a `traceId`. Return a `Result` and call `ToHttpResult`. Give each validation rule its own `WithErrorCode` and `WithMessage`, and never put submitted values in a message. Give optional request parameters a `= null` default, or they are exported as required.

## Add a migration

```shell
dotnet tool restore
dotnet ef migrations add <Name> --project src/Modules/Identity -o Infrastructure/Persistence/Migrations
```

Only MigrationService applies migrations. The API's database role cannot change the schema.

## Static demo

```shell
node tools/build.mjs
```

This rewrites the pages in `site/`. Set `OUT` to write them to another directory.

## Layout

| Path | Contents |
| --- | --- |
| `src/BuildingBlocks` | Shared domain, result, messaging, HTTP, module and persistence types |
| `src/Modules` | Business modules. A module never references another module. |
| `src/Web/WebApi` | API host |
| `src/Frontend/packages/api-client` | OpenAPI snapshot, generated types and the typed fetch client |
| `src/Frontend/packages/ui` | Design tokens and shared components |
| `src/Frontend/apps/storefront` | Next.js storefront for customers |
| `src/Frontend/apps/roaster-portal` | Portal for roasters |
| `src/Frontend/apps/system-admin` | Portal for platform administrators |
| `src/Frontend/e2e` | Browser smoke tests |
| `src/Aspire/AppHost` | Local orchestration and the database role script |
| `src/Aspire/MigrationService` | Applies every module's migrations once, then exits |
| `src/Aspire/ServiceDefaults` | Telemetry, health checks and HTTP resilience for .NET hosts |
| `tests` | Automated tests, including architecture rules |
| `site`, `tools` | Static demo and its generator, and `tools/verify.mjs` |
| `docs` | Product, architecture and delivery documents |

Package versions live in `Directory.Packages.props` and `src/Frontend/package-lock.json`. The current specification is [R1-FS01](docs/specs/slice-r1-fs01.md).
