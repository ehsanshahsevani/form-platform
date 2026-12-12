# Module Dependency Rules

```text
Identity.Domain -> Domain.Abstractions
Identity.Contracts -> no module dependencies
Identity.Application -> Identity.Domain, Identity.Contracts, Application.Abstractions

TenantManagement.Domain -> Domain.Abstractions
TenantManagement.Contracts -> no module dependencies
TenantManagement.Application -> TenantManagement.Domain, TenantManagement.Contracts,
                                Identity.Contracts, Application.Abstractions

Integration.Domain -> Domain.Abstractions
Integration.Contracts -> no module dependencies
Integration.Application -> Integration.Domain, Integration.Contracts,
                           TenantManagement.Contracts, Application.Abstractions

Forms.Infrastructure -> Forms.Application, Forms.Domain, shared abstractions,
                        TenantManagement.Contracts
API Host -> Forms module composition, public contracts, TenantManagement.Contracts
```

Identity has no reference to TenantManagement or Forms. TenantManagement Application consumes only Identity Contracts for session-ticket validation, platform-role reading, and token issuance; it never references Identity Domain or Application. TenantManagement Domain has no Identity dependency. `ITenantMembershipReader` is owned by TenantManagement Contracts and is consumed by Forms Infrastructure for existing authenticated tenant resolution. Shared `ITenantContext` and resolver result types remain in BuildingBlocks.

There are no Identity, TenantManagement, or Integration Infrastructure projects in these phases. Integration has no reference to Identity or Forms implementations; Forms/Runtime does not reference Integration implementation. No project reference introduces a cycle. External respondent identity and Integration credentials are not modeled in Identity.
