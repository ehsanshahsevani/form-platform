# Operational API Status

This document records the current state of authentication, tenant, and integration APIs. A generated migration or successful build does not mean an end-to-end flow is ready.
Older reports are retained below as history; the “Current status” and “Latest SQL Server run” sections are authoritative for the current state.

## Current status as of 2026-12-11

The full solution build succeeded with zero warnings and errors. The complete `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` run used the configured connection string in the child process without displaying its value and reported **176 passed, zero failed, and zero skipped**. SQL Server tests created temporary databases for all four DbContexts, applied each baseline migration and upgraded to the latest migration, and passed Forms persistence and Identity refresh-token history checks.

This verifies the tested migrations and persistence paths on SQL Server. It does not mean every Identity, Tenant, Integration, Token Exchange, and Direct Trust scenario has been exercised end-to-end from a live API host to the database. Those flows still need an end-to-end run in the delivery environment with the required test issuer/SMS dependencies. No migration was applied to the configured persistent database.

## Audit summary

| Capability | Status | Evidence/limit |
|---|---|---|
| Modular Monolith boundaries, projects, and DI | Implemented but Not Verified | The solution build and available tests pass; SQL-connected startup and E2E were not run |
| Password Login, password hashing, management JWT | Implemented but Not Verified | Password/OTP service and management API tests ran; database-backed login was not exercised |
| Login and Runtime rate limits | Implemented but Not Verified | Rate-limit configuration exists; no dedicated HTTP threshold test ran |
| OTP, hashing/expiry/attempt policy | Implemented but Not Verified | OTP service tests passed and the Development sender exists; Production SMS is unavailable |
| Refresh rotation, reuse detection, logout | Implemented and Verified | Service and SQL Server tests passed for history retention, replay detection, and session revocation |
| Platform Admin bootstrap | Implemented but Not Verified | Explicit CLI mode and settings exist; not run in this review |
| Tenant selection and active-membership checks | Implemented but Not Verified | Resolver tests and part of Tenant selection ran; the SQL-backed resolver remains unverified |
| Tenant and Membership management | Implemented but Not Verified | 14 unit tests passed; full live API and SQL Server E2E was not run |
| Integration creation and Token Exchange | Implemented but Not Verified | 59 Integration tests and the HTTP Basic credential-format test passed; exchange with an external Issuer and SQL were not run |
| Issuer management and flow activation | Implemented but Not Verified | Domain/Application tests passed; real HTTP/network and JWKS retrieval were not exercised |
| Integration management, permission replacement, credential issue/rotation/revocation | Implemented but Not Verified | Domain/Application tests passed; management endpoints were not exercised against SQL Server |
| Direct Trust Runtime | Implemented but Not Verified | Implementation exists; real external tokens, HTTP, and E2E for this path were not run |
| Management vs respondent token separation | Implemented but Not Verified | Management tokens carry the `management` purpose claim and shared policies require it on management endpoints; the HTTP test rejecting a Runtime token now runs and passes |
| Form Draft/Publish/Schema Validation | Implemented and Verified | Domain and API tests ran; SQL Server persistence, constraints, tenant filters, and concurrency were also tested; live-host E2E was not run |
| Public Runtime and anonymous Submission | Implemented but Not Verified | HTTP tests for anonymous retrieval/submission and forged identity rejection passed; Runtime E2E with a real database was not run |
| AuthenticatedIntegration Runtime and respondent persistence | Implemented but Not Verified | Token Exchange revalidation, scopes, and Subject/Integration/Issuer persistence were added; DB/E2E was not run |
| Four DbContext migrations on SQL Server | Implemented and Verified | Baseline and upgrade migrations for all four contexts ran against separate empty temporary databases; the persistent configured database was not changed |
| Production SMS | Blocked by External Dependency | Provider and Production configuration are unavailable |
| Full Unit/Integration/SQL test suite | Passed | 176 passed, zero failed, and zero skipped; includes SQL Server migration and persistence tests |

## Management authentication

Base path: `/api/v1/identity`

| Method and path | Purpose | Status |
|---|---|---|
| `POST /login/password` | Login with canonical mobile number and password | Implemented |
| `POST /login/otp/request` | Request login OTP | Implemented; only a Development sender exists |
| `POST /login/otp/verify` | Verify OTP and receive scope-selection ticket | Implemented |
| `POST /password-recovery/otp/request` | Request recovery OTP | Implemented; only a Development sender exists |
| `POST /password-recovery` | Set a new password after OTP verification | Implemented |
| `POST /refresh` | Rotate refresh token | Implemented; replay handling needs persistence testing |
| `POST /logout` | Revoke current session | Implemented |
| `POST /logout-all` | Revoke all sessions for current user | Implemented |
| `POST /password/change` | Change password using current password | Implemented |
| `GET /me` | Read current account | Implemented |

Login returns a `selectionTicket`. Call `POST /api/v1/tenant-access/available` with the ticket, then select one of:

- `POST /api/v1/tenant-access/select` to obtain a token scoped to an active Tenant.
- `POST /api/v1/tenant-access/select-platform` to obtain a Platform Admin scoped token.

Tenant selection accepts a `tenantId`, but the service only accepts an active membership belonging to the authenticated user. The ticket is short lived and single use.

## Tenant and roles

Tenant, membership, and Platform Admin role data use `TenantManagementDbContext`. The authenticated resolver reads `tenant_id` from the signed token and rechecks active membership in SQL Server. `PlatformAdmin` remains separate from Tenant roles.

The initial migration is under `src/Modules/TenantManagement/FormPlatform.TenantManagement.Infrastructure/Migrations`. Tenant management routes under `/api/v1/platform/tenants` require a Platform Admin role verified from the database. Tenant creation also creates Tenant Admin membership for its creator. An active Tenant Admin can list members and invite an existing active platform account by mobile number, then change membership roles or statuses within the current Tenant. Invitations are accepted at `/api/v1/tenant-access/accept-invitation` using a single-use Selection Ticket. Tenant-management unit tests passed, and its migration ran against a temporary SQL Server database. The full live API flow from Platform Admin through invitation acceptance remains untested end-to-end.

## Integration and federated authentication

The initial Integration migration is under `src/Modules/Integration/FormPlatform.Integration.Infrastructure/Migrations`. Repository persistence, hashed client credentials, `client_secret_basic` authentication, and external Subject JWT validation against pre-registered public keys are implemented.

`POST /connect/token` accepts `application/x-www-form-urlencoded` and HTTP Basic client authentication. `audience` or `resource` can be used; if both are supplied they must match exactly. A `resource` URI is accepted only when that exact URI is registered as an allowed Integration Audience. External JWTs require an active Issuer, permitted Audience, `kid`, and trusted RSA key; keys can come from static configuration or the registered Metadata/JWKS endpoint for that Issuer. Network retrieval is restricted to HTTPS on port 443, disables redirects and proxies, connects only to public IPs, bounds response size, and caches results. Exchange tokens use the same key ring as JWT Bearer validation and carry `typ=at+jwt`; `Authentication:Jwt:RuntimeAudiences` controls their permitted audiences.

`/api/v1/integrations` lets Tenant Admins list/read Integrations, rename them, change status, replace Permission grants, issue and list credential metadata, rotate and revoke credentials, manage trusted Issuers/public keys, and toggle Token Exchange/Direct Trust. Raw secrets appear only in the issue/rotation response; rotation revokes the old secret in the same persistence operation. Every operation resolves the Integration within the active Tenant.

## Form Runtime

`Public` and `AuthenticatedIntegration` access modes are stored on `FormVersion`; the default is `AuthenticatedIntegration`. Publishing a version activates its Form. Public routes `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` and the corresponding `POST .../submissions` accept only a Published public version belonging to an active Form. Integration routes under `/api/v1/runtime` require a valid FormPlatform token; reading a form requires `form.runtime.access`, while submitting requires `submission.create`.

Each exchanged token is rechecked against the current Integration and Tenant during requests. The Integration and Issuer must remain active, and its scopes must remain permitted. Public submissions have no respondent identity. Integration submissions take Subject, Integration, and Issuer from validated claims; the request body cannot set them. Forms migrations ran and were inspected through SQL Server tests on temporary databases; they were not applied to the persistent configured database.

Direct Trust is connected to Runtime through a separate authentication scheme. Runtime callers send an external Bearer JWT plus `X-Integration-Id` and `X-Integration-Audience`. These headers select registered configuration; cryptographic and claims validation uses the Integration's trusted Issuer, keys, audiences, and permissions. The backend then constructs respondent identity from the validated context and rechecks active Tenant/Integration and current permissions. Resolver unit/integration tests ran and passed; the live API and E2E flow with a test Issuer have not run.

## Applying migrations

Four DbContexts have independent migrations. Forms includes its initial migration and migrations for Access Mode and Submission identity. SQL Server tests against temporary empty databases passed for the baseline and upgrade through the latest migration for all four contexts. The configured persistent database was intentionally left unchanged. To apply migrations to that persistent local database, run:

```bash
dotnet ef database update --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext
dotnet ef database update --project src/Modules/TenantManagement/FormPlatform.TenantManagement.Infrastructure/FormPlatform.TenantManagement.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context TenantManagementDbContext
dotnet ef database update --project src/Modules/Integration/FormPlatform.Integration.Infrastructure/FormPlatform.Integration.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IntegrationDbContext
dotnet ef database update --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext
```

Configure the connection string under `ConnectionStrings:Identity`, `ConnectionStrings:TenantManagement`, or `ConnectionStrings:Integration`; each falls back to Forms if absent. Never place secrets in documentation or source control.

For local development, use User Secrets:

```bash
dotnet user-secrets init --project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj
dotnet user-secrets set "ConnectionStrings:Forms" "<enter the connection string locally>" --project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj
```

The workflow in `.github/workflows/ci.yml` uses a GitHub Actions secret named `FORMPLATFORM_SQLSERVER_PASSWORD` for its temporary SQL Server. Define this secret in repository settings; its value is not stored in the workflow file.

Initial administrator bootstrap only runs with the explicit `--bootstrap-platform-admin` argument and reads `Identity:Bootstrap:Enabled`, `PhoneNumber`, `Email`, and `Password` from configuration. Do not leave bootstrap enabled in Production.

## Delivery limitations

- No Production SMS provider has been selected or configured; OTP delivery fails closed in Production.
- Runtime rate limiting defaults to 120 requests per 60 seconds per IP and can be changed under `RateLimiting:Runtime`.
- SQL Server migration tests for all four DbContexts and SQL persistence tests for Forms and Identity passed against temporary databases. The persistent configured database was not migrated.
- The latest full run reported 176 passed, zero failed, and zero skipped. Live-host E2E limitations are recorded below.
- All 14 Tenant Management unit tests passed; the full Tenant/Membership management flow has not been run end-to-end through the live API and SQL Server.
- Direct Trust now has a Runtime path, but its end-to-end scenarios were not run; this version is not ready for final Frontend or connected-system delivery.

## Latest verification run

Date: 2026-12-11

| Check | Command or method | Status | Result |
|---|---|---|---|
| Full solution build | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings |
| Build after adding versioned form access mode | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings |
| Build after Runtime audience and shared key-ring changes | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings; new tests were compiled but not executed |
| Build after trusted-Issuer and flow-management APIs | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings; Integration management tests have not been run |
| Build after public Runtime and Submission identity | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings |
| Build after rechecking Tenant Admin role for Forms/Integration management | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings |
| Build after OpenAPI security metadata and Submission domain tests | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings; tests were compiled only |
| Build after Integration and credential management APIs | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings; tests compiled but did not run |
| Build after Tenant and Membership management APIs | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and zero warnings; all test projects compiled |
| Build after invitation discovery and last-admin guard | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and warnings; Tenant management unit tests compiled |
| Build after connecting Direct Trust to Runtime | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and warnings; authentication scheme and OpenAPI headers compiled |
| Build after moving/configuring the rate limiter | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero errors and warnings |
| Forms model/migration synchronization | `dotnet ef migrations has-pending-model-changes --no-build --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext` | Passed | Model matches the latest migration; the EF CLI is one patch behind the runtime |
| Model/migration synchronization for all four DbContexts | Ran `migrations has-pending-model-changes` for Identity, TenantManagement, Integration, and Forms | Passed | All four reported no changes since their latest migration; EF CLI is 10.0.14 and runtime is 10.0.15 |
| Generate idempotent scripts for all four DbContexts | Ran `dotnet ef migrations script --idempotent --no-build` for each context | Passed | Scripts were generated under `/tmp/formplatform-*-idempotent.sql`; they were not applied to SQL Server |
| Solution tests | `dotnet test FormPlatform.slnx --no-build -m:1 -v:normal` | Blocked | Before tests ran, VSTest could not create its local socket: `SocketException (13): Permission denied`; test results remain unverified |
| Repeated solution tests | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | All five test assemblies stopped before tests started with the same socket permission error |
| Tests after Tenant management APIs | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | All five test assemblies stopped with `SocketException (13): Permission denied`; no assertion ran |
| Tests after final Tenant management changes | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | VSTest could not create its local listener; no tests started |
| Tests after Direct Trust Runtime wiring | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | All five assemblies stopped before assertions with `SocketException (13): Permission denied` |
| Apply Forms migrations | `dotnet ef database update --no-build --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext` | Blocked | SQL Server connection failed with `SocketException (13): Permission denied`; database was not changed |
| Docker access | `docker ps` | Blocked | Access to the Docker socket was denied |
| Local SQL Server access | Check for a listener on TCP 1433 | Blocked | No local listener was observed; no migration or query was run |
| Database migration state | `database update` or history query | Not Run | No database was changed during this review |

All four EF models match their snapshots, and idempotent SQL scripts were generated. These checks only validate migration generation; SQL Server schema and foreign keys remain unverified.

The additive `AddFormVersionAccessMode` migration was generated. Its database default for existing rows is `AuthenticatedIntegration`; applying and inspecting it on SQL Server still requires database access.

The `AddSubmissionRespondentIdentity` migration was generated with EF tooling. Its database constraint requires each Submission to have either no respondent identity or all three of `ExternalSubjectId`, `IntegrationId`, and `Issuer`. Forms model/migration synchronization was checked with `dotnet ef migrations has-pending-model-changes`; this does not replace applying the migration to SQL Server.

`appsettings.json` is visible in three Git commits, and Connection String configuration is present in HEAD and the working tree; its value is not printed here. `.gitignore` does not exclude `appsettings.json`, and the file is tracked. The user explicitly confirmed this is not considered a security problem for this task and asked to retain the connection; I therefore did not remove it, rewrite history, or rotate the credential. No secret value is included in this document.

## Additional verification on 2026-12-11

| Check | Command or method | Status | Result |
|---|---|---|---|
| Final solution build after adding Token Exchange resource tests | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | After fixing the `Integration` namespace/type name collision in the test file, zero warnings and zero errors |
| Build after adding membership detail retrieval and formatting fixes | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; Tenant management tests also compiled |
| Build after adding Trusted Issuer trust-setting updates | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; Integration domain and management tests compiled |
| Model/migration synchronization for all four DbContexts | Ran `dotnet ef migrations has-pending-model-changes --no-build` for Forms, Identity, TenantManagement, and Integration | Passed | All four contexts reported no model changes; EF Tools is 10.0.14 while the runtime is 10.0.15 |
| Final solution test run | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | All five assemblies stopped before tests began with `SocketException (13): Permission denied` while VSTest created its local listener; zero assertions ran, so test results remain unverified |
| Tests after adding membership detail and Trusted Issuer updates | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | The same VSTest permission error stopped all five assemblies before any test or assertion ran |
| Build after adding the Public Runtime HTTP test | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; the new test compiled |
| Build after separating Management and Runtime authorization | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; the Runtime-token rejection test for Identity and Platform endpoints also compiled |
| Build after connecting Metadata/JWKS resolution and RFC 9068 token type | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; JWKS and `typ=at+jwt` tests compiled |
| Fetch JWKS from a registered endpoint and reject mismatched metadata Issuer | `dotnet test tests/FormPlatform.Integration.UnitTests/FormPlatform.Integration.UnitTests.csproj --no-build --filter FullyQualifiedName~TrustedIssuerSigningKeyResolverTests -m:1 -v:minimal` | Blocked | VSTest stopped before tests with `SocketException (13): Permission denied`; no assertions ran |
| Reject Runtime token on Management endpoints | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~Runtime_token_cannot_access_management_endpoints -m:1 -v:minimal` | Blocked | VSTest stopped before test execution with `SocketException (13): Permission denied`; actual token rejection remains unverified |
| Dedicated Public Runtime HTTP test | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~Public_runtime_allows_anonymous_reads_and_submissions_without_accepting_identity_from_request -m:1 -v:minimal` | Blocked | VSTest stopped before test execution with `SocketException (13): Permission denied`; zero assertions ran, so Public Runtime behavior remains unverified |
| Text diff check | `git diff --check` | Passed | No whitespace errors reported |
| Frontend contract cross-check against mapped routes | Reviewed API `MapGet/MapPost/MapPut/MapDelete` registrations against DTO/status tables | Passed | Request/response types and success status are documented for Identity, Tenant, Forms, Runtime, Integration, Token Exchange, and Health; this is a static cross-check, not a live Swagger/API verification |

New Token Exchange tests cover a registered resource, an unregistered resource, and a mismatched Audience/Resource pair. A dedicated API test also covers Public Runtime from Public Form creation through anonymous retrieval and Submission with forged identity fields in the request; it compiled but the test runner could not start it. The live API, SQL Server migrations, security scenarios, and end-to-end flows were not run in this environment; this version is not yet verified for operational handoff or final Frontend acceptance.

Static security review (not an execution claim): management JWT validation in `RsaJwtKeyRing` uses RSA-SHA256 and validates issuer, audience, and lifetime; startup rejects missing signing keys outside Development. Management tokens carry the `management` purpose claim, and a shared authorization policy requires it on Identity and management endpoints so `external_respondent` Runtime tokens are not accepted there. After rollout, existing management access tokens without this claim must be replaced by Refresh; newly issued tokens include it. CORS startup also rejects an empty origin allowlist outside Development. External keys may come from registered static RSA keys or the Issuer's configured Metadata/JWKS endpoint. Network retrieval uses HTTPS port 443, disables redirects/proxies, resolves and connects only to public IPs, limits documents to one MiB, and throttles refresh for unknown key IDs. These changes compiled, but their tests and the HTTP token-rejection test could not execute because VSTest could not create its local socket; static checks do not replace runtime security testing.

## Verification continuation on 2026-12-11

| Check | Command or method | Status | Result |
|---|---|---|---|
| Solution build after rejecting ambiguous duplicate JWKS keys | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors; regression test compiled |
| Duplicate `kid` and algorithm entries in JWKS | Added `Rejects_a_jwks_document_with_duplicate_key_ids_and_algorithms` | Not Run | Build compiled the test; focused execution was blocked before tests by VSTest `SocketException (13): Permission denied` |
| Generate idempotent migration SQL for Identity, TenantManagement, Integration, and Forms | `dotnet ef migrations script --idempotent --no-build` with each context's project and `--context` | Passed | Scripts generated for all four contexts; this did not connect to or change any database |
| Inspect Forms migration SQL constraints | Read generated Forms SQL script | Passed (static inspection) | Script contains tenant-aware Submission FKs to Forms and FormVersions plus the respondent-identity consistency check; these constraints are not verified in a live SQL Server |
| Apply migrations to the configured database(s) | `dotnet ef database update` for the four contexts | Blocked | Automatic approval review rejected the mutating database-update command because it targets configured databases; no update command ran and no database was changed |
| Final whitespace check | `git diff --check` | Passed | No whitespace errors reported |

The resolver now rejects an ambiguous JWKS document containing duplicate entries for the same key ID and algorithm instead of allowing ambiguous key selection. The code and regression test compile; runtime behavior remains unverified until the test runner can execute.

## Refresh-token reuse hardening on 2026-12-11

Static audit found that only a concurrent reuse race was detected: after a successful rotation, a later replay of the old token was simply reported as invalid because the old hash was discarded. Identity now persists a hash-only history in `AuthenticationRefreshTokens`. Each issue/rotation records the replacement hash in the same transaction as the session change, marks the prior hash consumed, and a recognized replay revokes the session. Logout and logout-all revoke the associated history entries. A legacy current token without a history row remains refreshable and is added to history on its first rotation.

| Check | Command or method | Status | Result |
|---|---|---|---|
| Solution build after refresh-token history implementation | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors |
| Identity model/migration synchronization | `dotnet ef migrations has-pending-model-changes --no-build --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext` | Passed | No pending model changes |
| Generate Identity idempotent SQL | `dotnet ef migrations script --idempotent --no-build --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext` | Passed | Generated SQL includes `AuthenticationRefreshTokens`, its Session FK, and unique token-hash index; the database was not changed |
| Identity service workflow tests (password success/failure, OTP request/consume/replay, refresh reuse) | `dotnet test tests/FormPlatform.Identity.UnitTests/FormPlatform.Identity.UnitTests.csproj --no-build --filter FullyQualifiedName~AuthenticationServiceTests -m:1 -v:minimal` | Blocked | VSTest failed to create its local socket before running any assertion; these tests are compiled only |
| SQL Server test for multi-generation replay detection and revocation | `dotnet test tests/FormPlatform.Identity.UnitTests/FormPlatform.Identity.UnitTests.csproj --no-build --filter FullyQualifiedName~AuthenticationSessionStoreSqlServerTests -m:1 -v:minimal` | Blocked | VSTest failed to create its local socket before running any assertion; no SQL assertion ran |

Historical note: when this section was first recorded, the migration IDs were `20261210094726_InitialIdentity` and the additive `TrackRefreshTokenReuse`. Real SQL Server migration testing later exposed multiple cascade paths in that baseline, so EF regenerated the Identity migrations from the corrected model. The current baseline is `20261211095742_InitialIdentity`, and refresh-token history is part of that baseline. Empty-database migration and upgrade through the latest version passed; the configured persistent database was not changed.

## Token Exchange Basic authentication review on 2026-12-11

Static review of `POST /connect/token` found that the client identifier and secret were decoded with `Uri.UnescapeDataString` after Base64 decoding. That does not convert `+` to a space, while RFC 6749 requires `client_secret_basic` values to be form-url-encoded before constructing the Basic credentials. Decoding now converts `+` to a space before decoding `%xx` escapes. Integration registration currently enables only `client_secret_basic`; `client_secret_post` and `private_key_jwt` do not have an operational Token Exchange endpoint path.

| Check | Command or method | Status | Result |
|---|---|---|---|
| Full solution build after Basic credential decoding fix | `dotnet build FormPlatform.slnx --no-restore -m:1` | Passed | Zero warnings and errors; the regression test compiled |
| Basic credential decoding for spaces, plus signs, and colons | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~TokenExchangeEndpointTests -m:1` | Blocked | VSTest could not create a local `TcpListener` before running the test (`SocketException (13): Permission denied`); no assertions ran |

The focused credential-decoding test subsequently ran as part of the full suite after VSTest was allowed to create its local socket, and it passed.

## Test suite run and database status on 2026-12-11

| Check | Command or method | Status | Result |
|---|---|---|---|
| Full solution build after HTTP-test and Basic credential fixes | `dotnet build FormPlatform.slnx --no-restore -m:1` | Passed | Zero warnings and errors |
| Test suite without SQL Server connection | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Passed | 173 Passed, zero Failed, 3 Skipped; Forms, Identity, Integration, and TenantManagement tests ran; Swagger exposes Public/protected Runtime security and Direct Trust headers |
| Migration synchronization for all four DbContexts | Ran `dotnet ef migrations has-pending-model-changes --no-build` for Forms, Identity, Integration, and TenantManagement | Passed | No pending model changes in any context; EF Tools 10.0.14 and Runtime 10.0.15 |
| SQL Server persistence and migration tests | Dedicated tests use unique temporary databases per context and delete them in `finally`; attempted full run with configured connection | Blocked | Automatic approval review rejected passing the connection to tests because they create and delete temporary databases; no SQL test ran and no database was changed |

All tests that could run passed after the VSTest socket permission was granted. Three SQL Server tests remain skipped: empty-database migration and upgrade for all contexts, Forms constraints and filters, and Identity refresh-token history. Completing this requires configuring the `FORMPLATFORM_SQLSERVER_PASSWORD` CI secret or a dedicated test connection permitted to create and drop temporary databases. The new migration test compiles but has not run. The workflow has not been run in GitHub.

## Latest SQL Server run

Date: 2026-12-11

| Check | Command or method | Status | Result |
|---|---|---|---|
| Full solution build | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | Zero warnings and zero errors |
| Full suite with SQL Server (two consecutive runs) | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` with `FORM_PLATFORM_SQL_CONNECTION` read locally into the child process | Passed | Both runs reported 176 passed, zero failed, zero skipped; the connection string value was not printed |
| Empty-database baseline and upgrade for Forms, Identity, Integration, and TenantManagement | `SqlServerMigrationTests.All_module_migrations_apply_to_empty_sql_server_databases` | Passed | Each context migrated a separate temporary database through its latest migration; tests deleted those databases in cleanup |
| Forms constraints, tenant filters, and concurrency | `SqlServerPersistenceTests.Sql_server_migrations_constraints_filters_and_concurrency_work` | Passed | SQL Server migration and persistence scenarios passed |
| Refresh-token rotation and replay detection | `AuthenticationSessionStoreSqlServerTests.Refresh_token_rotation_retains_history_and_detects_reuse` | Passed | Hash history, replay detection, and session revocation passed on SQL Server |
| SQL Server cascade-path issue | Regenerated the Identity baseline migration and linked selection tickets to Sessions through the composite key `(SessionId, PlatformUserId)` | Passed | Empty-database migration confirmed that the foreign keys no longer create multiple cascade paths |
| Migration on the configured persistent database | Not run | Not Run | Tests used only random temporary databases; no persistent database was migrated |
| Live API and full SQL-backed E2E | Not run | Not Run | API tests use TestServer and an in-memory repository; the full Login-to-Tenant/Integration/Runtime journey was not run in this turn |
| GitHub CI | Not run | Not Run | The workflow requires the `FORMPLATFORM_SQLSERVER_PASSWORD` secret in repository settings |
| Production SMS and real external Issuer | Not run | Blocked by External Dependency | No Production SMS provider or Production Issuer/key was configured; unit tests use controlled test inputs |

The empty-database migration and upgrade test is not a substitute for applying migrations to the persistent database, but it confirms that the current migrations for all four modules execute on SQL Server. Before final delivery, run the live API flows and Token Exchange/Direct Trust end-to-end with a controlled test Issuer.

## Connection string in Git

`src/Presentation/FormPlatform.Api/appsettings.json` is tracked by Git, and its current connection string matches HEAD; it was not removed or changed. The history check found a username/password SQL connection string in three commits. The same credential successfully connected to SQL Server for these tests, so it is currently valid. Per the request, the setting was retained and no history rewrite or credential change was performed. From a repository security perspective, a credential committed to Git should be treated as exposed and replaced with a new credential if remediation is required.
