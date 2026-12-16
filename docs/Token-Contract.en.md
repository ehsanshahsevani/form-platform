# Management Token Contract

This document defines claims and responsibilities only. Token lifetimes are deployment policy and are not hardcoded in Domain or Contracts.

| Claim | Meaning |
| --- | --- |
| `sub` | Internal Platform User ID |
| `sid` | Authentication session ID |
| `tenant_id` | Optional selected Tenant ID; absent for platform scope |
| `iss`, `aud` | Configured issuer and audience |
| `iat`, `exp`, `jti` | Issue time, expiry, and unique token ID |
| `token_purpose` | `management` for internal user tokens; Identity and general Tenant management APIs check this value |
| `tenant_role` | Role for the selected Tenant scope |
| `platform_role` | Platform-level role, such as `PlatformAdmin` |
| `permission` | Optional permission claims only if a later design requires them |

A tenant-scoped management token represents one selected Tenant and requires an active membership check. A platform-scoped token has no `tenant_id` and requires platform-level authorization; do not invent a TenantMembership for `PlatformAdmin`. Tenant and platform role claims remain distinct. Tokens must not carry unnecessary profile data.

Identity owns issuance, refresh, and session revocation contracts. Refresh tokens are generated as opaque random values, stored as hashes, rotated after successful use, and tied to a session. Reuse of a rotated refresh token revokes the session. Access token and refresh token lifetimes are read from Identity configuration.

This contract defines claims for internal tokens only; it is not the external JWT contract. Labrator tokens carry `token_purpose=external_respondent`. Direct Trust accepts them only for Runtime, administrator provisioning, and the `/api/v1/forms` and `/api/v1/platform/forms` management APIs. Access also requires token scopes, Integration permissions, an `(issuer, sub)` link, and the corresponding local role or membership. These tokens do not grant general Tenant administration or Integration configuration. Internal tokens do not replace respondent identity in Runtime. See [External Identity Integration](External-Identity-Provisioning.en.md) for details.
