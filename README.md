# FormPlatform

A .NET 10 modular monolith foundation for tenant-owned forms and schema versions.

## Run with Docker (recommended)

Requires Docker with Compose v2. PostgreSQL is the default provider (selectable via `DATABASE_PROVIDER`, see `.env.example`):

```sh
cp .env.example .env   # optional; sane defaults are built in
docker compose up --build
```

This starts PostgreSQL, applies all FluentMigrator migrations (creating the database if needed), then starts the API. Swagger UI is at `http://localhost:8080/swagger`; health is at `http://localhost:8080/health`.

## Run the API locally

Set `ConnectionStrings:Forms` (and `Database:Provider`, default `PostgreSql`) to a reachable database, apply migrations, and start the host:

```sh
dotnet run --project src/Migrations/FormPlatform.Migrations
dotnet run --project src/Presentation/FormPlatform.Api
```

Swagger UI is at `/swagger`; health is at `/health`. In Development, Forms requests require `X-Tenant-Id` and may include `X-User-Id`. The header resolver is not registered in other environments. Production Forms requests remain rejected until authenticated tenant resolution is connected. Never send tenant identity in request bodies.

## Build and test

```sh
dotnet build FormPlatform.slnx
dotnet test FormPlatform.slnx
```

The unit and HTTP tests run without SQL Server. To run the relational persistence test against a dedicated SQL Server instance, set `FORMPLATFORM_SQLSERVER` to its connection string before `dotnet test`. The test creates a uniquely named database, applies the migrations, verifies relational constraints and concurrency, and drops that generated database afterward.

See [Architecture](docs/Architecture.md) and [Project Structure](docs/ProjectStructure.md).
# form-platform
