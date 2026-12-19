# Submission Value Validation

This document describes how values sent by a respondent are checked. Validation runs in the Forms
Application layer before a Submission is created or persisted.

## Request flow

The front end first retrieves the published schema:

```http
GET /api/v1/runtime/forms/{formId}/versions/{versionId}
X-Tenant-Id: {tenantId}
```

The response contains the form and version IDs, version number, schema version, and the schema as
JSON. The requested version must be published. A Draft or a version outside the requesting Tenant
returns `404 Not Found`.

Response shape:

```json
{
  "formId": "11111111-1111-1111-1111-111111111111",
  "versionId": "22222222-2222-2222-2222-222222222222",
  "versionNumber": 1,
  "schemaVersion": 2,
  "schema": {
    "schemaVersion": 2,
    "metadata": {},
    "pages": []
  }
}
```

Browser access is controlled by `Cors:AllowedOrigins` in
`src/Presentation/FormPlatform.Api/appsettings.json`. An empty array or `*` allows any origin in
every environment; a list of exact origins restricts browser access to those origins. Exact origins
contain a scheme, host, and optional port; paths, queries, and fragments are not part of an origin.

The client then sends values to:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Content-Type: application/json
X-Tenant-Id: {tenantId}
```

The body must contain a `data` object. Property names inside `data` must exactly match the field
`name` values in the schema:

```json
{
  "data": {
    "fullName": "Ada Lovelace",
    "age": 35,
    "nickname": null
  }
}
```

## What is checked?

1. `data` must be present, valid JSON, and a JSON object. Arrays and scalar values are rejected.
   JSON data is limited to 262,144 characters and a depth of 32.
2. Every property must refer to a field in the same form version. Unknown properties are rejected.
3. Duplicate JSON property names are rejected. Schema field names are unique; submission property
   matching is exact and case-sensitive.
4. Each field value is validated by its registered field type. Missing or `null` values are accepted
   only for optional fields.
5. When all checks pass, the Submission is stored with its Tenant, form, and published version IDs;
   the API returns `201 Created`.

## Current field type rules

| Type code | Expected value | Configuration and behavior |
|---|---|---|
| `standard.text` | JSON string | `required` also rejects empty or whitespace-only strings; `minLength` and `maxLength` constrain string length. |
| `standard.number` | JSON number convertible to `decimal` | `min` and `max` set bounds; `integerOnly: true` rejects fractions; `required` rejects missing or `null` values. |
| `standard.select` | One option `value` string or an array of strings | `multiple` determines the JSON shape; every value must exist in the options for the published version; `required` rejects no selection. |

Options are defined in `config.options` as `{ "value": "...", "label": "..." }`. The front end displays `label` and submits `value`. Option values must be unique within the field. Values outside the option list and repeated values in a multi-select array are rejected. See the [field type guide](Adding-Field-Type.en.md) for the full configuration and lifecycle.

Example multi-select field configuration:

```json
{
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

Matching Submission data:

```json
{
  "data": {
    "topics": ["product", "support"]
  }
}
```

Schema fragment containing these field definitions (see [the schema contract](frontend-docs/FormSchema.md) for the
complete document):

```json
{
  "fields": [
    {
      "type": "standard.text",
      "name": "fullName",
      "config": { "required": true, "minLength": 2, "maxLength": 80 }
    },
    {
      "type": "standard.number",
      "name": "age",
      "config": { "required": true, "min": 18, "max": 120, "integerOnly": true }
    }
  ]
}
```

Valid values for these fields:

```json
{
  "data": {
    "fullName": "Ada Lovelace",
    "age": 36
  }
}
```

Invalid values: the name is too short, and the age is below the minimum and is fractional:

```json
{
  "data": {
    "fullName": "A",
    "age": 17.5
  }
}
```

## Validation error response

Validation failures return `400 Bad Request` as Problem Details. Each item in the `errors` array has
a stable `code`, a JSON `path`, and a displayable `message`:

```json
{
  "type": "about:blank",
  "title": "The request is invalid.",
  "status": 400,
  "detail": "Submission data does not match the published form fields.",
  "errors": [
    {
      "code": "submission.field.required",
      "path": "data.fullName",
      "message": "A value is required."
    }
  ]
}
```

Current error codes:

| Code | Meaning |
|---|---|
| `Submissions.InvalidData` | The data JSON is invalid, empty, or exceeds the allowed size. |
| `submission.data.object.required` | `data` must be an object. |
| `submission.data.property.duplicate` | A JSON property is repeated. |
| `submission.data.property.unknown` | The field name is not defined in this form version. |
| `submission.field.required` | A required field is missing or `null`. |
| `submission.field.type.invalid` | The JSON value kind does not match the field type. |
| `submission.field.value.too_short` / `submission.field.value.too_long` | A text value is outside the configured length. |
| `submission.field.value.out_of_range` | A number is below its minimum or above its maximum. |
| `submission.field.integer.required` | The field accepts integers only. |
| `submission.field.value.not_allowed` | The submitted choice is not present in this form version's options. |
| `submission.field.value.duplicate` | A choice is repeated in a multi-select value. |

Use `code` and `path` to associate errors with controls. Current `message` values are English and
are not localized through Resources yet. Client behavior should not depend on message text alone.

## Source walkthrough, step by step

To follow a request, start at the HTTP endpoint and move down to the repository:

1. `src/Presentation/FormPlatform.Api/Program.cs` registers Application and Infrastructure services and
   enables runtime routes with `MapRuntimeEndpoints()`. `UseTenantResolution()` resolves the request
   Tenant before endpoint execution.
2. `src/Presentation/FormPlatform.Api/TenantResolutionMiddleware.cs` invokes the resolver and stores its
   result in `ScopedTenantContext`. In Development, the resolver reads `X-Tenant-Id`.
   `src/Presentation/FormPlatform.Api/TenantEndpointExtensions.cs` adds a filter to `/api/v1/runtime` that
   stops requests without a resolved Tenant with HTTP 400.
3. `src/Presentation/FormPlatform.Api/Endpoints/RuntimeEndpoints.cs` maps the Runtime routes.
   `GetPublishedFormAsync` loads a version through `IFormsService`, returns 404 for a Draft, and
   converts the stored schema to JSON for the front end. `CreateSubmissionAsync` reads `data` from
   the body and passes its raw JSON to `ISubmissionManager.CreateAsync`; missing `data` returns 400.
4. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionManager.cs` orchestrates
   the use case. It checks the Tenant and form/version, requires Published status, and revalidates
   the schema with `IFormSchemaValidator.ValidateForPublish`. It then validates the submitted data.
   `Submission.Create` and persistence happen only when there are no errors.
5. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionDataValidator.cs` parses
   the JSON, requires `data` to be an object, finds duplicate and unknown properties, and calls
   `ValidateValue` on the matching registered field type for every schema field.
6. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypes.cs` contains the
   `IFieldTypeDefinition` contract, registry, and text/number field types. The Dropdown definition
   is in its own `DropdownFieldTypeDefinition.cs` file. Each implementation validates its JSON
   values and configuration; `FormsApplicationRegistration.cs` registers all field types.
7. `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Submission.cs` stores Tenant, form, and
   version IDs with the JSON, and checks basic invariants such as valid IDs and JSON. Schema-based
   field matching belongs to Application, not this Entity.
8. `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/EfSubmissionRepository.cs` adds and
   saves the entity. `SubmissionConfiguration.cs` configures the table and composite Tenant/Form/
   Version foreign keys; `FormDbContext.cs` applies the Tenant query filters.
9. The result returns to `RuntimeEndpoints`. Success becomes `201 Created`; errors are converted by
   `src/Presentation/FormPlatform.Api/ApiResultMapper.cs` to an HTTP status and Problem Details, including
   the `errors` array.

## Source files and what to look for

| File | What it contains |
|---|---|
| `src/Presentation/FormPlatform.Api/Program.cs` | Service composition and middleware order; CORS registration and Runtime route mapping. |
| `src/Presentation/FormPlatform.Api/TenantResolutionMiddleware.cs` | Places the resolver result into the request's current Tenant context. |
| `src/Presentation/FormPlatform.Api/ScopedTenantContext.cs` | Holds the current Tenant and whether resolution succeeded for this request. |
| `src/Presentation/FormPlatform.Api/TenantEndpointExtensions.cs` | Shared filter for Tenant-scoped endpoints; returns 400 when Tenant resolution failed. |
| `src/Presentation/FormPlatform.Api/Endpoints/RuntimeEndpoints.cs` | Published schema retrieval, Submission creation, and Submission read routes; HTTP input enters the use case here. |
| `src/Presentation/FormPlatform.Api/ApiResultMapper.cs` | Converts Application Results to HTTP status codes and Problem Details. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/ISubmissionManager.cs` | The use case contract for creating, retrieving, and listing Submissions. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionManager.cs` | The order of Tenant, Published version, schema, data, entity creation, and persistence checks. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/FormsService.cs` | Draft validation during version creation/editing and stricter validation during Publish; SubmissionManager rechecks the published schema before each submission. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/IFormsService.cs` | Form/version use case contract used by the Runtime endpoint to retrieve a version. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionDataValidator.cs` | Data JSON checks, field matching, unknown/duplicate properties, and paths such as `data.age`. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/FormSchemaValidator.cs` | Schema structure, unique IDs and names, registered types, and field configuration checks. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/SchemaValidation.cs` | Validation result types and the version 2 schema serializer/parser. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/LegacySchemaMigrator.cs` | In-memory normalization of legacy schemas for validation; it does not rewrite stored data. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Schema/FormSchema.cs` | The schema tree: `pages → sections → fields`, including field definitions. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypes.cs` | The field type registry and value rules for text and number fields. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/DropdownFieldTypeDefinition.cs` | Option configuration and single/multiple choice validation. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypeCatalog.cs` | Projects registered definitions into data returned by `GET /api/v1/field-types`, which the front end can use to discover field types and settings. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/FormsApplicationRegistration.cs` | Dependency injection registrations for validators, registry, built-in types, and services. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Contracts/FormsDtos.cs` | HTTP contracts such as `CreateSubmissionRequest`, `SubmissionResponse`, and `RuntimeFormResponse`. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Contracts/Errors/SubmissionErrorCodes.cs` | Stable error code constants intended for clients. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Submission.cs` | The stored Submission entity and its basic invariants. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/ISubmissionRepository.cs` | The persistence contract for add, Tenant-scoped read, and form listing. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/EfSubmissionRepository.cs` | EF Core persistence implementation for Submissions. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/SubmissionConfiguration.cs` | Table mapping, index, and composite foreign-key configuration. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormDbContext.cs` | DbSets, EF configuration discovery, and Tenant query filters. |
| `tests/FormPlatform.Api.IntegrationTests/ApiTests.cs` | An end-to-end example covering form setup, publish, runtime schema retrieval, valid/invalid values, and Tenant isolation. |

Open `src/Presentation/FormPlatform.Api/FormPlatform.Api.http` alongside this guide to see the HTTP routes
and request bodies.

## Trace one validation failure through the code

Assume `age` must be an integer from 18 to 120, and the client sends `17.5`:

1. After confirming the version is Published, `SubmissionManager.CreateAsync` calls
   `SubmissionDataValidator.Validate`.
2. The validator finds `age` in the schema and the registry returns
   `NumberFieldTypeDefinition.ValidateValue`.
3. The number implementation creates two errors: the value is below `min`, and it violates
   `integerOnly`.
4. The errors are placed in the `Result` with the path `data.age`; `Submission.Create` and
   persistence are skipped.
5. `ApiResultMapper` converts the result to HTTP 400 Problem Details. The front end can use `code`
   and `path` to display the errors beside the age control.

## CORS files for browser integration

| File | Responsibility |
|---|---|
| `src/Presentation/FormPlatform.Api/appsettings.json` | Defaults `Cors:AllowedOrigins` to `*`; an empty array also allows any origin. Set exact origins to restrict access. |
| `src/Presentation/FormPlatform.Api/Common/ApiCorsSettings.cs` | Strongly typed CORS settings model. |
| `src/Presentation/FormPlatform.Api/Extensions/CorsRegistration.cs` | Uses `AllowAnyOrigin` for an empty list or `*`, and `WithOrigins` for an exact list. |
| `src/Presentation/FormPlatform.Api/Program.cs` | Registers the policy and calls `UseCors()` before authentication and Tenant middleware so preflight requests can be answered. |

This validates values against the published version's field contract. Complex business rules,
browser-side validation, cross-field conditions, files, dates, and custom field types are not
implemented yet.

