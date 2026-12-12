# Management Token Contract

This document defines claims and responsibilities only. Token lifetimes are deployment policy and are not hardcoded in Domain or Contracts.

| Claim | Meaning |
| --- | --- |
| `sub` | Internal Platform User ID |
| `sid` | Authentication session ID |
| `tenant_id` | Optional selected Tenant ID; absent for platform scope |
| `iss`, `aud` | Configured issuer and audience |
| `iat`, `exp`, `jti` | Issue time, expiry, and unique token ID |
| `token_purpose` | `management` for internal user tokens; management endpoints require this value |
| `tenant_role` | Role for the selected Tenant scope |
| `platform_role` | Platform-level role, such as `PlatformAdmin` |
| `permission` | Optional permission claims only if a later design requires them |

A tenant-scoped management token represents one selected Tenant and requires an active membership check. A platform-scoped token has no `tenant_id` and requires platform-level authorization; do not invent a TenantMembership for `PlatformAdmin`. Tenant and platform role claims remain distinct. Tokens must not carry unnecessary profile data.

Identity owns issuance, refresh, and session revocation contracts. Refresh tokens are generated as opaque random values, stored as hashes, rotated after successful use, and tied to a session. Reuse of a rotated refresh token revokes the session. Access token and refresh token lifetimes are read from Identity configuration.

These contracts apply only to internal management users. They are not the authentication contract for external application respondents. Respondent tokens carry `token_purpose=external_respondent` and are not accepted by management endpoints; management tokens cannot substitute for external respondent tokens in Runtime.
