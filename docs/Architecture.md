# Architecture

FormPlatform remains a modular monolith. The API is the composition root; each module owns its domain rules, use cases, contracts, and PostgreSQL persistence.

```mermaid
graph TD
  API[API Host]
  IdentityApp[Identity Application]
  IdentityInfra[Identity Infrastructure]
  IdentityApp --> IdentityDomain[Identity Domain]
  IdentityApp --> IdentityContracts[Identity Contracts]
  TenantApp[TenantManagement Application]
  TenantInfra[TenantManagement Infrastructure]
  TenantApp --> TenantDomain[TenantManagement Domain]
  TenantApp --> TenantContracts[TenantManagement Contracts]
  TenantApp --> IdentityContracts
  IntegrationApp[Integration Application]
  IntegrationInfra[Integration Infrastructure]
  IntegrationApp --> IntegrationDomain[Integration Domain]
  IntegrationApp --> IntegrationContracts[Integration Contracts]
  IntegrationApp --> TenantContracts
  API --> IdentityApp
  API --> IdentityInfra
  API --> TenantApp
  API --> TenantInfra
  API --> IntegrationApp
  API --> IntegrationInfra
  App[Forms Application]
  Infra[Forms Infrastructure]
  API --> App
  API --> Infra
  API --> Contracts[Forms Contracts]
  IdentityInfra --> IdentityApp
  IdentityInfra --> IdentityDomain
  TenantInfra --> TenantApp
  TenantInfra --> TenantDomain
  IntegrationInfra --> IntegrationApp
  IntegrationInfra --> IntegrationDomain
  App --> Domain[Forms Domain]
  App --> AppAbs[Application Abstractions]
  App --> DomainAbs[Domain Abstractions]
  Infra --> App
  Infra --> Domain
  Infra --> AppAbs
  Infra --> TenantContracts
  Domain --> DomainAbs
```

## Dependency rules

- Domain depends on Domain Abstractions only. It has no EF Core, ASP.NET Core, or Infrastructure references.
- Application owns use-case orchestration and repository contracts. It depends on Domain, Forms Contracts, and the two neutral abstraction projects. Its DI extension uses only `Microsoft.Extensions.DependencyInjection.Abstractions`.
- Infrastructure implements `IFormsRepository`. EF Core and PostgreSQL persistence stay inside this project. PostgreSQL's `xmin` concurrency token is configured here, so Domain remains provider-neutral.
- The API composes Forms, Identity, TenantManagement, and Integration modules, applies authentication and tenant checks, maps application errors to HTTP responses, and logs unexpected exceptions without returning exception details.
- Identity and TenantManagement have Domain, Application, and Contracts projects. Identity has no dependency on TenantManagement. TenantManagement Application may consume Identity Contracts for management session and token boundaries.
- Integration has separate Domain, Application, and Contracts projects. It depends on TenantManagement Contracts only to validate Tenant availability; it has no dependency on Identity, Forms, Runtime, or Submission implementations.
- `ITenantContext` lives in Application Abstractions because application operations require it. The header implementation is registered only in Development. Production resolves the signed Tenant claim and checks active membership through TenantManagement persistence.
- `ITenantMembershipReader` is owned by TenantManagement Contracts. TenantManagement Infrastructure implements the reader, which is used for authenticated membership checks and available-Tenant selection.

## Tenant and persistence boundaries

Tenant-owned Forms and FormVersions are scoped to the resolved tenant. Platform base forms have no TenantId and are visible to tenant runtime resolution; a non-null `OwnerId` provides the persistence key scope (`Guid.Empty` is reserved for platform-owned records, while Tenant-owned records use their TenantId). Composite `(OwnerId, FormId)` and Submission-to-version foreign keys protect ownership at the database level. Submissions always retain the respondent TenantId separately from the form owner.

Forms use tenant-scoped unique codes. Form versions have a unique `(FormId, VersionNumber)` index. PostgreSQL's `xmin` concurrency token protects aggregate version creation and version changes from concurrent writes. The repository translates EF concurrency and PostgreSQL unique constraint conflicts into an application-level persistence conflict.

EF `SaveChanges` validation prevents tracked published or retired versions from changing schema or publication time. A database check constraint also keeps publication status and timestamp consistent. Schema parsing uses `System.Text.Json` in Domain and verifies metadata, field shape, and distinct nonempty identifiers.

## Form schema and field types

New schemas use version 2 and store `metadata`, `pages`, `sections`, and `fields` in the existing versioned JSON column. The Domain owns framework-independent schema records and basic storage-safe shape checks. Forms Application owns the deterministic serializer, schema validator, legacy normalizer, field type definitions, and in-memory registry. Infrastructure continues to persist the raw schema string; it does not interpret pages or fields. The API exposes the registered type catalog and maps structured validation failures to HTTP 400.

The old unversioned flat JSON shape is treated as schema version 1, matching the existing `FormVersion.SchemaVersion` value. Supported legacy schemas are normalized only in memory for validation. Published rows and schema contents are never rewritten. See [Form Schema and Field Types](frontend-docs/FormSchema.md) and [ADR-014](adr/ADR-014-versioned-form-schema.md).

## Extending persistence

PostgreSQL is the project's configured database provider. Persistence and migration tests run against PostgreSQL; EF InMemory is not used to claim relational guarantees. If another provider is approved later, isolate provider selection and mapping in Infrastructure and add persistence tests against that provider's actual relational database.

## Identity, TenantManagement, and Integration foundations

Runtime respondents do not need FormPlatform accounts. Labrator administrators are linked to local PlatformUsers so FormPlatform can apply local management roles, while tenant memberships remain owned by TenantManagement. Identity, TenantManagement, and Integration provide authentication endpoints, JWT validation/signing, EF Core persistence, and independent migrations. Internal management tokens may be tenant-scoped with one `tenant_id` or platform-scoped without one. Direct Trust also supports the defined administrator provisioning and Forms management APIs; general Tenant and Integration administration remain on internal management authentication. Live database migration and HTTP behavior remain unverified in this environment. See the bilingual [Identity architecture](Identity-Architecture.fa.md), [TenantManagement architecture](TenantManagement-Architecture.fa.md), [external identity provisioning](External-Identity-Provisioning.fa.md), [Integration architecture](Integration-Architecture.fa.md), [authentication flow](Authentication-Flow.fa.md), [token contract](Token-Contract.fa.md), [dependency rules](Module-Dependencies.fa.md), and [ADR-015](adr/ADR-015-identity-and-tenant-context.fa.md).

## Adding a module

Add a module only when it has actual use cases. Give it its own Domain, Application, Contracts, and Infrastructure projects as needed, add an explicit `Add<Module>Application` and `Add<Module>Infrastructure` registration method, and compose them in the API. Keep references pointed inward and avoid dependencies between sibling modules.
