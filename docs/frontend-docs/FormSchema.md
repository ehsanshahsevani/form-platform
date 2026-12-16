# Form Schema and Field Types

## Current schema contract

New structured schemas use `schemaVersion: 2`. The schema is framework-independent JSON stored in the existing `FormVersion.Schema` column:

```json
{
  "schemaVersion": 2,
  "metadata": {
    "title": "Customer Registration",
    "description": "Customer information form"
  },
  "pages": [
    {
      "id": "page-1",
      "title": "General Information",
      "sections": [
        {
          "id": "section-1",
          "title": "Personal Information",
          "fields": [
            {
              "id": "field-1",
              "type": "standard.text",
              "name": "fullName",
              "label": "Full Name",
              "configVersion": 1,
              "config": { "required": true, "minLength": 2, "maxLength": 100 }
            }
          ]
        }
      ]
    }
  ]
}
```

Property names are explicitly serialized in camel case. Page, section, and field order is preserved. Keys inside each field's `config` object are serialized in ordinal order for stable output.

## Versions and legacy compatibility

The existing flat format has `metadata` and `fields` but no JSON `schemaVersion`; its `FormVersion.SchemaVersion` is `1`. It remains stored and readable as version 1. On validation, `LegacySchemaMigrator` normalizes it in memory to version 2 with a deterministic `legacy-page` and `legacy-section`; it never rewrites the stored document, including published versions.

The migration preserves field IDs, names, configuration, and an existing label. If the legacy field has no label, its old `name` is used as the label. The known legacy type codes `text` and `number` map to `standard.text` and `standard.number`. Unknown types, unknown properties that would be dropped, conflicting `config`/`configuration`, and unsupported configuration versions fail with explicit errors.

Draft schemas may have no pages or fields, but any provided structure and field configuration must validate. Publishing requires at least one supported field. New drafts default to an empty version 2 schema. A version 1 document remains version 1 in persistence; structured schemas remain version 2.

## Field type and field definition

A field type is a trusted, registered definition identified by a stable code. It declares its data type, config version, supported config properties, defaults, and validation. A field definition is one instance in a schema and carries an ID, type code, name, label, config version, and JSON configuration. User-entered values are submitted separately and validated against the published version before persistence. See the bilingual [Submission value validation guide](Submission-Validation.en.md) ([فارسی](Submission-Validation.fa.md)).

`IFieldTypeRegistry` is in memory, independent of EF Core, and built from trusted `IFieldTypeDefinition` registrations in the Forms Application composition entry point. It rejects duplicate codes. Adding another built-in type requires implementing the definition contract, registering it in `AddFormsApplication`, adding its configuration tests, and adding it to the catalog through the existing registry; the schema validator does not need a type-specific branch. See the bilingual [step-by-step guide for adding a field type](Adding-Field-Type.en.md) ([فارسی](Adding-Field-Type.fa.md)).

## Built-in field configuration

| Code | Data type | Config version | Properties | Defaults |
|---|---|---:|---|---|
| `standard.text` | `string` | 1 | `required`: boolean; `minLength`: non-negative integer; `maxLength`: positive integer | `required: false`; lengths unset |
| `standard.number` | `number` | 1 | `required`: boolean; `min`/`max`: JSON numbers; `integerOnly`: boolean | `required: false`, `integerOnly: false`; bounds unset |
| `standard.select` | `string` option values | 1 | `required`: boolean; `multiple`: boolean; `options`: non-empty array of `{ value, label }` strings | `required: false`, `multiple: false`; options must be supplied |

Unknown config properties and invalid JSON value types are rejected. Select option values must be non-empty and unique within the field. Single-select Submissions contain one string; multi-select Submissions contain an array of unique strings. Each submitted value must exist in the options for that published version. Minimum cannot exceed maximum. For integer-only number fields, bounds that contain no integer are rejected. Number comparisons use `decimal` and reject values outside its supported range.

## Validation and safety

Validation returns all detected errors with a stable `code`, JSON `path`, and user-facing `message`. Draft validation checks structure, uniqueness, registered types, config versions, and field configuration. Publish validation applies the same checks and also requires at least one field. API failures return HTTP 400 with an `errors` array in Problem Details.

Schema documents are limited to 262,144 characters and JSON depth 32. Duplicate object properties, duplicate page/section/field IDs, and duplicate field names are rejected. Field names are compared case-insensitively. No JSON expression is executed, and field type codes never cause CLR type activation.

## Persistence and deferred decisions

Pages, sections, fields, and field configuration stay in the schema JSON. Field types stay in the in-memory registry. No EF mapping or database structure changed, so no migration is required. Published documents are returned as stored and are never upgraded during reads.

Runtime rendering UI, plugin loading, custom field type administration, additional field types, conditional logic, and advanced numeric formatting are intentionally deferred. The built-in select type supplies schema and server-side validation for configurable choices; the API exposes its published schema through `GET /api/v1/runtime/forms/{formId}/versions/{versionId}` for client rendering.
