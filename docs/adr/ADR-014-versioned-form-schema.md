# ADR-014: Versioned Structured Form Schema

- Status: Accepted

## Context

Form versions currently store a JSON document with `metadata` and a flat `fields` array. The format is identified as schema version 1 by the existing `FormVersion.SchemaVersion` column, although the legacy JSON itself has no `schemaVersion` property. Form design needs a framework-independent structure for pages, sections, and typed fields while keeping existing published versions immutable.

## Decision

- New structured schema documents use JSON `schemaVersion: 2` and the hierarchy `pages → sections → fields`.
- Schemas remain JSON in the existing `FormVersion.Schema` column. Pages, sections, fields, and field types do not receive relational tables.
- Built-in field types are registered through the Forms Application composition entry point. The initial registry contains `standard.text` and `standard.number`.
- Draft validation permits empty forms; publish validation requires at least one valid field.
- Legacy flat schemas are normalized in memory for validation. The known legacy codes `text` and `number` are mapped to their standard codes; unsafe properties and unsupported types fail explicitly.
- Legacy migration never rewrites stored data. Published schema JSON and its stored version are returned unchanged.
- API validation failures use HTTP 400 and structured Problem Details errors.

## Alternatives considered

- Relational tables for pages and fields: rejected because the existing JSON persistence is sufficient for this phase and the data is versioned as a document.
- Automatic database migration of all version 1 documents: rejected because it would modify published immutable data.
- Type-specific branches in the central validator: rejected because trusted field definitions can validate their own configuration through the registry contract.
- Frontend component identifiers: rejected because persisted schemas must not depend on a UI framework.

## Consequences

The database schema does not change. Readers must honor the stored schema version. Adding a future schema version requires an explicit parser/migrator and compatibility tests. Adding a built-in field type requires a definition, DI registration, catalog metadata, and configuration tests. Runtime rendering, plugin execution, submissions, and advanced value validation remain out of scope.
