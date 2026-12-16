# Frontend Integration Guide

For the detailed form-builder workflow, schema, field types, version lifecycle, and Runtime routes, see the [Form Builder Frontend Guide](Form-Builder-Frontend-Guide.en.md).

This guide describes only workflows backed by current routes. Missing workflows are listed at the end.

## Login and Tenant selection

1. Call `POST /api/v1/identity/login/password` with mobile number and password, or request then verify an OTP.
2. Keep the returned `selectionTicket`; it is short lived.
3. Send it in the body to `POST /api/v1/tenant-access/available` to list selectable Tenants.
4. Call `POST /api/v1/tenant-access/select` with the ticket and selected `tenantId`.
5. Keep the `accessToken` in appropriate application memory and send it as Bearer for Tenant requests. Use `refreshToken` only with `/api/v1/identity/refresh`; replace it with the rotated value after refresh.
6. Call `/logout` and clear client tokens when signing out.

The `/tenant-access/available` response includes pending invitations with `status: Invited`, as well as active memberships. Accept an invitation by sending that same Selection Ticket and the invitation's `tenantId` to `POST /api/v1/tenant-access/accept-invitation`; the response contains a Tenant-scoped token.

OTP currently has a Development sender only. Production SMS delivery is an external dependency and is not configured.

For password recovery, call `POST /api/v1/identity/password-recovery/otp/request` with `phoneNumber`. Then send `challengeId`, the phone number, `code`, and `newPassword` to `POST /api/v1/identity/password-recovery`. After a successful reset, the user's existing sessions are revoked and they must sign in again.

## Create and publish a Form

This workflow is for a Tenant management UI:

1. `POST /api/v1/forms` creates a Form.
2. `POST /api/v1/forms/{formId}/versions` creates a version with `accessMode` and Schema.
3. Use `PUT /api/v1/forms/{formId}/versions/{versionId}` to edit a Draft when needed.
4. `POST /api/v1/forms/{formId}/versions/{versionId}/publish` validates and publishes it.
5. Publishing activates the Form; the published version is immutable.

Use the current Form Schema contract. Read field types from `GET /api/v1/field-types` and follow each field type's `config` contract.

## Manage an Integration in the admin UI

1. Create with `POST /api/v1/integrations`, sending `name`, `clientIdentifier`, `permissions`, and `audiences`.
2. The initial secret is returned only in that creation response. Show it securely to the administrator; do not store it in a browser or logs.
3. Use `GET /api/v1/integrations` and `GET /{integrationId}` for the list and detail; the relative routes are under `/api/v1/integrations`.
4. Replace the full permission set with `PUT /{integrationId}/permissions`. This replaces every existing grant.
5. Read credential metadata from `GET /{integrationId}/credentials`. Rotate with `POST /{integrationId}/credentials/{credentialId}/rotate`; the old credential is revoked immediately and the new secret is returned once. `DELETE` revokes a credential immediately.
6. Configure the Issuer, audiences, and RSA public key before enabling Token Exchange.

## Public response flow

For a version with `accessMode: Public`:

1. Call `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` without a token.
2. Render fields from the returned Schema.
3. Put user values in a `data` object and POST it to the corresponding `/submissions` route.
4. Map `400` validation errors to fields. `404` means no accessible Public, Active version exists.

```json
{
  "data": {
    "name": "Ada"
  }
}
```

Do not send `tenantId`, `integrationId`, `externalSubjectId`, or `issuer` with a submission. Public submissions are stored anonymously.

## Integration respondent flow

This flow belongs to a connected application and its backend:

1. The connected backend calls `POST /connect/token` with its Client Credential and external Subject Token.
2. The backend provides the short-lived FormPlatform token to its own client; never send the Client Secret to a browser.
3. The client calls Runtime GET with the Bearer token and `form.runtime.access` scope.
4. The client posts response data to Submission; `submission.create` scope is required.
5. Tenant, Integration, and Subject are derived from validated token claims.

Runtime tokens are separate from management tokens and must not be used to manage Forms or read management submissions. Reading a Submission requires an active Tenant Admin or the `submission.read` scope.

## Errors and current limits

- API errors use Problem Details. Schema/Submission validation may include an `errors` array with `code` and `path`.
- `401` means a required credential is missing or invalid; `403` means authorization/scope is insufficient; `404` means missing or intentionally hidden resource; `409` means an invalid state transition.
- Tenant and Membership administration routes now exist and all 14 module unit tests pass; live endpoints and SQL Server persistence remain unverified. Invitations support only already-registered active users.
- Direct Trust uses the same Runtime routes. Send `X-Integration-Id` and `X-Integration-Audience` with the external Bearer token; the token must validate against the Issuer, key, audience, and scope registered for that Integration. The path builds, but its live API and end-to-end scenarios have not run.
- These headers select the configuration to validate and do not grant permission. The backend validates the token's signature and claims, then checks the active Tenant and current permissions.
- 173 non-SQL tests pass and three SQL Server tests are skipped without a test connection. Migrations for all four DbContexts have not been applied and verified on SQL Server, and database E2E has not run; this version is not verified for Production.
