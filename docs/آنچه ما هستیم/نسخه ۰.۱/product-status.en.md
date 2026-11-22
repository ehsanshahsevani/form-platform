# Product Status — Version 0.1

**Recorded:** November 22, 2026  
**Project:** FormPlatform  
**Product stage:** Multi-tenant form platform backend foundation

This document records what is present in the repository at this snapshot. Future items below are not committed dates or a fixed delivery plan unless separately agreed.

## What exists now?

- A .NET API organized as a modular monolith.
- Form creation, listing, and detail retrieval.
- Draft form version creation, version retrieval, and publishing.
- Version 2 schema with a `pages → sections → fields` hierarchy, stored as JSON.
- Two built-in field types: text (`standard.text`) and number (`standard.number`).
- An API endpoint that lists available field types.
- Schema and field configuration validation with structured errors.
- Support for reading and validating the legacy flat schema without rewriting persisted content.
- Submission creation for published versions, single submission retrieval, and listing submissions by form.
- Tenant scoping in application use cases and repository operations.
- Swagger API documentation and a `/health` endpoint.
- SQL Server and EF Core as the current persistence implementation, with migrations.

## What is not ready yet?

- There is no form designer or respondent UI. Fields are currently defined through JSON schema.
- There is no dedicated endpoint that returns a published form in a respondent-ready rendering contract.
- Submission data is checked for valid JSON, but is not yet validated against the form's fields and rules.
- Tenant identity is simulated from a request header only in Development. Integration with authenticated identity and real tenant membership checks is incomplete.
- The last available report says the SQL Server test was skipped because the connection string was unavailable to the test process. Real SQL Server migration and repository execution were therefore not verified in that run.
- The available report also does not confirm a real GitHub workflow run.

## Documented future work

Current documentation identifies these areas as deferred or future work:

- Runtime form rendering and serving published schemas to clients.
- Validating submission values against the schema.
- More built-in field types and custom field type administration.
- Conditional field logic and advanced numeric formatting.
- Identity and TenantManagement integration for authenticated tenant resolution and membership checks.
- A Plugin SDK or plugin loading; this is a future idea, not an existing capability.
- A form designer and respondent-facing form page.

The repository does not yet define an order or schedule for these items.

## Latest recorded validation status

The previous project report recorded a clean build with zero warnings and errors, 56 passing unit tests, and 10 passing API tests. The SQL Server test was skipped in that report. These are results from that earlier run; no tests were rerun while writing this document.

## Reference documents

- [Architecture](../../Architecture.md)
- [Form schema and field types](../../FormSchema.md)
- [ADR-013: Authenticated tenant resolver](../../adr/ADR-013-authenticated-tenant-resolver.md)
- [ADR-014: Versioned structured form schema](../../adr/ADR-014-versioned-form-schema.md)
