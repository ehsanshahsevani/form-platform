# Form Builder and Runtime Guide for Frontend Teams

This guide describes the current API contract for frontend planning and implementation. It separates supported routes from capabilities that do not have an endpoint yet.

## Core model

A `Form` owns stable identity and ownership information (Platform or Tenant). A `Version` contains one schema and respondent access mode. Pages, sections, and fields are stored inside the schema; fields do not have separate CRUD endpoints. The form builder sends the complete schema to a Draft version. Published versions are immutable, so changes require a new version.

## Base URL and authentication

- Local API profiles are usually `http://127.0.0.1:5080` and `https://127.0.0.1:7081`.
- Scalar is at `/scalar`; OpenAPI is at `/swagger/v1/swagger.json`.
- JSON requests with a body use `Content-Type: application/json`.
- In Production, Tenant form management requires a valid management token and an active `TenantAdmin` role for the token's Tenant. The Tenant ID comes from the token and is not sent in the request body.
- Platform form management requires a valid management token and `PlatformAdmin` role.
- Development may allow a test `X-Tenant-Id` on Tenant routes. This is not the Production authentication flow.
- Respondent Runtime requires a valid respondent token and operation scopes. An arbitrary Bearer token is not enough.

## The two form-management workflows

### Platform base forms

A Platform Admin creates a shared base form for a `namespace + locationKey`. Both values are trimmed and lowercased when stored. Tenants can use a published base form, while each response remains associated with the responding Tenant.

| Operation | Method and route | Body |
|---|---|---|
| Create base form | `POST /api/v1/platform/forms` | `CreatePlatformFormRequest` |
| List active, published base forms | `GET /api/v1/platform/forms` | None |
| Read form by ID | `GET /api/v1/platform/forms/{formId}` | None |
| List versions | `GET /api/v1/platform/forms/{formId}/versions` | None |
| Create Draft | `POST /api/v1/platform/forms/{formId}/versions` | `{ "schema": "<schema-json-string>" }` |
| Replace Draft schema | `PUT /api/v1/platform/forms/{formId}/versions/{versionId}` | `{ "schema": "<schema-json-string>" }` |
| Publish version | `POST /api/v1/platform/forms/{formId}/versions/{versionId}/publish` | None |

Example:

```json
{
  "code": "lab-order",
  "name": "Laboratory order form",
  "description": "Shared base order form",
  "namespace": "laboratory",
  "locationKey": "service-123"
}
```

A base Form has `tenantId: null`. Platform versions always use `AuthenticatedIntegration`; their create endpoint does not accept `accessMode`.

### Tenant-owned forms and customizations

A Tenant Admin can create an independent Form or make an independent copy of a published Platform base form.

| Operation | Method and route | Body |
|---|---|---|
| Create Tenant Form | `POST /api/v1/forms` | `CreateFormRequest` |
| List Forms for current Tenant | `GET /api/v1/forms` | None |
| List available base forms | `GET /api/v1/forms/available` | None |
| Create customization copy | `POST /api/v1/forms/platform/{platformFormId}/customization` | None |
| Read Tenant Form | `GET /api/v1/forms/{formId}` | None |
| Read a version by known ID | `GET /api/v1/forms/{formId}/versions/{versionId}` | None |
| Create Draft | `POST /api/v1/forms/{formId}/versions` | `CreateVersionRequest` |
| Replace Draft schema | `PUT /api/v1/forms/{formId}/versions/{versionId}` | `UpdateVersionRequest` |
| Publish version | `POST /api/v1/forms/{formId}/versions/{versionId}/publish` | None |
| List Form submissions | `GET /api/v1/forms/{formId}/submissions` | None |

Create an independent Tenant Form:

```json
{
  "code": "contact",
  "name": "Contact form",
  "description": "Tenant contact form"
}
```

Create a Tenant version:

```json
{
  "accessMode": "AuthenticatedIntegration",
  "schema": "<schema-json-string>"
}
```

`accessMode` is `AuthenticatedIntegration` or `Public`; it defaults to `AuthenticatedIntegration`. A customization copied from a Platform form only accepts `AuthenticatedIntegration`.

Creating a customization copies the latest published base version into a Form owned by the current Tenant. Runtime continues to serve the base until the customization is published. After publication, the Tenant version becomes effective. Later Platform changes are not automatically copied to existing customizations.

Form creation returns `FormResponse`:

```json
{
  "id": "00000000-0000-0000-0000-000000000101",
  "tenantId": null,
  "code": "lab-order",
  "name": "Laboratory order form",
  "description": "Shared base form",
  "status": "Draft",
  "createdAtUtc": "2026-12-16T10:00:00Z",
  "updatedAtUtc": "2026-12-16T10:00:00Z",
  "namespace": "laboratory",
  "locationKey": "service-123",
  "baseFormId": null,
  "baseFormVersionId": null
}
```

For a Tenant-owned Form, `tenantId` is the Tenant ID and `namespace`, `locationKey`, `baseFormId`, and `baseFormVersionId` are usually null. For a customization, `baseFormId` and `baseFormVersionId` identify the source base form and version.

## Recommended form-builder sequence

1. Create a base Form with `POST /api/v1/platform/forms`, or a Tenant-owned Form with `POST /api/v1/forms`.
2. Call `GET /api/v1/field-types` before creating fields to discover supported codes and configuration.
3. Keep the schema as an object in the frontend editor.
4. Create a Draft with the Platform or Tenant version route. The response returns `versionId`.
5. On each save, replace the complete schema with `PUT .../versions/{versionId}`. This is not a field-level or patch endpoint.
6. Call `POST .../publish` when the schema has at least one valid field.
7. Retain the returned Form and Version IDs. Published versions cannot be edited; create a new Draft for later changes.

Creating a version without a schema creates an empty version 2 schema: `{ "schemaVersion": 2, "metadata": {}, "pages": [] }`. An empty Draft can be saved but cannot be published.

## Schema version 2

In management requests, `schema` is a **string containing JSON**. The JSON inside the string has this shape:

```json
{
  "schemaVersion": 2,
  "metadata": { "title": "Order registration", "description": "Order details" },
  "pages": [
    {
      "id": "main",
      "title": "Order details",
      "sections": [
        {
          "id": "customer",
          "title": "Customer details",
          "fields": [
            {
              "id": "full-name",
              "type": "standard.text",
              "name": "fullName",
              "label": "Full name",
              "configVersion": 1,
              "config": { "required": true, "minLength": 2, "maxLength": 120 }
            }
          ]
        }
      ]
    }
  ]
}
```

Validation rules:

- New schemas use `schemaVersion: 2`. `metadata` only accepts optional `title` and `description`.
- Each Page has `id`, `title`, and `sections`; each Section has `id`, `title`, and `fields`.
- A Field requires non-empty `id`, `type`, `name`, and `label`, a positive `configVersion`, and an object `config`.
- Page, section, and field IDs must be unique across the schema. Field `name` values must also be unique case-insensitively. Submission data is keyed by `name`; use `id` to track editor elements.
- Unknown or duplicate schema properties are rejected. Array order determines display order.
- Maximum length is 262,144 characters and maximum JSON depth is 32. Drafts may have no fields; publication requires at least one valid field.

Serialize the schema object separately because the management `schema` property is a string:

```ts
const schema = {
  schemaVersion: 2,
  metadata: { title: "Order registration" },
  pages: [/* page objects */]
};

const requestBody = {
  accessMode: "AuthenticatedIntegration",
  schema: JSON.stringify(schema)
};
```

Use `JSON.stringify(schema)` for `PUT` as well. Management `VersionResponse.schema` is also a string.

Creating or reading a version returns `VersionResponse`. Its `schema` remains a JSON string, and timestamps are UTC:

```json
{
  "id": "00000000-0000-0000-0000-000000000201",
  "formId": "00000000-0000-0000-0000-000000000101",
  "versionNumber": 1,
  "schemaVersion": 2,
  "status": "Draft",
  "accessMode": "AuthenticatedIntegration",
  "schema": "{\"schemaVersion\":2,\"metadata\":{},\"pages\":[]}",
  "createdAtUtc": "2026-12-16T10:05:00Z",
  "publishedAtUtc": null
}
```

## Field types

`GET /api/v1/field-types` is public and returns an array of `FieldTypeResponse` values:

```json
[
  {
    "code": "standard.text",
    "dataType": "string",
    "configVersion": 1,
    "configurationProperties": [
      { "name": "required", "dataType": "boolean", "required": false, "defaultValue": false },
      { "name": "minLength", "dataType": "integer", "required": false, "defaultValue": null },
      { "name": "maxLength", "dataType": "integer", "required": false, "defaultValue": null }
    ],
    "defaultConfiguration": { "required": false }
  },
  {
    "code": "standard.number",
    "dataType": "number",
    "configVersion": 1,
    "configurationProperties": [
      { "name": "required", "dataType": "boolean", "required": false, "defaultValue": false },
      { "name": "min", "dataType": "number", "required": false, "defaultValue": null },
      { "name": "max", "dataType": "number", "required": false, "defaultValue": null },
      { "name": "integerOnly", "dataType": "boolean", "required": false, "defaultValue": false }
    ],
    "defaultConfiguration": { "required": false, "integerOnly": false }
  },
  {
    "code": "standard.select",
    "dataType": "string",
    "configVersion": 1,
    "configurationProperties": [
      { "name": "required", "dataType": "boolean", "required": false, "defaultValue": false },
      { "name": "multiple", "dataType": "boolean", "required": false, "defaultValue": false },
      { "name": "options", "dataType": "array", "required": true, "defaultValue": [] }
    ],
    "defaultConfiguration": { "required": false, "multiple": false, "options": [] }
  }
]
```

Use `configurationProperties` to create editor controls and `defaultConfiguration` for initial values. The empty `options` default for `standard.select` is only an editor starting value; add at least one valid option before saving a Draft. Copy `configVersion` from the catalog.

Examples of field `config` values:

```json
{ "required": true, "minLength": 2, "maxLength": 120 }
```

```json
{ "required": false, "min": 0, "max": 100, "integerOnly": true }
```

```json
{
  "required": true,
  "multiple": false,
  "options": [
    { "value": "standard", "label": "Standard" },
    { "value": "urgent", "label": "Urgent" }
  ]
}
```

Field types are registered on the server. The frontend cannot create a new type by submitting an arbitrary `type`; a new type requires a server change and deployment.

## Version lifecycle

- Form statuses are `Draft`, `Active`, and `Archived`. Publishing a version activates its Form.
- Version statuses are `Draft`, `Published`, and `Retired`. Only Draft versions can be edited or published.
- Version numbers are sequential; every Version also has its own GUID ID.
- Publishing validates the schema again, requires at least one field, and sets `publishedAtUtc`.
- Published versions are immutable. Create a new version for changes; Runtime selects the highest-numbered published version.
- Platform versions always use `AuthenticatedIntegration`. Tenant `accessMode` is selected at version creation and cannot be changed by the schema update endpoint.

## Respondent Runtime

Resolve a form by location with:

```http
GET /api/v1/runtime/forms/resolve?namespace=laboratory&locationKey=service-123
Authorization: Bearer <respondent-access-token>
```

This requires `form.runtime.access`. Unlike the management response, Runtime returns Schema as an **object**:

```json
{
  "formId": "00000000-0000-0000-0000-000000000101",
  "versionId": "00000000-0000-0000-0000-000000000201",
  "versionNumber": 2,
  "schemaVersion": 2,
  "schema": {
    "schemaVersion": 2,
    "metadata": { "title": "Order registration" },
    "pages": []
  }
}
```

`GET /api/v1/runtime/forms/{formId}` also returns the latest runtime version. Use `/forms/{formId}/versions/{versionId}` to request one published version. Resolve uses the Tenant in the token to choose the effective form; a query parameter cannot change the Tenant.

Submit values using each field's `name`:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Authorization: Bearer <respondent-access-token>
Content-Type: application/json
```

```json
{
  "data": {
    "fullName": "Sara Ahmadi",
    "age": 34,
    "urgency": "urgent"
  }
}
```

This requires `submission.create`. Tenant, Integration, and respondent identity come from the validated token and must not be sent in the body. For `standard.select`, send one string when `multiple: false`, or an array of unique strings when `multiple: true`. Values must exist in the published version's options.

A successful request returns `201 Created` and a `SubmissionResponse` containing the response ID, Tenant, Form, exact version, submitted data, and creation time. For Public submissions, `externalSubjectId`, `integrationId`, and `issuer` are null:

```json
{
  "id": "00000000-0000-0000-0000-000000000301",
  "tenantId": "00000000-0000-0000-0000-000000000001",
  "formId": "00000000-0000-0000-0000-000000000101",
  "formVersionId": "00000000-0000-0000-0000-000000000201",
  "data": { "fullName": "Sara Ahmadi", "age": 34, "urgency": "urgent" },
  "externalSubjectId": "respondent-42",
  "integrationId": "00000000-0000-0000-0000-000000000401",
  "issuer": "https://identity.example.test",
  "createdAtUtc": "2026-12-16T10:20:00Z"
}
```

Tenant-owned Forms with `accessMode: Public` use anonymous routes:

- `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}`
- `POST /api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions`

These routes are for Public Tenant Forms, not Platform base forms.

## Responses and errors

Create Form, Version, and Submission calls return `201 Created`; reads, Draft updates, and publishing return `200 OK`. Errors use Problem Details and may include `errors`:

```json
{
  "type": "about:blank",
  "title": "The request is invalid.",
  "status": 400,
  "detail": "The form schema is invalid.",
  "code": "Forms.InvalidSchema",
  "errors": [
    {
      "code": "field.type.unknown",
      "path": "pages[0].sections[0].fields[0].type",
      "message": "The field type is not supported."
    }
  ]
}
```

- `400`: missing Tenant context, invalid schema, or invalid Submission data.
- `401`: required token is missing or invalid.
- `403`: required management role or scope is missing.
- `404`: Form/Version is missing or unavailable to this Tenant/access mode.
- `409`: uniqueness conflict, a non-Draft version, or a concurrent change. Reload before applying edits after a concurrency conflict.

The error `path` identifies the JSON location, such as `pages[0].sections[0].fields[1].config.minLength`.

## Current API gaps

- There is no Form or Version delete endpoint.
- Although `Archived` and `Retired` statuses exist in the model, there is no endpoint to archive a Form or retire a Version.
- There is no endpoint to edit Form metadata (`code`, `name`, `description`, `namespace`, or `locationKey`).
- Tenant Forms have no Version-list endpoint. A version can be read only when its ID is known; retain IDs returned when creating versions. The frontend cannot currently load complete Tenant version history from the API.
- Platform Forms do have a version-list endpoint: `GET /api/v1/platform/forms/{formId}/versions`.
- Fields and sections are not stored or updated individually; every save replaces the complete Draft schema.
- A Platform base Form appears in `/api/v1/forms/available` only after it is Active and has a published version.

See the [complete API contract](API-Contracts.en.md) and the [Form Schema reference](FormSchema.md) for related API and schema details.
