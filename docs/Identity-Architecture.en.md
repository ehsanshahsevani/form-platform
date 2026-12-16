# FormPlatform Identity Architecture

## Responsibility and identity types

Identity manages FormPlatform management accounts, sessions, and token lifecycle. The system keeps three identities separate:

1. A `PlatformUser` is an internal FormPlatform management account.
2. A Labrator administrator is identified by an external JWT. After validation, the exact `(issuer, sub)` pair is linked to a local `PlatformUser` so FormPlatform can check its management roles.
3. A Runtime form respondent is identified externally by `(IntegrationId, ExternalSubjectId)` and does not need a `PlatformUser` to submit a response.

The Integration Client identity also binds a request to a registered Integration, Tenant, and permission set. External JWT validation and issuer/key trust belong to the Integration boundary; Identity does not store Integration keys or credentials.

## PlatformUser and roles

`PlatformUser` contains an Iranian mobile number, normalized email, credential and account status, email verification time, and creation/update timestamps. The mobile number is the login identifier and is normalized to ten ASCII digits without a trunk or country prefix, for example `9172033053`. Email is not a login identifier. The current model does not contain personal profile data.

Account status is independent of Tenant membership. `PlatformAdmin` is a platform-level role; `TenantAdmin` and `TenantMember` are Tenant membership roles. Identity does not own Tenant membership. TenantManagement stores membership and role records and management endpoint filters check them.

## Internal sign-in and management tokens

The internal API supports mobile/password and OTP sign-in, password recovery, refresh, logout, password change, and current-user lookup. After sign-in validation, scope selection uses a short-lived ticket so the user can select a Tenant or Platform scope. FormPlatform then issues a management token with `token_purpose=management`. Public registration is disabled.

Do not confuse this internal token with a Labrator JWT: issuer, audience, signing key, purpose, and issuance flow differ. See [Authentication Flow](Authentication-Flow.en.md) and [Token Contract](Token-Contract.en.md) for the internal endpoints and token claims.

## External Labrator administrators and local provisioning

The Labrator frontend sends the same Labrator-issued Bearer token with `X-Integration-Id` and `X-Integration-Audience`. FormPlatform validates the signature, issuer, audience, algorithm, token lifetime, `kid`, token purpose, subject, and scopes using the Integration's Direct Trust configuration. A required permission must exist both in the signed token scope and the Integration permissions.

Two provisioning endpoints link the external account to a local `PlatformUser`:

- `/api/v1/provisioning/platform-admin` ensures the identity link and local `PlatformAdmin` role.
- `/api/v1/provisioning/tenant-admin` ensures the identity link, Tenant matching `lab_id`, and active `TenantAdmin` membership.

The external link is stored by `(issuer, sub)`. If a local user with the token's mobile number is found, FormPlatform links that account; otherwise it creates a passwordless account. If email is absent, the required local email value uses a reserved `@labrator.invalid` address. This flow does not issue a FormPlatform password or management token.

Provisioning scopes and Forms management scopes are distinct: `identity.platform_admin.provision` or `identity.tenant_admin.provision` for provisioning, and `form.platform.manage` or `form.tenant.manage` for Forms operations. A Tenant administrator must carry `lab_id` as a GUID matching the Tenant bound to the Integration.

For later Forms management requests, Direct Trust resolves `(issuer, sub)` to the local PlatformUser. The endpoint filter checks the `PlatformAdmin` role or active `TenantAdmin` membership. Runtime requests keep the external subject and derive the Tenant from the Integration; Runtime respondents do not receive local accounts.

## Persistence and module boundaries

`ExternalPlatformIdentities` links issuer and subject to a PlatformUser and enforces uniqueness for the pair. Its migration is `AddExternalPlatformIdentities`. Identity and Tenant data use separate persistence contexts; retrying a provisioning request completes remaining work if a failure occurred between those steps.

External management identity linking is an Identity contract, while external token validation and Integration permissions belong to Integration and membership belongs to TenantManagement. Direct Trust is used for Runtime and the defined Forms management and provisioning endpoints; it is separate from FormPlatform's internal Token Exchange flow.

Current role checks use local FormPlatform records. OpenFGA is not used in this flow yet. See [External Identity Integration and Administrator Provisioning](External-Identity-Provisioning.en.md) for claims, request order, and deployment prerequisites.
