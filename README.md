# FormPlatform

A .NET 10 modular monolith foundation for tenant-owned forms and schema versions.

## Run with Docker (recommended)

Requires Docker with Compose v2 and PostgreSQL:

```sh
cp .env.example .env   # optional; sane defaults are built in
docker compose up --build
```

This starts PostgreSQL, applies all FluentMigrator migrations to the initialized database, then starts the API. Scalar API Reference is at `http://localhost:8080/scalar`; health is at `http://localhost:8080/health`. CORS is configured through `Cors:AllowedOrigins` in `src/Presentation/FormPlatform.Api/appsettings.json`: an empty list or `*` allows any origin in every environment, while a list of exact origins restricts browser access. Configure the values that match your deployment and testing needs.

## Run the API locally

Set `ConnectionStrings:Forms` to a reachable PostgreSQL server, apply migrations, and start the host. The migration runner creates the configured database if needed through the Npgsql provider, then applies the schema. The connection role needs PostgreSQL `CREATEDB` permission:

```sh
dotnet run --project src/Migrations/FormPlatform.Migrations
dotnet run --project src/Presentation/FormPlatform.Api
```

Scalar API Reference is at `/scalar`, and the OpenAPI document is at `/swagger/v1/swagger.json`. In Development, Forms requests require `X-Tenant-Id` and may include `X-User-Id`. The header resolver is not registered in other environments. Production Forms requests remain rejected until authenticated tenant resolution is connected. Never send tenant identity in request bodies.

## Build and test

```sh
dotnet build FormPlatform.slnx
dotnet test FormPlatform.slnx
```

The test suite uses PostgreSQL for migration, persistence, and HTTP integration coverage. Set `FORM_PLATFORM_POSTGRES_CONNECTION` to a dedicated PostgreSQL test database before `dotnet test`; CI provisions PostgreSQL automatically. The test database is changed by migrations and should not contain user data.

See [Architecture](docs/Architecture.md) and [Project Structure](docs/ProjectStructure.md).

Frontend teams: start in [`docs/frontend-docs`](docs/frontend-docs/). The [Form Builder guide in English](docs/frontend-docs/Form-Builder-Frontend-Guide.en.md) and [Persian](docs/frontend-docs/Form-Builder-Frontend-Guide.fa.md) cover form workflows, schema JSON, field types, versioning, and Runtime submissions. The folder also contains the API contract, integration guides, Labrator connection guide, and schema reference.
# form-platform
