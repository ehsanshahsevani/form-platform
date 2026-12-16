# TenantManagement Module

TenantManagement manages Tenant lifecycle, Tenant memberships, Tenant roles, and membership status. A membership relates a `TenantId` to a `PlatformUserId`; credentials and PlatformUser account status are not part of membership. Membership roles are `TenantAdmin` and `TenantMember`; `PlatformAdmin` is a separate platform-level role. Membership status can be `Invited`, `Active`, `Suspended`, or `Revoked`.

The `TenantManagement.Contracts` interfaces let other modules read Tenant and membership data without depending directly on the Domain. Infrastructure owns persistence and repositories. Forms API uses membership filters to limit Tenant form operations.

## Identity integration

After internal sign-in, TenantManagement uses Identity contracts to check whether a PlatformUser has an active Tenant membership or the `PlatformAdmin` role. It then exchanges the selected scope for a management token. Identity does not query Tenant memberships.

In the Labrator integration, `/api/v1/provisioning/tenant-admin` uses signed `lab_id` as the Tenant ID, creates the Tenant if absent, and ensures an active `TenantAdmin` membership for the local user. Account data and the external identity link are stored by Identity; the Tenant and membership are stored by TenantManagement. Provisioning is safe to retry.

After provisioning, a Labrator administrator can manage forms for that Tenant because Forms API checks the local role and membership. Tenant administration and Integration configuration endpoints still require an internal FormPlatform management token; provisioning does not grant Labrator general management access.

## Connected application respondents

A form respondent is neither a Tenant member nor a PlatformUser. Runtime gets respondent identity from the external token at the Integration boundary and resolves the Tenant from the registered Integration; the Submission belongs to that Tenant. See [External Identity Integration](External-Identity-Provisioning.en.md) for Direct Trust and provisioning details.
