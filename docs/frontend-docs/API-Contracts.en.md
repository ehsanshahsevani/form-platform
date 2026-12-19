# Frontend API Contract

See the dedicated [Form Builder Frontend Guide](Form-Builder-Frontend-Guide.en.md) for form editing, version lifecycle, field types, and respondent Runtime.

The local HTTP profile uses `http://127.0.0.1:5080`; the HTTPS profile uses `https://127.0.0.1:7081`. These ports are configured in `src/Presentation/FormPlatform.Api/Properties/launchSettings.json`. Scalar API Reference is available at `/scalar` and the OpenAPI JSON at `/swagger/v1/swagger.json`.

## Common API error format

API errors use Problem Details. Clients should use `status` and `code` for handling, and `title`/`detail` for display. `errors` is always an array; individual validation issues contain `code`, `path`, and `message`. Successful responses are not wrapped in an envelope: they return the DTO or `204 No Content`.

```json
{
  "type": "about:blank",
  "title": "The request is invalid.",
  "status": 400,
  "detail": "The form schema is invalid.",
  "instance": "/api/v1/forms/00000000-0000-0000-0000-000000000101/versions",
  "code": "Forms.InvalidSchema",
  "errors": [
    {
      "code": "field.type.unknown",
      "path": "pages[0].sections[0].fields[0].type",
      "message": "The field type is not supported."
    }
  ]
}
```

Unexpected exceptions return `500` with `code: internal.error`; exception details remain in server logs. `POST /connect/token` is a protocol-specific exception and returns `error` and `error_description` using the Token Exchange error format.

## Authentication and scope selection

| Method | Route | Authentication | Purpose |
|---|---|---|---|
| `POST` | `/api/v1/identity/login/password` | Anonymous | Login with mobile number and password |
| `POST` | `/api/v1/identity/login/otp/request` | Anonymous | Request OTP |
| `POST` | `/api/v1/identity/login/otp/verify` | Anonymous | Verify OTP and receive a selection ticket |
| `POST` | `/api/v1/identity/password-recovery/otp/request` | Anonymous | Request a password-recovery OTP |
| `POST` | `/api/v1/identity/password-recovery` | Anonymous | Set a new password using a valid OTP |
| `POST` | `/api/v1/identity/refresh` | Refresh token | Rotate a session |
| `POST` | `/api/v1/identity/logout` | Bearer | Revoke current session |
| `POST` | `/api/v1/identity/logout-all` | Bearer | Revoke all sessions |
| `POST` | `/api/v1/identity/password/change` | Bearer | Change password |
| `GET` | `/api/v1/identity/me` | Bearer | Read current user |
| `POST` | `/api/v1/tenant-access/available` | Selection ticket in body | List Tenants with active membership |
| `POST` | `/api/v1/tenant-access/select` | Selection ticket in body | Issue token for the selected Tenant |
| `POST` | `/api/v1/tenant-access/select-platform` | Selection ticket in body | Issue Platform scope token to a Platform Admin |
| `POST` | `/api/v1/tenant-access/accept-invitation` | Selection ticket in body | Accept a membership invitation and issue a Tenant-scoped token |

To recover a password, first send the phone number to `/password-recovery/otp/request`. The response contains a `challengeId` and expiry. Complete the flow by sending `challengeId`, `phoneNumber`, `code`, and `newPassword` to `/password-recovery`. Development may return a test code in the first response; Production does not.

```json
{
  "phoneNumber": "9172033053"
}
```

```json
{
  "challengeId": "00000000-0000-0000-0000-000000000001",
  "phoneNumber": "9172033053",
  "code": "123456",
  "newPassword": "<new-password>"
}
```

Invitation acceptance body:

```json
{
  "selectionTicket": "<selection-ticket>",
  "tenantId": "00000000-0000-0000-0000-000000000001"
}
```

## Tenant and Membership management

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/v1/platform/tenants` | Platform Admin | Create a Tenant and give its creator Tenant Admin membership |
| `GET` | `/api/v1/platform/tenants` | Platform Admin | List Tenants |
| `GET` | `/api/v1/platform/tenants/{tenantId}` | Platform Admin | Read Tenant details |
| `PUT` | `/api/v1/platform/tenants/{tenantId}` | Platform Admin | Rename Tenant; the code remains immutable |
| `PUT` | `/api/v1/platform/tenants/{tenantId}/status` | Platform Admin | Change Tenant status |
| `GET` | `/api/v1/tenant-management/members` | Active Tenant Admin | List members in the active Tenant |
| `GET` | `/api/v1/tenant-management/members/{membershipId}` | Active Tenant Admin | Read a membership in the active Tenant; another Tenant's membership returns `404` |
| `POST` | `/api/v1/tenant-management/members/invitations` | Active Tenant Admin | Invite an existing account by mobile number |
| `PUT` | `/api/v1/tenant-management/members/{membershipId}/role` | Active Tenant Admin | Change a Tenant role |
| `PUT` | `/api/v1/tenant-management/members/{membershipId}/status` | Active Tenant Admin | Activate, suspend, or revoke membership |

Public registration through invitation is not implemented. The invited mobile number must already belong to an active account; that user accepts with a single-use Selection Ticket.

Create Tenant body:

```json
{
  "code": "acme",
  "name": "Example company"
}
```

Invite an existing user:

```json
{
  "phoneNumber": "9172033053",
  "role": "TenantMember"
}
```

Supported roles are `TenantAdmin` and `TenantMember`. Membership status can be set to `Active`, `Suspended`, or `Revoked`; Revoked cannot be restored. A request that would remove the last active Tenant Admin returns `409`.

Password login body:

```json
{
  "phoneNumber": "09123456789",
  "password": "<password>"
}
```

OTP DTOs are defined in `AuthenticationContracts.cs`. A Development response may include `developmentCode`; Production does not expose it. The UI must not depend on that property.

Selection tickets are short-lived and single-use. Select a Tenant with:

```json
{
  "selectionTicket": "<selection-ticket>",
  "tenantId": "00000000-0000-0000-0000-000000000001"
}
```

Send the returned token as `Authorization: Bearer <accessToken>`. A client-supplied `tenant_id` header does not grant access.

## Form and version management

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/v1/forms` | Tenant Admin; Development Tenant header is allowed | Create Form |
| `GET` | `/api/v1/forms` | Tenant Admin | List Forms |
| `GET` | `/api/v1/forms/{formId}` | Tenant Admin | Read Form |
| `POST` | `/api/v1/forms/{formId}/versions` | Tenant Admin | Create Draft Version |
| `GET` | `/api/v1/forms/{formId}/versions/{versionId}` | Tenant Admin | Read version |
| `PUT` | `/api/v1/forms/{formId}/versions/{versionId}` | Tenant Admin | Update Draft Schema |
| `POST` | `/api/v1/forms/{formId}/versions/{versionId}/publish` | Tenant Admin | Validate and publish |
| `GET` | `/api/v1/forms/{formId}/submissions` | Tenant Admin | List Tenant submissions |
| `GET` | `/api/v1/field-types` | Public | List supported field types |

Create a Form:

```json
{
  "code": "contact",
  "name": "Contact form",
  "description": "Public contact form"
}
```

Create a Public version:

```json
{
  "accessMode": "Public",
  "schema": "{\"schemaVersion\":2,\"metadata\":{\"title\":\"Contact\"},\"pages\":[{\"id\":\"main\",\"title\":\"Contact\",\"sections\":[{\"id\":\"details\",\"title\":\"Details\",\"fields\":[{\"id\":\"name\",\"type\":\"text\",\"name\":\"name\",\"label\":\"Name\",\"configVersion\":1,\"config\":{\"required\":true}}]}]}]}"
}
```

`accessMode` is `Public` or `AuthenticatedIntegration`; the default is `AuthenticatedIntegration`. The Schema is a JSON string in this DTO. Published Schema and Access Mode are immutable. Publishing also activates the Form.

## Runtime and submissions

### Public Form

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/v1/public/runtime/forms/{formId}/versions/{versionId}` | Anonymous |
| `POST` | `/api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions` | Anonymous |

### AuthenticatedIntegration Form

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/v1/runtime/forms/{formId}/versions/{versionId}` | Runtime Bearer token with `form.runtime.access` |
| `POST` | `/api/v1/runtime/forms/{formId}/versions/{versionId}/submissions` | Runtime Bearer token with `submission.create` |
| `GET` | `/api/v1/runtime/submissions/{submissionId}` | Bearer with `submission.read` scope or active Tenant Admin |

Submission body:

```json
{
  "data": {
    "name": "Ada"
  }
}
```

Success returns `201 Created` and a `SubmissionResponse`. Public submissions have null `externalSubjectId`, `integrationId`, and `issuer`. Integration identity comes from validated token claims; there are no body fields that can override it.

Important errors: `400` for invalid data or Schema, `401` for a missing/invalid token on protected routes, `403` for insufficient scope, `404` for an unavailable Form/Version, and `409` for an invalid transition or concurrency conflict. Errors use Problem Details and may include `errors` for field validation issues.

## Integration and Token Exchange

Integration management routes under `/api/v1/integrations` require an active Tenant Admin in Production. In Development, the configured development Tenant header may also be accepted. Tenant member-management routes use the same Development exception.

| Method | Route | Purpose |
|---|---|---|
| `POST` | `/api/v1/integrations` | Create Integration and receive initial credential (secret shown once) |
| `GET` | `/api/v1/integrations` | List Integrations for the active Tenant |
| `GET` | `/api/v1/integrations/{integrationId}` | Read an Integration owned by the active Tenant |
| `PUT` | `/api/v1/integrations/{integrationId}` | Rename |
| `PUT` | `/api/v1/integrations/{integrationId}/status` | Set `Active`, `Disabled`, or `Revoked`; Revoked cannot be undone |
| `PUT` | `/api/v1/integrations/{integrationId}/permissions` | Replace all Permission grants with supported codes |
| `GET` / `POST` | `/api/v1/integrations/{integrationId}/credentials` | List credential metadata or issue a new credential; secret appears only on issue |
| `POST` | `/api/v1/integrations/{integrationId}/credentials/{credentialId}/rotate` | Issue a new secret and revoke the old credential in the same save |
| `DELETE` | `/api/v1/integrations/{integrationId}/credentials/{credentialId}` | Revoke a credential |
| `GET` / `POST` | `/api/v1/integrations/{integrationId}/trusted-issuers` | Read/register Issuer with RSA keys, an HS256 secret reference, or registered Metadata/JWKS |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}` | Update Issuer, audiences, algorithms, keys, and trusted endpoint |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/status` | Enable/disable Issuer |
| `PUT` | `/api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/signing-keys` | Replace registered keys |
| `PUT` | `/api/v1/integrations/{integrationId}/token-exchange` | Enable/disable Token Exchange |
| `PUT` | `/api/v1/integrations/{integrationId}/direct-trust` | Enable/disable Direct Trust |
| `POST` | `/connect/token` | URL-encoded Token Exchange with HTTP Basic |

`/connect/token` reads `grant_type`, `subject_token`, `subject_token_type`, `requested_token_type`, `audience`, `resource`, and `scope`. A browser frontend should not store Client Secrets or perform this server-to-server exchange; the connected system backend owns it.

Example registration of an Issuer with a configured JWKS URL (this body is set by a Tenant Admin, not by the respondent Client):

```json
{
  "issuer": "https://identity.example.test",
  "expectedAudiences": ["forms-api"],
  "allowedAlgorithms": ["RS256"],
  "trustedSigningKeys": [],
  "metadataAddress": null,
  "jwksUri": "https://identity.example.test/.well-known/jwks.json"
}
```

An OIDC `metadataAddress` may be used instead of `jwksUri`; Metadata must return the exact registered `issuer`. Both URLs must use HTTPS on port 443. Redirects are rejected and outbound connections are limited to public IP addresses. For HS256, set `algorithm` to `HS256`, `publicKeyMaterial` to an empty string, and `secretReference` to a unique GUID. Supply the corresponding UTF-8 secret (at least 32 bytes) to the API using a Secret Store or an environment variable such as `Authentication__ExternalHmacSecrets__{integrationGuid}__{secretGuid}`. The secret is never returned by configuration APIs. If the JWT has no `kid`, configure only one HS256 key for that issuer.

Direct Trust uses the same `/api/v1/runtime` routes. Send the external Bearer access token with:

```http
X-Integration-Id: <integration-guid>
X-Integration-Audience: <registered-audience>
```

These headers only select the configuration to validate. The API checks signature, Issuer, Audience, lifetime, token purpose, scope, and current Integration/Tenant status. Direct Trust uses an external access token and cannot be substituted with a management token or a FormPlatform token issued by Token Exchange.

## Implementation and verification status

Tenant and Membership routes and Direct Trust Runtime authentication now exist and compile. All 14 Tenant Management unit tests pass, but its endpoints have not been exercised against SQL Server. Direct Trust uses the same Runtime routes as exchanged tokens and requires `X-Integration-Id` and `X-Integration-Audience` headers plus a Bearer JWT access token valid under that Integration's registered Issuer and signing key. This path has not been verified through a live API or E2E scenario. Overall, 173 non-SQL tests pass; SQL Server migrations and database E2E remain unverified.

## Request and response types for every endpoint

All paths below are relative to the Base URL. Send JSON bodies with `Content-Type: application/json`. GETs and endpoints without a request DTO have no body. Response DTO names match the C# types; JSON property names use camelCase.

| Method and route | Content type / request | Success response |
|---|---|---|
| `POST /api/v1/identity/login/password` | JSON; `LoginRequest` | `200 LoginResponse` |
| `POST /api/v1/identity/login/otp/request` | JSON; `OtpRequest` | `200 OtpRequestResponse` |
| `POST /api/v1/identity/login/otp/verify` | JSON; `OtpVerificationRequest` | `200 LoginResponse` |
| `POST /api/v1/identity/password-recovery/otp/request` | JSON; `OtpRequest` | `200 OtpRequestResponse` |
| `POST /api/v1/identity/password-recovery` | JSON; `PasswordRecoveryRequest` | `204 No Content` |
| `POST /api/v1/identity/refresh` | JSON; `RefreshTokenRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/identity/logout` | No body; Bearer | `204 No Content` |
| `POST /api/v1/identity/logout-all` | No body; Bearer | `204 No Content` |
| `POST /api/v1/identity/password/change` | JSON; `PasswordChangeRequest`; Bearer | `204 No Content` |
| `GET /api/v1/identity/me` | No body; Bearer | `200 CurrentPlatformUserResponse` |
| `POST /api/v1/tenant-access/available` | JSON; `SelectionTicketRequest` | `200 IReadOnlyList<TenantSelectionOption>` |
| `POST /api/v1/tenant-access/select` | JSON; `TenantSelectionRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/tenant-access/select-platform` | JSON; `PlatformScopeSelectionRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/tenant-access/accept-invitation` | JSON; `AcceptTenantInvitationRequest` | `200 ManagementTokenSet` |
| `POST /api/v1/platform/tenants` | JSON; `CreateTenantRequest`; Platform Admin | `200 TenantResponse` |
| `GET /api/v1/platform/tenants` | No body; Platform Admin | `200 IReadOnlyList<TenantResponse>` |
| `GET /api/v1/platform/tenants/{tenantId}` | No body; Platform Admin | `200 TenantResponse` |
| `PUT /api/v1/platform/tenants/{tenantId}` | JSON; `UpdateTenantRequest`; Platform Admin | `200 TenantResponse` |
| `PUT /api/v1/platform/tenants/{tenantId}/status` | JSON; `ChangeTenantMemberStatusRequest`; Platform Admin | `200 TenantResponse` |
| `GET /api/v1/tenant-management/members` | No body; Tenant Admin | `200 IReadOnlyList<TenantMemberResponse>` |
| `GET /api/v1/tenant-management/members/{membershipId}` | No body; Tenant Admin | `200 TenantMemberResponse` |
| `POST /api/v1/tenant-management/members/invitations` | JSON; `InviteTenantMemberRequest`; Tenant Admin | `200 TenantMemberResponse` |
| `PUT /api/v1/tenant-management/members/{membershipId}/role` | JSON; `ChangeTenantMemberRoleRequest`; Tenant Admin | `200 TenantMemberResponse` |
| `PUT /api/v1/tenant-management/members/{membershipId}/status` | JSON; `ChangeTenantMemberStatusRequest`; Tenant Admin | `200 TenantMemberResponse` |
| `POST /api/v1/forms` | JSON; `CreateFormRequest`; Tenant Admin | `201 FormResponse` |
| `GET /api/v1/forms` | No body; Tenant Admin | `200 IReadOnlyList<FormResponse>` |
| `GET /api/v1/forms/{formId}` | No body; Tenant Admin | `200 FormResponse` |
| `GET /api/v1/forms/{formId}/versions/{versionId}` | No body; Tenant Admin | `200 VersionResponse` |
| `POST /api/v1/forms/{formId}/versions` | JSON; `CreateVersionRequest`; Tenant Admin | `201 VersionResponse` |
| `PUT /api/v1/forms/{formId}/versions/{versionId}` | JSON; `UpdateVersionRequest`; Tenant Admin | `200 VersionResponse` |
| `POST /api/v1/forms/{formId}/versions/{versionId}/publish` | No body; Tenant Admin | `200 VersionResponse` |
| `GET /api/v1/forms/{formId}/submissions` | No body; Tenant Admin | `200 IReadOnlyList<SubmissionResponse>` |
| `GET /api/v1/field-types` | No body | `200 IReadOnlyList<FieldTypeResponse>` |
| `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` | No body | `200 RuntimeFormResponse` |
| `POST /api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions` | JSON; `CreateSubmissionRequest` | `201 SubmissionResponse` |
| `GET /api/v1/runtime/forms/{formId}/versions/{versionId}` | No body; Runtime Bearer or Direct Trust headers | `200 RuntimeFormResponse` |
| `POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions` | JSON; `CreateSubmissionRequest`; Runtime Bearer or Direct Trust headers | `201 SubmissionResponse` |
| `GET /api/v1/runtime/submissions/{submissionId}` | No body; Runtime Bearer or Tenant Admin | `200 SubmissionResponse` |
| `GET /api/v1/integrations` | No body; Tenant Admin | `200 IReadOnlyList<IntegrationResponse>` |
| `POST /api/v1/integrations` | JSON; `CreateIntegrationRequest`; Tenant Admin | `201 IntegrationCreatedResponse` |
| `GET /api/v1/integrations/{integrationId}` | No body; Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}` | JSON; `UpdateIntegrationRequest`; Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}/status` | JSON; `IntegrationStatusRequest`; Tenant Admin | `200 IntegrationResponse` |
| `PUT /api/v1/integrations/{integrationId}/permissions` | JSON; `ReplaceIntegrationPermissionsRequest`; Tenant Admin | `200 IntegrationResponse` |
| `GET /api/v1/integrations/{integrationId}/credentials` | No body; Tenant Admin | `200 IReadOnlyList<IntegrationCredentialDescriptor>` |
| `POST /api/v1/integrations/{integrationId}/credentials` | JSON; `IntegrationCredentialRequest`; Tenant Admin | `200 IntegrationCredentialIssue` |
| `POST /api/v1/integrations/{integrationId}/credentials/{credentialId}/rotate` | JSON; `IntegrationCredentialRequest`; Tenant Admin | `200 IntegrationCredentialIssue` |
| `DELETE /api/v1/integrations/{integrationId}/credentials/{credentialId}` | No body; Tenant Admin | `204 No Content` |
| `GET /api/v1/integrations/{integrationId}/trusted-issuers` | No body; Tenant Admin | `200 IReadOnlyList<TrustedIssuerConfigurationDto>` |
| `POST /api/v1/integrations/{integrationId}/trusted-issuers` | JSON; `RegisterTrustedIssuerRequest`; Tenant Admin | `201 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}` | JSON; `RegisterTrustedIssuerRequest`; Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/status` | JSON; `TrustedIssuerStatusRequest`; Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/trusted-issuers/{trustedProviderId}/signing-keys` | JSON; `IReadOnlyList<TrustedSigningKeyDto>`; Tenant Admin | `200 TrustedIssuerConfigurationDto` |
| `PUT /api/v1/integrations/{integrationId}/token-exchange` | JSON; `IntegrationFlowStatusRequest`; Tenant Admin | `204 No Content` |
| `PUT /api/v1/integrations/{integrationId}/direct-trust` | JSON; `IntegrationFlowStatusRequest`; Tenant Admin | `204 No Content` |
| `POST /connect/token` | `application/x-www-form-urlencoded`; OAuth Token Exchange fields | `200 OAuthTokenExchangeResponse` |
| `GET /health` | No body | `200 { "status": "healthy" }` |

### Errors and validation

Error responses use `application/problem+json`. Common status mappings are `400` for invalid request/data, `401` for invalid credentials or tokens, `403` for insufficient authorization/scope, `404` for missing or cross-Tenant resources, `409` for duplicate codes, invalid transitions, or last-admin protection, `429` for rate/attempt limits, `500` for unexpected errors, and `503` when OTP delivery is unavailable. Identity/Tenant responses put the error code in `code`; Integration management may put it in `title`; Schema/Submission validation details appear in `errors`.

Endpoint validation includes: password length 12–128 characters; OTP must match the phone, challenge, and purpose and remain unexpired; membership roles/statuses must be supported enum values; Draft Schema is validated on publish; submissions require an accessible Published version with the matching Access Mode and data matching that version's Schema. Token Exchange also checks Client credentials, grant/token types, registered Issuer, Audience/Resource, signature, token lifetime, and allowed scopes.
