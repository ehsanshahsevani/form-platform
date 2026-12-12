# TenantManagement Module

TenantManagement owns Tenant lifecycle, membership, Tenant roles, membership status, and membership queries. A membership relates a `TenantId` to a `PlatformUserId`; it does not contain credentials or define the Platform User's account status.

The initial roles are `TenantAdmin` and `TenantMember`. Membership statuses distinguish `Invited`, `Active`, `Suspended`, and `Revoked`. `PlatformAdmin` is not a Tenant role. A Platform User may have no memberships or belong to multiple Tenants.

`TenantManagement.Contracts` owns `ITenantMembershipReader`, `ITenantDirectoryReader`, and DTOs for listing memberships, checking a user's access, and reading Tenant availability. These contracts do not expose TenantManagement Domain entities. No repository or database implementation is included.

TenantManagement Application may depend on Identity Contracts to validate an authenticated Platform session, check platform-level privileges, and request management tokens after the Tenant scope has been authorized. Identity does not call TenantManagement and does not inspect memberships. Forms Infrastructure may consume the public membership reader for its existing authenticated tenant resolver.

Connected application respondents are outside this module. Their identity and access are handled by a future Integration boundary. This phase does not add TenantManagement Infrastructure, EF Core, migrations, invitation execution, or runtime form policies.
