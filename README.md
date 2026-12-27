# Coffee Collective

Platform foundation for Coffee Collective, alongside the existing static demo.

## Prerequisites

- .NET SDK 11.0.101. `global.json` requires this exact version.
- Node.js 24.24.0.

## Build and test

```shell
dotnet build --configuration Release
dotnet test --configuration Release
```

Release builds treat warnings as errors.

## Static demo

```shell
node tools/build.mjs
```

This rewrites the pages in `site/`. Set `OUT` to write them to another directory.

## Layout

| Path | Contents |
| --- | --- |
| `src/BuildingBlocks` | Shared domain and result types |
| `tests` | Automated tests |
| `site`, `tools` | Static demo and its generator |
| `docs` | Product, architecture and delivery documents |

Package versions live in `Directory.Packages.props`. The current specification is [R1-FS01](docs/specs/slice-r1-fs01.md).
