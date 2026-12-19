# Labrator to FormPlatform Integration

This guide covers only the Labrator connection to FormPlatform: forwarding the JWT, provisioning a platform or laboratory administrator, and using the form APIs. FormPlatform password or OTP login, user registration, and FormPlatform token issuance are outside this flow.

## Connection model

The user signs in to the Labrator panel. The frontend forwards that same **Labrator access token**, without exchanging or replacing it, to FormPlatform over HTTPS. FormPlatform validates it using the Direct Trust configuration for the Integration. The token is accepted only after the matching issuer, signing key, audience, and Integration have been configured in FormPlatform.

Send these headers on every management or Runtime request:

```http
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience registered for the Integration>
```

The frontend must not put the JWT in a URL or request body. It obtains the token from the normal Labrator sign-in response and sends it as a Bearer token.

## One-time connection setup

A FormPlatform administrator must configure the Integration for Labrator in advance:

- The Integration is active and identifies the laboratory Tenant.
- Direct Trust is enabled.
- Labrator's issuer, RSA public key or HS256 secret reference, and expected audience are registered as a Trusted Issuer.
- The audience sent in `X-Integration-Audience` is allowed for the Integration.
- The Integration has the permissions required for provisioning and the APIs it will use.

FormPlatform Direct Trust supports RS256/RS384/RS512 and HS256 when explicitly allowed for the Trusted Issuer. For HS256, the secret is configured only in FormPlatform server-side secret configuration; the frontend continues sending the same Bearer token and headers. If the HS256 JWT has no `kid`, configure exactly one HS256 key for that issuer. These administrative settings and keys do not belong in the frontend. The frontend sends only the agreed Integration ID and audience in the request headers.

The Labrator token must be a JWT signed by a trusted key and contain valid `iss`, `aud`, `exp`, `sub`, `jti`, and `client_id` values. A `kid`, when present, must match the trusted key. Identity claims required by this flow:

| Claim | Requirement | Purpose |
|---|---|---|
| `sub` | Required | Stable Labrator user identifier; combined with `iss` it identifies the external user. |
| `phone_number` | Required | Finds or creates the local FormPlatform user. It must be valid and stable. |
| `email` | Optional | Stored as the user's email; provisioning can proceed without it. |
| `lab_id` | Required for Tenant Admin | Stable laboratory GUID. It must equal the Tenant ID configured on the Integration. |
| `scope` | Depends on the request | Request scope, which must be allowed by Direct Trust configuration. |

FormPlatform links Labrator identity to a local PlatformUser by `(iss, sub)`. It does not issue a new FormPlatform token, create a password, or request a one-time code. If `email` is absent, FormPlatform may store a reserved non-contact email for a newly created local account; do not use it for email delivery.

## Provision the administrator

Call the endpoint with that administrator's own Labrator JWT. The endpoints have no request body. Repeating a call for the same external identity finds the same account and ensures the required role.

### FormPlatform platform administrator

For a user who manages platform-level base forms:

```http
POST /api/v1/provisioning/platform-admin
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

Required Integration permission: `identity.platform_admin.provision`.

Example response:

```json
{
  "platformUserId": "00000000-0000-0000-0000-000000000010",
  "tenantId": null,
  "provisioningType": "platform-admin"
}
```

### Laboratory administrator (Tenant Admin)

For a laboratory administrator, `lab_id` in the token must be the laboratory's stable GUID and equal the Tenant ID configured on the Integration:

```http
POST /api/v1/provisioning/tenant-admin
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

Required Integration permission: `identity.tenant_admin.provision`.

Example response:

```json
{
  "platformUserId": "00000000-0000-0000-0000-000000000020",
  "tenantId": "00000000-0000-0000-0000-0000000000A1",
  "provisioningType": "tenant-admin"
}
```

If a Tenant with that GUID does not exist, FormPlatform creates it and adds the user as `TenantAdmin`. Repeating the call with the same GUID and external identity does not create another Tenant or membership. A `lab_id` that differs from the Integration's configured Tenant is rejected.

After provisioning, keep using the same Bearer token. Form management APIs resolve the external identity to the local PlatformUser and read the user's role and Tenant from FormPlatform. A non-administrator who only submits a form does not need administrator provisioning; they use Runtime with the Runtime scopes and permissions.

## Scopes and permissions for subsequent APIs

The user scopes in the JWT and the Integration permissions are independent checks. Both must allow the requested endpoint.

| Operation | User JWT scope | Integration permission |
|---|---|---|
| Provision platform administrator | `identity.platform_admin.provision` | `identity.platform_admin.provision` |
| Provision Tenant administrator | `identity.tenant_admin.provision` | `identity.tenant_admin.provision` |
| Manage platform base forms | `form.platform.manage` | `form.platform.manage` |
| Manage Tenant forms | `form.tenant.manage` | `form.tenant.manage` |
| Fetch a form for completion | `form.runtime.access` | `form.runtime.access` |
| Submit a form response | `submission.create` | `submission.create` |

Labrator must put user scopes in the standard `scope` claim. A FormPlatform administrator configures Integration permissions. Granting a scope in the JWT alone does not grant permission to the Integration, and vice versa.

## Form requests after provisioning

The platform administrator manages platform base forms through `/api/v1/platform/forms`. A laboratory administrator uses `/api/v1/forms` to view available forms and customize forms within that laboratory. Tenant responses and customizations belong to that Tenant; base forms are stored at Platform level.

The frontend that displays a form resolves it in Runtime by `namespace` and `locationKey`:

```http
GET /api/v1/runtime/forms/resolve?namespace=labrator&locationKey=sample-order
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

`namespace` and `locationKey` must match a published form. Use the returned `formId` and `versionId` to submit the response:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
Content-Type: application/json
```

```json
{
  "data": {
    "patientName": "Example"
  }
}
```

The frontend must not set `tenantId`, `integrationId`, `issuer`, or `externalSubjectId` in the submission body. FormPlatform derives the Tenant and respondent identity from the Integration and validated token. Respondents do not need an administrator role to submit; the Runtime scope and Integration permission are required.

## Recommended sequence

1. A FormPlatform administrator configures the Integration and Direct Trust prerequisites.
2. The Labrator platform administrator calls `POST /api/v1/provisioning/platform-admin` with their own token.
3. Each laboratory administrator calls `POST /api/v1/provisioning/tenant-admin` with their own token.
4. Administrators call form-management APIs with that same Bearer token.
5. Labrator users fetch published forms and submit responses through Runtime with their own Bearer token.

API errors use FormPlatform's shared `application/problem+json` contract. Provisioning responses use the JSON shapes shown above and do not issue a token.
