# Federated Authentication and Token Exchange Architecture

This document describes the architecture and security boundaries for connected applications. Token Exchange, external JWT validation, FormPlatform token signing, and persistence are implemented. Live HTTP, database, and network JWKS behavior remain unverified in the current environment; see the operational status document for the latest verification results.

## Three separate identities

The system keeps three identities separate:

1. **FormPlatform management users** belong to Identity. Their login identifier is an Iranian mobile number represented by ten ASCII digits beginning with `9`.
2. **An Integration machine identity** proves which connected application sent a request. It is represented by `AuthenticatedIntegrationClient` and `IIntegrationMachineContext`. It does not authenticate an end user by itself.
3. **An external respondent** is authenticated by the connected application. Its business identity remains `(IntegrationId, ExternalSubjectId)`. No PlatformUser or respondent name, email, phone, or profile snapshot is created.

## Integration client authentication

An Integration uses its issued client credential for backend authentication. A Client Secret is confidential and must never be held by a browser application. A newly issued credential is shown once to an authorized operator; persistence stores only its hash.

Client authentication occurs before Token Exchange and identifies the registered Integration and its permissions. Direct Trust is a separate flow for Runtime, administrator provisioning, and selected Forms management APIs: `X-Integration-Id` selects the Integration configuration, while the external signed access token must independently satisfy that configuration. The Integration Tenant is read from its record and, for Tenant provisioning, must also match the signed `lab_id` claim. The Token Exchange endpoint accepts `application/x-www-form-urlencoded` and returns a JSON token response. Protocol contracts do not depend on ASP.NET Core.

The current Token Exchange endpoint authenticates clients with HTTP Basic. `private_key_jwt` and Client Secret Post are not part of the implemented contract. External subject tokens are validated separately against the Integration's registered issuer, audience, algorithm allowlist, and static or Metadata/JWKS RSA public keys.

```mermaid
sequenceDiagram
    participant App as Application backend
    participant API as FormPlatform
    participant Auth as Integration authenticator
    participant Store as Registered configuration
    App->>API: client_id + allowed client authentication
    API->>Auth: Validate client proof
    Auth->>Store: Resolve client and credential
    Store-->>Auth: Integration, Tenant, and permissions
    Auth-->>API: Authenticated machine identity
    API-->>App: Continue within granted permissions
```

## OAuth 2.0 Token Exchange

Token Exchange under RFC 8693 is the primary external respondent flow. Independently from authenticating its client, an application backend submits the end user's access token as `subject_token`. The incoming token is never treated as a FormPlatform access token. FormPlatform validates it against trust configuration registered for that Integration and, if authorized, issues a new token for its own API.

The contract uses standard names: `grant_type`, `subject_token`, `subject_token_type`, `requested_token_type`, `audience`, `resource`, and `scope`. The grant value is `urn:ietf:params:oauth:grant-type:token-exchange`; the access-token type is `urn:ietf:params:oauth:token-type:access_token`. A `resource` value must be an absolute URI without a fragment. The response carries `access_token`, `issued_token_type`, `token_type`, `expires_in`, and the final scopes. Actor token fields are absent in this version and can be added when a concrete delegation use case exists.

```mermaid
sequenceDiagram
    participant User as Application user
    participant App as Application backend
    participant FP as Future FormPlatform token endpoint
    participant ClientAuth as Integration client authentication
    participant Validator as Subject token validator
    participant Policy as Audience and scope policy
    participant Issuer as FormPlatform token issuer
    User->>App: Authenticate with their application
    App->>FP: Client proof + standard Token Exchange request
    FP->>ClientAuth: Authenticate Integration
    ClientAuth-->>FP: Registered Integration and Tenant
    FP->>Validator: Validate subject_token against trusted issuer
    Validator-->>FP: Verified sub, iss, aud, exp, and scope evidence
    FP->>Policy: Check Tenant, audience, permissions, and scopes
    Policy-->>FP: Valid external identity and authorized scopes
    FP->>Issuer: Request FormPlatform-specific token
    Issuer-->>App: New access token for authorized audience
```

The request must use a supported `subject_token_type`. If `requested_token_type` is provided, only the supported access-token type is accepted. Requested scopes are intersected with scopes in the validated external token and Integration permissions; unauthorized scopes are removed, and exchange is rejected if none remain. An `audience` or `resource` may target the token; a supplied resource must exactly match a registered Integration Audience, and when both values are supplied they must match. Runtime checks the Tenant, Form access mode, and required scope on every request. `TenantId` is never taken from a body, query, header, or unverified claim.

## Direct Trust

Direct Trust is an optional, separate path. It is available when enabled for an Integration. The application submits a Labrator-issued token for FormPlatform APIs. Its issuer, audience, and signing key must match trust configuration registered for that Integration. In addition to Runtime, the administrator provisioning endpoints and Tenant/Platform Forms management APIs use this path; Forms management also requires a prior external-to-local PlatformUser link. A valid signature alone is insufficient, and this path cannot bypass Integration, Tenant, or local role checks.

```mermaid
sequenceDiagram
    participant App as Application backend
    participant API as Runtime API
    participant Validator as Direct Trust validator
    participant Policy as Access policy
    App->>API: External Bearer token + X-Integration-Id + X-Integration-Audience
    API->>Validator: Resolve registered Integration and validate token under its Direct Trust configuration
    Validator-->>API: Verified identity and audience evidence
    API->>Policy: Check status, permission, Tenant, and scope
    Policy-->>App: Allow limited access or reject
```

An external token is not the same as a federated token issued by FormPlatform. Direct Trust validates the JWT access token under the selected Integration's registered key and requires an active trusted Issuer, configured audience, respondent token purpose, valid lifetime, `sub`, `jti`, `client_id`, and the scope required by the route. `X-Integration-Id` and `X-Integration-Audience` select the candidate configuration; neither header grants access by itself. Provisioning and Forms management also check identity claims and the required local identity link/role. Runtime resolves its Tenant from the Integration; Tenant administrator provisioning requires `lab_id` to match that Integration's Tenant. The implementation builds; the migration and live HTTP requests have not been verified in this document.

## Trusted provider and keys

Issuer configuration belongs to an Integration and includes a provider ID, issuer, expected audiences, optional metadata address and JWKS URI, algorithm allowlist, trusted public keys, status, and creation/update timestamps. In the current implementation, each Integration can have at most one canonical issuer, and it cannot be ordinarily removed or replaced. This prevents collisions in `(IntegrationId, ExternalSubjectId)` after changing providers. An issuer change requires an identity migration workflow. If concurrent issuers are needed, a subject namespace mapping must be designed and recorded as a separate architecture decision; respondent identity must not change silently.

Configured issuer and endpoint URLs must use HTTPS on port 443. A request cannot supply an issuer, metadata URL, JWKS URL, or signing key. Metadata/JWKS retrieval is restricted to the endpoint registered for that Issuer; redirects and proxies are disabled, DNS is resolved to a public IP at connection time and that same IP is used, responses are capped at one MiB, and keys are cached for five minutes. An unknown `kid` triggers one refresh, with repeat refreshes throttled for 30 seconds. URL validation at registration is not the only SSRF defense; the transport handler also enforces the network destination.

Only explicitly allowlisted asymmetric algorithms are accepted; `none` and HMAC are not permitted for public issuer keys. Trusted-key configuration rejects private key material. Key rotation must allow old and new keys to overlap; the old key is removed after the migration window. FormPlatform private signing keys belong in a separate resolver and never in Domain or ordinary DTOs.

## FormPlatform token model

FormPlatform itself signs exchanged tokens, which are intended for a specific FormPlatform API under RFC 9068. The JWT header must contain `typ=at+jwt`. Base claims are:

| Claim | Meaning and source |
|---|---|
| `iss` | FormPlatform issuer from its own trusted configuration |
| `aud` | API resource the Integration is authorized to request |
| `sub` | `ExternalSubjectId` extracted from a validated token, never request input |
| `exp`, `iat`, `jti` | Expiry, issue time, and unique token ID created by FormPlatform |
| `client_id` | Authenticated Integration client identifier |
| `scope` | Only the final authorized scopes |
| `tenant_id`, `integration_id` | Derived from the authenticated Integration record, never untrusted input or claims |

This token is not interchangeable with a management-user access token or an Integration machine context. FormPlatform token issuance and signing-key selection contracts are separate from external-token validation.

## Code contracts and implementation status

Token Exchange contracts, authorization results, FormPlatform token claims, signing-key/signature abstractions, subject-token validation, and an Application authorization policy are in the Contracts and Application projects. `TokenExchangeAuthorizationPolicy` checks active Integration status, Tenant binding, active trusted provider, signature evidence, issuer/audience/time/token purpose, key and algorithm, target audience, and candidate-scope intersection. `ITokenExchangeResourceAuthorizer` provides the separate resource boundary without a Forms dependency. `TokenExchangeEnabled` and `DirectTrustEnabled` are separate capabilities; each requires registered trust, client-authentication, and audience configuration.

`POST /connect/token`, external JWT validation, FormPlatform token signing, Tenant-scoped Integration trust management, and EF Core persistence are implemented. Migrations have been generated but not applied to a real SQL Server; Integration and HTTP tests could not start in this environment because VSTest cannot open its local socket. The mocked JWKS resolver test compiled but does not prove network security or runtime operation.

## Standards and deferred decisions

- RFC 8693 defines Token Exchange and its standard request/response fields.
- RFC 6749 defines OAuth client roles and authentication methods.
- RFC 7523 defines JWT client assertions.
- RFC 10070 updates RFC 7523's client assertion audience and JWT type guidance.
- RFC 9068 defines the JWT access-token profile and `typ=at+jwt`.
- RFC 9700 provides OAuth security best current practice.

Production readiness still requires verification of the FormPlatform signing-key lifecycle, mapping scopes to per-Form permissions, production secret and CORS configuration, applying migrations, and running HTTP/E2E tests. Production SMS depends on an external provider and configuration.
