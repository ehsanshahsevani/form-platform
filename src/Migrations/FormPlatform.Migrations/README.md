# FormPlatform.Migrations

Unified [FluentMigrator](https://fluentmigrator.github.io/getting-started/) console runner for all modules (`Identity`, `Forms`, `TenantManagement`, `Integration`) against the PostgreSQL database. Migrations live in this project, organized by module namespace, and use the FluentMigrator schema builder only.

FluentMigrator owns application schema changes. A dedicated empty EF Core context uses the PostgreSQL provider only to create the database when it is missing; it defines no entities and does not create application tables. Do not use `dotnet ef` for schema changes or place SQL statements and predicates in .NET code.

## Running migrations

Before running FluentMigrator, the runner creates the target database through the Npgsql EF Core provider if it does not exist. The role in the Forms connection string needs PostgreSQL `CREATEDB` permission. No PostgreSQL client executable is required.

```bash
dotnet run --project src/Migrations/FormPlatform.Migrations
```

After database creation, FluentMigrator applies all module migrations. The same Forms connection account needs permission to apply schema changes in the target database. Docker Compose also initializes the database through `POSTGRES_DB`; the runner safely handles that existing database.

### Connection string resolution

Resolved in this order:

1. `FORMPLATFORM_CONNECTION_STRING` environment variable.
2. `ConnectionStrings__Forms` environment variable.
3. `ConnectionStrings.Forms` in `appsettings.json` next to the executable.
4. `ConnectionStrings.Forms` in `src/Presentation/FormPlatform.Api/appsettings.json` for local development.

Empty values fall through to the next source.

The resolved Forms connection string is used both to create the database and to run migrations. Configure its PostgreSQL role with `CREATEDB` permission when the database may not exist yet.

## Adding a migration

1. Pick a timestamp version `YYYYMMDDHHMMSS` newer than all existing versions.
2. Add a migration class under the relevant module folder and use FluentMigrator's schema, update, and constraint builders.
3. Run the migration runner against a disposable PostgreSQL database and verify both `Up` and `Down` behavior.
4. Never edit a migration already applied to a shared environment; add a new migration instead.

If a required invariant cannot be represented by the schema builder, enforce it in the Domain/Application layer or redesign the schema. Do not add hand-written SQL to work around the DSL.
