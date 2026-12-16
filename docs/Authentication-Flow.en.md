# Management Authentication Flow

The flow below is implemented in the current FormPlatform API and applies to internal management accounts. Labrator administrators use their existing external JWT and the provisioning endpoints instead; see [External Identity Integration](External-Identity-Provisioning.en.md).

1. A management user submits an Iranian mobile number and password to Identity. The current contract uses ten ASCII digits without a trunk or country prefix, for example `9172033053`.
2. Identity verifies the Platform User's credential and account state, then establishes an authenticated Platform session and returns a short-lived, single-purpose selection ticket. Ticket lifetime is a future configuration decision; Domain does not hardcode it.
3. TenantManagement uses its own membership query contract to list available Tenant scopes. Identity does not return or query Tenant membership.
4. For Tenant scope, TenantManagement verifies an active membership. For platform scope without a Tenant, it verifies the `PlatformAdmin` privilege. A Platform User with neither authorization is denied.
5. After scope validation, TenantManagement consumes the selection ticket and requests the appropriate management token from Identity Contracts. Identity owns token/session lifecycle; TenantManagement supplies only the scope it has authorized.
6. Refresh and logout are Identity responsibilities. Refresh tokens are opaque, stored as hashes, and rotated on use; reuse of a previous token is rejected. Logout revokes the current session.

Login errors must not reveal whether a mobile number exists. Email is not used for login. Public registration is disabled. Respondents submitting forms do not use this flow and do not need a FormPlatform account.
