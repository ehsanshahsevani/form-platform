# External Identity Integration and Administrator Provisioning

This document describes the current Labrator-to-FormPlatform integration. Labrator users do not create a separate FormPlatform password or sign in again to use the Forms APIs. Labrator issues the user identity; FormPlatform validates the token against the Integration configuration and links external administrators to local accounts and authorization records for management operations.

## Three identity types

1. **An internal FormPlatform management user** is a `PlatformUser` with a mobile number and email. Internal sign-in uses Identity password or OTP APIs and issues a FormPlatform management token.
2. **An external Labrator administrator** is identified by a signed Labrator JWT. FormPlatform stores a local `PlatformUser` and an `(issuer, sub)` link for management authorization. It does not issue a FormPlatform password or session for this person.
3. **An external form respondent** is identified at Runtime by `(IntegrationId, ExternalSubjectId)`. Respondents do not need a `PlatformUser`; submissions remain owned by the Tenant associated with the Integration.

The Integration Client identifies the machine boundary of each request. Direct Trust checks the Integration's status and permissions, trusted issuer and key, audience, scopes, and Tenant for every request.

## Internal FormPlatform administrator sign-in

The separate internal sign-in flow remains available:

- `POST /api/v1/identity/login/password` signs in with a mobile number and password.
- `POST /api/v1/identity/login/otp/request` and `POST /api/v1/identity/login/otp/verify` provide OTP sign-in.
- After verification, sign-in returns a short-lived selection ticket. The user selects a Tenant or platform scope and consumes the ticket to obtain a FormPlatform management token.
- `POST /api/v1/identity/refresh` rotates tokens. Logout, password change, and `me` endpoints are also available in Identity.

This token has `token_purpose=management` and is different from a Labrator-issued JWT. Public registration is not part of this flow.

## Labrator flow: token to management authorization

The Labrator frontend sends the same access token to FormPlatform. No second sign-in, token exchange, or FormPlatform password is required. Requests include:

```http
Authorization: Bearer <Labrator access token>
X-Integration-Id: <Integration GUID>
X-Integration-Audience: <audience registered for the Integration>
```

FormPlatform validates the token against the trusted issuer and key configured for that Integration. RS256/RS384/RS512 and HS256 are supported and must be explicitly enabled in that issuer allowlist. Keep HS256 secrets in the host Secret Store or environment configuration; management APIs accept only a secret reference and the database never stores the secret. Configure exactly one HS256 key for an issuer when its JWT has no `kid`. The signature, allowed algorithm, issuer, audience, validity period, `token_purpose=external_respondent`, `sub`, `jti`, `client_id`, and scopes must be valid; a `kid`, when present, must match the trusted key, and `typ=at+jwt` is checked when supplied. The token must include `phone_number`; `email` is optional. Each required scope must be allowed by both the JWT and the Integration permissions.

To apply local management authorization, the provisioning operation links the external identity to a local user once. The link key is the exact `(issuer, sub)` pair. On later Forms management requests, FormPlatform resolves the link and uses the local subject for role and membership checks. Runtime requests retain the external subject.

```mermaid
sequenceDiagram
    participant UI as Labrator admin UI
    participant FP as FormPlatform API
    participant Trust as Direct Trust validation
    participant Identity as Local identity and roles
    UI->>FP: Bearer token + Integration headers
    FP->>Trust: Validate JWT and scope/permission
    Trust-->>FP: Valid issuer, sub, phone, and optional email/lab_id
    FP->>Identity: Provision account and role on first request
    Identity-->>FP: PlatformUser and Tenant/membership
    FP-->>UI: Provisioning result and identifiers
    UI->>FP: Later Forms management request with same Bearer token
    FP->>Identity: Resolve (issuer, sub) link and check role/membership
    Identity-->>FP: Local PlatformUser and authorization
    FP-->>UI: Response scoped to Tenant or Platform
```

## The two provisioning endpoints

Both endpoints are bodyless `POST` requests using the same Bearer and Integration headers. Responses contain `platformUserId`, `tenantId`, and `provisioningType`; these endpoints do not issue FormPlatform tokens.

| Endpoint | Action | Required token scope and Integration permission |
|---|---|---|
| `/api/v1/provisioning/platform-admin` | Ensure a PlatformUser and assign the `PlatformAdmin` role | `identity.platform_admin.provision` |
| `/api/v1/provisioning/tenant-admin` | Ensure a PlatformUser, Tenant, and active `TenantAdmin` membership | `identity.tenant_admin.provision` |

Provisioning only establishes the role relevant to that operation. To manage forms, a platform administrator also needs `form.platform.manage` in both token scope and Integration permissions; a Tenant administrator needs `form.tenant.manage`. Suggested Labrator `formplatform_scope` claim values are:

```text
Platform admin: identity.platform_admin.provision form.platform.manage
Tenant admin:   identity.tenant_admin.provision form.tenant.manage
```

Normal Runtime scopes still come from `Jwt:FormPlatformScopes`. Labrator reads per-user scopes from ASP.NET Identity claims whose exact type is `formplatform_scope`, combines them with the global scopes, and places them in the signed token's `scope` claim. Integration permissions are configured independently; a token scope alone does not grant access.

## Laboratory Tenant binding

The Tenant administrator token must contain `lab_id=<stable laboratory GUID>`. FormPlatform rejects a non-GUID or empty GUID. Tenant provisioning requires `lab_id` to equal the `TenantId` registered on the Integration.

On first provisioning, `lab_id` becomes the Tenant primary key. The initial Tenant code is `labrator-{GUID without hyphens}`, and the initial display name is `Laboratory {GUID}`. An existing Tenant with the same ID is reused. The user's membership is created; an existing membership is changed to `TenantAdmin` and reactivated if suspended. A revoked membership cannot be reactivated and currently causes an error.

Identity and Tenant are stored through separate persistence contexts. A failure between those steps may leave the identity link in place; retrying the request finishes the remaining work. Requests are designed to be idempotent. Linking to an existing account matches the canonical mobile number and relies on the trusted issuer's data; no separate `phone_verified` claim is checked. If a new PlatformUser is created and the token has no email, the current model's required email value is filled with `external-{GUID}@labrator.invalid`; this is not a contact address.

## Requests after provisioning

- `/api/v1/forms...` uses the `management-or-external` policy for Tenant form management. Direct Trust requires the `(issuer, sub)` link in addition to scope and permission; the endpoint filter then checks active `TenantAdmin` membership for the request Tenant.
- `/api/v1/platform/forms...` accepts the same external path but the local endpoint filter requires the `PlatformAdmin` role.
- Runtime has a separate path and identifies respondents by the external subject; the Tenant is resolved from the Integration. If an optional `lab_id` is present in the Runtime token, it must match the Integration Tenant.
- Tenant administration and Integration configuration still use the internal FormPlatform management-token flow. Administrator provisioning does not delegate membership administration or Integration configuration to Labrator.

Current role checks use role and membership records stored in FormPlatform. OpenFGA is not included in this change; replacing these checks with OpenFGA remains future work.

## Setup and operational status

1. Apply the `AddExternalPlatformIdentities` migration to the Identity database.
2. Configure Labrator with the RSA private key, `kid`, issuer, audience, client ID, and Runtime/FormPlatform scopes. The private key is not placed in FormPlatform.
3. Register the matching public key, issuer, and audience as a Trusted Issuer for the Integration; enable Direct Trust and allow the required Integration permissions.
4. Add per-user `formplatform_scope` claims and the Tenant administrator's `lab_id` claim in Labrator.
5. Call the appropriate provisioning endpoint twice, then call the Forms management API with the same token.

The code in both repositories builds, but this document does not claim that the migration has been applied to your database or that live HTTP requests have been verified. Before operational use, verify JWT/Integration configuration and provisioning and Forms management requests in a test environment.

Issuer-side documentation: `laboratory-back/docs/formplatform-token-integration.md`.
