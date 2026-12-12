# Internal Platform Identity

## Responsibility

Identity authenticates and manages people who access the FormPlatform management environment. It does not represent end users or respondents of connected applications. External application identity, integration credentials, trusted external tokens, and external subject mapping belong to a future Integration boundary.

Identity owns the Platform User, credential state, platform account lifecycle, authentication sessions, and token lifecycle contracts. It does not own tenant membership and has no dependency on TenantManagement, Forms, Runtime, Submission, or Integration.

## Platform User

`PlatformUser` contains an Iranian mobile number and email, credential state, account status, email verification time, and creation/update timestamps. The mobile number is the account username and login identifier, modeled by `PlatformPhoneNumber`; its stored canonical form is ten ASCII digits without a trunk or country prefix, such as `9172033053`. Email is contact information and is not a login identifier. `PlatformEmailAddress` is also a domain value object. Password hashes are absent from Domain; credential verification and hashing belong to a future Infrastructure adapter. No personal profile data is modeled.

Platform account status is independent of membership status. Disabling a Platform User does not change the user's Tenant memberships. Membership changes do not activate or disable a Platform User.

## Authorization and authentication contracts

`PlatformAdmin` is a platform role, separate from `TenantRole` (`TenantAdmin`, `TenantMember`). Identity Contracts expose provider-independent role reading, selection-ticket validation, and management-token issuance interfaces. TenantManagement Application may consume these contracts after it validates the requested scope. Identity never queries membership itself.

The application contract describes mobile-number-and-password login, refresh, and logout. Public registration remains disabled. Users are provisioned through a secure bootstrap or authorized administrative workflow; tenant membership is granted separately by an authorized TenantManagement workflow.

## Implementation boundary

The projects contain only Domain, Application, and Contracts. No ASP.NET Core Identity integration, authentication endpoint, password hashing, database persistence, EF Core, migration, JWT issuance/validation, OIDC provider, or external respondent model is implemented. Future OIDC is for management Platform Users only and must not become a prerequisite for external form respondents.
