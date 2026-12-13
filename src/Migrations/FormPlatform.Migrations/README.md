# FormPlatform.Migrations

Unified [FluentMigrator](https://fluentmigrator.github.io/getting-started/) console runner for all
modules (`Identity`, `Forms`, `TenantManagement`, `Integration`) against a **single shared
SQL Server database**. All migrations live in this project, organized by module namespace
(`FormPlatform.Migrations.Identity`, `.Forms`, `.TenantManagement`, `.Integration`), so there is
exactly one `VersionInfo` table and one chronological version order for the whole database.

This replaces the previous per-module EF Core migrations. EF Core is still used at runtime;
only schema migration management moved to FluentMigrator. Do not use `dotnet ef` for schema
changes anymore.

## Running migrations

Apply all migrations (from the solution root):

```bash
dotnet run --project src/Migrations/FormPlatform.Migrations
```

If the target database does not exist yet, the runner creates it automatically
(it connects to `master` and issues `CREATE DATABASE` when `DB_ID` is null).
The login in the connection string therefore needs permission to create databases
(e.g. `sa`, or a login with `dbcreator` server role). No manual `CREATE DATABASE`
step is required.

### Connection string resolution

Resolved in this order:

1. `FORMPLATFORM_CONNECTION_STRING` environment variable.
2. `ConnectionStrings__Forms` environment variable.
3. `ConnectionStrings.Forms` in `appsettings.json` **next to the executable**
   (shipped with the project; copied to build/publish output).
4. `ConnectionStrings.Forms` in `src/Presentation/FormPlatform.Api/appsettings.json`
   (searched upward from the current directory / executable directory; local development only).

Empty values are treated as "not configured" and resolution falls through to the next source.

### Database provider

The provider is selected from configuration and defaults to **PostgreSql**:

1. `FORMPLATFORM_DATABASE_PROVIDER` environment variable.
2. `Database__Provider` environment variable.
3. `Database.Provider` in `appsettings.json` next to the executable.
4. `Database.Provider` in the Host `appsettings.json` (local development only).

Supported values: `PostgreSql` (default), `SqlServer`. The API host reads the same
`Database:Provider` setting, so migrations and the API always target the same provider.
In Docker, pass `-e Database__Provider=SqlServer` to use SQL Server instead.

### Docker

Prefer environment variables in containers — no image rebuild per environment:

```bash
docker run --rm \
  -e ConnectionStrings__Forms="Server=db,1433;Database=FormPlatformDb;User Id=sa;Password=...;TrustServerCertificate=True;Encrypt=False" \
  formplatform-migrations
```

Alternatively, place a real `appsettings.json` next to the executable inside the image
(`COPY appsettings.json /app/appsettings.json`) or mount it as a volume. Sample:

```json
{
  "ConnectionStrings": {
    "Forms": "Server=db,1433;Database=FormPlatformDb;User Id=sa;Password=...;TrustServerCertificate=True;Encrypt=False"
  }
}
```

## Adding a new migration

1. Pick a timestamp version `YYYYMMDDHHMMSS` newer than all existing versions.
2. Create a class in the matching module folder, e.g.
   `Migrations/Forms/MyChange.cs`:

   ```csharp
   using FluentMigrator;

   namespace FormPlatform.Migrations.Forms;

   [Migration(20261215090000, "MyChange")]
   public sealed class MyChange : Migration
   {
       public override void Up()
       {
           // Create / Alter ...
       }

       public override void Down()
       {
           // Exact reverse of Up ...
       }
   }
   ```

3. Run the console project. Versions must stay unique and increasing; never edit a migration
   that has already been applied to a shared environment — add a new one instead.

Note: FluentMigrator's fluent API has no CHECK-constraint builder, so CHECK constraints and the
filtered unique index use `Execute.Sql(...)` with explicit constraint names.

## Migrating an existing database (baseline)

For an existing production database that already matches the EF Core schema, the safe path is:

1. Deploy this runner with migrations up to the current schema.
2. Create a fresh empty database, run the runner there to generate a `VersionInfo` table with
   all versions applied.
3. Copy the `VersionInfo` rows into the production database's new `VersionInfo` table
   (create the table by running `MigrateUp` against a scratch copy, or insert the rows manually:
   `Version`, `AppliedOn`, `Description`, `Script`).
4. From then on, only FluentMigrator migrations change the schema.

For development databases, simply drop and recreate the database, then run the runner.
