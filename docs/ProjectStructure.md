# Project Structure

- `FormPlatform.Domain.Abstractions`: entities, aggregate roots, value objects, and domain event primitives.
- `FormPlatform.Application.Abstractions`: result and error types, current-user, clock, and tenant context contracts.
- `FormPlatform.Modules.Forms.Domain`: Forms and FormVersion rules plus immutable, framework-independent schema records and basic JSON storage checks.
- `FormPlatform.Modules.Forms.Application`: tenant-aware use cases, schema validation/serialization/legacy normalization, trusted field type registry and built-in Text/Number definitions, repository contracts, expected error results, and module registration.
- `FormPlatform.Modules.Forms.Contracts`: HTTP request and response DTOs, including the field type catalog response.
- `FormPlatform.Modules.Forms.Infrastructure`: SQL Server EF Core context, tenant query filters, entity mappings, repository, concurrency translation, and migrations.
- `FormPlatform.Identity.Domain`: internal Platform User, Iranian mobile-number login identifier and email value objects, credential state, account status, and authentication sessions.
- `FormPlatform.Identity.Application`: provider-independent internal authentication use-case contract; it depends on Identity Domain, Identity Contracts, and shared Application Abstractions only.
- `FormPlatform.Identity.Contracts`: login, session-ticket, platform-role, management-token, refresh/logout, and stable authentication error contracts.
- `FormPlatform.TenantManagement.Domain`: Tenant lifecycle and membership relationships keyed by `PlatformUserId`; no credential or Platform User account state.
- `FormPlatform.TenantManagement.Application`: membership query/access boundaries; it may consume Identity Contracts to validate management sessions and request tokens after scope authorization.
- `FormPlatform.TenantManagement.Contracts`: owner of `ITenantMembershipReader`, `ITenantDirectoryReader`, membership DTOs, Tenant roles/status, and Tenant selection contracts. Forms and Integration consume the appropriate reader contracts; Identity does not.
- `FormPlatform.Integration.Domain`: Integration lifecycle, immutable Tenant ownership, explicit client-authentication methods, audiences, token-exchange/Direct-Trust switches, trusted issuer/key configuration, and external identity keyed by `IntegrationId` plus `ExternalSubjectId`.
- `FormPlatform.Integration.Application`: Tenant-checked Integration registration, Token Exchange request and authorization policies, Direct Trust policy, and Runtime access policy; it consumes TenantManagement Contracts and has no dependency on Forms or Identity implementations.
- `FormPlatform.Integration.Contracts`: OAuth Token Exchange and client-authentication request contracts, Client Secret and public signing-key lifecycle, external subject-token validation, FormPlatform token issuance/signing abstractions, trusted provider configuration, machine/respondent contexts, permission codes, and Public/AuthenticatedIntegration Runtime contracts.
- `FormPlatform.Api`: module composition, development-only tenant-header resolution, request tenant guard, error middleware, Swagger, health, and Forms endpoints.
- `FormPlatform.Modules.Forms.UnitTests`: domain transitions, schema validation, application tenant checks, and Result invariants.
- `FormPlatform.Api.IntegrationTests`: API behavior plus optional real SQL Server persistence tests.
- `FormPlatform.Identity.UnitTests` and `FormPlatform.TenantManagement.UnitTests`: domain invariants and contract serialization checks that do not require SQL Server.
- `FormPlatform.Integration.UnitTests`: Integration lifecycle and registration rules, trusted assertion policy, Tenant isolation, anonymous access, and dependency boundaries.

Identity, TenantManagement, and Integration have independent API contracts, EF Core persistence, migrations, and API endpoints. Integration supports hashed Client credentials, external JWT validation with static or registered JWKS keys, Token Exchange, and Direct Trust. External form respondents are not Platform Users. SQL Server migration application and HTTP/E2E test execution are not yet verified in the current environment. See the bilingual [Identity architecture](Identity-Architecture.fa.md), [TenantManagement architecture](TenantManagement-Architecture.fa.md), [Integration architecture](Integration-Architecture.fa.md), [federated authentication architecture](Federated-Authentication-Architecture.fa.md), [authentication flow](Authentication-Flow.fa.md), [token contract](Token-Contract.fa.md), [dependency rules](Module-Dependencies.fa.md), and [ADR-015](adr/ADR-015-identity-and-tenant-context.fa.md).

Build and run the unit/API suite with `dotnet build FormPlatform.slnx` and `dotnet test FormPlatform.slnx`. Set `FORMPLATFORM_SQLSERVER` to a dedicated SQL Server connection string to include relational persistence tests. Those tests create a uniquely named database, apply all migrations, check SQL constraints and concurrency, then delete only that generated test database. Configure `ConnectionStrings:Forms` for the API and run migrations with the command in the README.
