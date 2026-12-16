# ADR-015: Internal Platform Identity and Tenant Authorization Boundary

- Status: Accepted

## Context

The management application needs internal user authentication and tenant-scoped authorization. Forms already consumes a shared tenant context. The platform must also support Platform Administrators who may have no Tenant membership and external respondents who must not need a FormPlatform account.

## Decision

- Identity models only internal Platform Users and owns credentials, account lifecycle, sessions, and token lifecycle contracts.
- TenantManagement owns Tenants, memberships, Tenant roles, membership status, and membership query contracts.
- Identity has no dependency on TenantManagement or Forms. TenantManagement Application may consume Identity Contracts for session-ticket validation, platform-role reading, and token issuance after it authorizes a requested scope.
- A management token may be tenant-scoped with one selected `tenant_id`, or platform-scoped without `tenant_id`. PlatformAdmin is never represented as a Tenant membership.
- Forms Infrastructure consumes the `ITenantMembershipReader` contract from TenantManagement Contracts. The shared `ITenantContext` remains in BuildingBlocks.
- External respondents and integration credentials are outside Identity and belong to a future Integration boundary.
- This phase adds only Domain, Application, Contracts, and architectural tests. Authentication endpoints, persistence, EF, migrations, password hashing, JWT implementation, and OIDC are deferred.

## Consequences

The dependency direction is acyclic and Identity remains provider-independent. Platform Users can exist without Tenant membership. Connected application respondents remain independent of FormPlatform login. Token lifetimes and storage policy are configurable implementation decisions, not Domain constants.

## Current implementation status

This ADR's respondent boundary remains valid: Runtime respondents do not become PlatformUsers. In the later implementation, an external Labrator administrator is linked to a PlatformUser so FormPlatform can apply local management roles; Identity stores the `(issuer, sub)` pair. This creates a local management account without changing Runtime respondent identity. JWT validation and Integration permissions remain in Integration, membership remains in TenantManagement, and Forms endpoint filters continue to check local roles. See [External Identity Integration](../External-Identity-Provisioning.en.md) for details.
