# Solution and Folder Structure — Version 0.1

This repository has one .NET solution. Application code lives under `src`, and tests live under `tests`.

```text
form-builder/
├── FormPlatform.slnx
├── Directory.Build.props
├── Directory.Packages.props
├── docs/
├── src/
│   ├── BuildingBlocks/
│   ├── Hosts/
│   └── Modules/
│       └── Forms/
└── tests/
    ├── FormPlatform.Api.IntegrationTests/
    └── FormPlatform.Modules.Forms.UnitTests/
```

## What does each part do?

- `FormPlatform.slnx`: groups the .NET projects into one solution.
- `Directory.Build.props`: shared build settings for projects.
- `Directory.Packages.props`: central versions for NuGet packages.
- `docs/`: architecture, schema contract, technical decisions, and version snapshots.
- `src/BuildingBlocks/`: shared contracts and components used across modules, such as operation results and tenant context.
- `src/Presentation/FormPlatform.Api/`: the HTTP host; it registers endpoints and connects dependencies.
- `src/Modules/Forms/`: the Forms capability, split into four layers:
  - `Domain`: core form, version, and submission models and rules.
  - `Application`: use cases, schema validation, and repository contracts.
  - `Contracts`: API request and response models.
  - `Infrastructure`: EF Core, SQL Server, mappings, and migrations.
- `tests/FormPlatform.Api.IntegrationTests/`: API behavior tests and optional SQL Server tests.
- `tests/FormPlatform.Modules.Forms.UnitTests/`: Domain and Application tests.

## A request in one view

```text
HTTP Request → API Host → Forms Application → Domain
                                  ↓
                           Infrastructure → SQL Server
```

The API receives the request, Application coordinates the operation, Domain enforces the rules, and Infrastructure stores or reads data.
