# FormPlatform.Migrations

Unified [FluentMigrator](https://fluentmigrator.github.io/getting-started/) console runner for all modules (`Identity`, `Forms`, `TenantManagement`, `Integration`) against the PostgreSQL database. Migrations live in this project, organized by module namespace, and use the FluentMigrator schema builder only.

EF Core is used at runtime; FluentMigrator owns schema changes. Do not use `dotnet ef` for schema changes or place SQL statements and predicates in .NET code.

## Running migrations

The target PostgreSQL database must already exist. In Docker Compose, PostgreSQL initializes it using `POSTGRES_DB` before the migration service starts. For a local database, create it with PostgreSQL administration tooling before running:

```bash
dotnet run --project src/Migrations/FormPlatform.Migrations
```

The runner does not create databases. Its connection account needs permission to apply schema changes in the configured database.

### Connection string resolution

Resolved in this order:

1. `FORMPLATFORM_CONNECTION_STRING` environment variable.
2. `ConnectionStrings__Forms` environment variable.
3. `ConnectionStrings.Forms` in `appsettings.json` next to the executable.
4. `ConnectionStrings.Forms` in `src/Presentation/FormPlatform.Api/appsettings.json` for local development.

Empty values fall through to the next source.

## Adding a migration

1. Pick a timestamp version `YYYYMMDDHHMMSS` newer than all existing versions.
2. Add a migration class under the relevant module folder and use FluentMigrator's schema, update, and constraint builders.
3. Run the migration runner against a disposable PostgreSQL database and verify both `Up` and `Down` behavior.
4. Never edit a migration already applied to a shared environment; add a new migration instead.

If a required invariant cannot be represented by the schema builder, enforce it in the Domain/Application layer or redesign the schema. Do not add hand-written SQL to work around the DSL.
