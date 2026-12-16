# Steps for Adding a New Field Type

This guide describes the full path for adding a field type to FormPlatform: from the schema contract and admin configuration to Runtime, Submission validation, dependency injection, and persistence. The concrete example is the built-in `standard.select` dropdown.

## 1. Understand the existing boundaries

Fields are not stored as separate database rows. A form definition, its pages, sections, fields, and field configuration live as JSON in the existing `FormVersion.Schema` column. Respondent values are stored separately in a Submission.

Each field definition contains:

| Property | Purpose |
|---|---|
| `id` | Identifier of this field within the schema |
| `type` | Stable field type code, such as `standard.select` |
| `name` | Key used for this field in Submission `data` |
| `label` | Display title used by the front end |
| `configVersion` | Version of this type's configuration contract |
| `config` | Per-field configuration, such as options and required behavior |

A new type usually needs no Entity, table, or migration. The application registers the type, while each form version stores the configuration for its field instances.

## 2. Dropdown contract

The select type code is `standard.select`. Each option has a stable string value and a separate display label. `multiple` and `required` are configured independently for each field.

```json
{
  "id": "field-gender",
  "type": "standard.select",
  "name": "gender",
  "label": "Gender",
  "configVersion": 1,
  "config": {
    "required": true,
    "multiple": false,
    "options": [
      { "value": "female", "label": "Female" },
      { "value": "male", "label": "Male" },
      { "value": "other", "label": "Other" }
    ]
  }
}
```

The label may change in a later form version; the value is the contract stored in a Submission. Option values must be non-empty and unique within a field. The admin-defined option order is preserved.

When `multiple` is `false`, the response value is a string. When it is `true`, it is an array of strings. Missing or `null` values are accepted for optional fields; an empty single value or an empty array also means no selection. These cases fail for required fields. Every submitted choice must exist in the same form version.

## 3. Admin configuration and existing API

The admin client calls `GET /api/v1/field-types` to discover registered type codes, data types, configuration versions, supported properties, and defaults. For `standard.select`, `options` is an array of `{ value, label }` items. Its starter configuration is `required: false`, `multiple: false`, and `options: []`; an empty option list is not valid for saving or publishing a field.

There is currently no endpoint that adds an individual field. The admin sends the complete Draft schema to `PUT /api/v1/forms/{formId}/versions/{versionId}`. A successful update containing a Dropdown must include at least one option. The [manual API request file](../src/Presentation/FormPlatform.Api/FormPlatform.Api.http) contains the base workflow.

This field object belongs under `pages → sections → fields` in the schema:

```json
{
  "id": "field-topics",
  "type": "standard.select",
  "name": "topics",
  "label": "Topics",
  "configVersion": 1,
  "config": {
    "required": false,
    "multiple": true,
    "options": [
      { "value": "product", "label": "Product" },
      { "value": "support", "label": "Support" }
    ]
  }
}
```

## 4. Data flow from Draft to Submission

1. The admin saves the Draft version's schema with the field type and configuration. The form service validates the schema structure and each registered type's configuration.
2. Publish validates the schema again. The published version retains its options, values, labels, and single/multiple setting.
3. The front end reads `GET /api/v1/runtime/forms/{formId}/versions/{versionId}` and uses `type`, `config.multiple`, and `config.options` to render the control. It displays each label and keeps its value.
4. The front end sends the selected value under the field's `name` in Submission `data`. The server validates it again independently of browser-side checks.
5. A Submission is created and stored only after validation succeeds. Stored data contains selected option values, not their display labels.

Example single selection:

```json
{
  "data": {
    "gender": "female"
  }
}
```

Example multiple selection:

```json
{
  "data": {
    "topics": ["product", "support"]
  }
}
```

## 5. Source responsibilities

| Stage | Location | Responsibility |
|---|---|---|
| Shared field contract | `Domain/Schema/FormSchema.cs` | Common field model and JSON configuration; Dropdown does not need its own schema model. |
| New type implementation | `Application/Fields/DropdownFieldTypeDefinition.cs` | Type code, version and data type, allowed configuration, defaults, and validation rules. |
| Register the type | `Application/FormsApplicationRegistration.cs` | Registers `DropdownFieldTypeDefinition` as `IFieldTypeDefinition` so the registry can discover it. |
| Build the front-end catalog | `Application/Fields/FieldTypeRegistry.cs` and `FieldTypeCatalog.cs` | Registry holds registered types; Catalog exposes them through `GET /api/v1/field-types`. No type-specific endpoint is needed. |
| Validate schema configuration | `Application/Schema/FormSchemaValidator.cs` | Resolves type and `configVersion` through the registry and calls `ValidateConfiguration`; no Dropdown-specific branch is added to the generic validator. |
| Validate Submission values | `Application/SubmissionDataValidator.cs` | Finds each field and invokes `ValidateValue` on its registered definition. |
| Store a Submission | `Application/SubmissionManager.cs`, `Domain/Submission.cs`, `Infrastructure/EfSubmissionRepository.cs` | After Tenant, version, schema, and data checks, stores the value JSON using the existing mapping. |
| Error contract | `Contracts/Errors/FieldErrorCodes.cs`, `SubmissionErrorCodes.cs` | Declares configuration, disallowed-value, and duplicate-selection codes as constants. |

Paths are relative to `src/Modules/Forms/FormPlatform.Modules.Forms.*` unless a full path is shown.

## 6. Dropdown configuration validation

`ValidateConfiguration` checks that:

- Configuration is a JSON object containing only `required`, `multiple`, and `options`.
- `required` and `multiple`, when provided, are booleans.
- `options` is an array with at least one item.
- Each item is an object containing only `value` and `label`, both non-empty strings.
- Option values are unique using ordinal, case-sensitive comparison.
- Duplicate and unknown properties are reported as errors.

These rules also apply to Drafts. An empty schema may be created first, but a Draft update that contains a Dropdown must include valid options in that request.

## 7. Submission value validation

`ValidateValue` uses the configuration for that field and version:

- A single-select value must be a string equal to one of `options[].value`.
- A multi-select value must be an array of strings; every item must exist in the options and must not repeat.
- A missing or `null` value is accepted when optional and rejected when required.
- An empty string in an optional single-select means no selection. Empty strings inside a multi-select array and values outside the configured options are rejected.
- Labels are for rendering; the server checks submitted values against option values.

Errors use the existing `ErrorDetail` response shape. Clients should rely on the error code and field path, not message text.

## 8. Dropdown error codes

| Constant | Stable code | Purpose |
|---|---|---|
| `FieldErrorCodes.ConfigOptionValueDuplicate` | `field.config.option.value.duplicate` | Two options in one field use the same value. |
| `SubmissionErrorCodes.FieldTypeInvalid` | `submission.field.type.invalid` | JSON value shape does not match single/multiple mode. |
| `SubmissionErrorCodes.FieldValueNotAllowed` | `submission.field.value.not_allowed` | Submitted value is not an option in the published version. |
| `SubmissionErrorCodes.FieldValueDuplicate` | `submission.field.value.duplicate` | A multi-select array repeats an option. |
| `SubmissionErrorCodes.FieldRequired` | `submission.field.required` | A required value or selection is missing. |

Generic configuration failures such as invalid property types, unknown properties, or non-object configuration use the existing `FieldErrorCodes` constants.

## 9. Repeat this process for future types

For another field type, follow this sequence:

1. Choose the JSON value shape sent by the client and a stable type code.
2. Define its configuration contract and `ConfigVersion`. Keep configuration serializable data; never put executable code or expressions in the schema.
3. Create a separate file implementing `IFieldTypeDefinition`. Complete `ConfigurationProperties`, `DefaultConfiguration`, `ValidateConfiguration`, and `ValidateValue`.
4. Add named error constants for new failures instead of scattering code strings.
5. Register the type in `FormsApplicationRegistration`. The existing registry and catalog make it available to validators and the catalog API.
6. Review the full flow: Draft validation, Publish, Runtime response, valid and invalid Submission values, and persistence of valid JSON. Add suitable unit or integration coverage in the existing test projects for each behavior.
7. Update the schema and Submission documentation and, when useful, `FormPlatform.Api.http`. If the type uses only schema configuration and JSON values, no database migration is needed.

## 10. Review checklist

- Is the type in its own file and registered in DI?
- Do defaults match the supported configuration properties?
- Does invalid configuration fail during Draft and Publish validation?
- Does the server validate Submission values even when the browser validates them too?
- Are error codes constants and do errors point to the correct field path?
- Do the catalog and Runtime provide enough information for the front end to render the control?
- Are Persian and English documents and request examples current?
- Does the change really need a table or migration? For types represented only by schema configuration and JSON values, usually it does not.

## Related documentation

- [Schema contract](frontend-docs/FormSchema.md)
- [Submission validation](Submission-Validation.en.md) and its [Persian version](Submission-Validation.fa.md)
- [Persian coding style guide](Code-Style-Guide.fa.md)
