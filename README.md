# Coffee Collective

Platform foundation for Coffee Collective, alongside the existing static demo.

## Prerequisites

- .NET SDK 11.0.101. `global.json` requires this exact version.
- Node.js 24.24.0.
- Docker, running in Linux container mode. The local database and the integration tests need it.

## Build and test

```shell
dotnet build --configuration Release
dotnet test --configuration Release
```

Release builds treat warnings as errors.

```shell
cd src/Frontend
npm ci
npm run lint
npm run format:check
npm run typecheck
npm test
npm run build
```

## Run locally

```shell
dotnet run --project src/Aspire/AppHost
```

This starts PostgreSQL, applies the migrations, then starts the API on `http://localhost:5018`. `/alive` and `/health` report its status. Passwords are generated for each run and the database starts empty each time. API documentation is at `/swagger` in Development only.

With the API running, start a web app from `src/Frontend`:

| Command | Address |
| --- | --- |
| `npm run dev --workspace @origin/storefront` | `http://localhost:3000` |
| `npm run dev --workspace @origin/roaster-portal` | `http://localhost:3001` |
| `npm run dev --workspace @origin/system-admin` | `http://localhost:3002` |

The storefront calls the API from its server, and each portal proxies `/api` to it. Set `API_HTTP` to use an API at another address.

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
| `src/Aspire/AppHost` | Local orchestration and the database role script |
| `src/Aspire/MigrationService` | Applies every module's migrations once, then exits |
| `src/Aspire/ServiceDefaults` | Telemetry, health checks and HTTP resilience for .NET hosts |
| `tests` | Automated tests, including architecture rules |
| `site`, `tools` | Static demo and its generator |
| `docs` | Product, architecture and delivery documents |

Package versions live in `Directory.Packages.props` and `src/Frontend/package-lock.json`. The current specification is [R1-FS01](docs/specs/slice-r1-fs01.md).
