# راهنمای Form Builder و Runtime برای تیم فرانت‌اند

این سند قرارداد فعلی API را برای جلسهٔ هماهنگی و پیاده‌سازی توضیح می‌دهد؛ قابلیت‌های موجود را از مواردی که هنوز endpoint ندارند جدا می‌کند.

## مدل کلی

`Form` هویت و مالکیت فرم را نگه می‌دارد (Platform یا Tenant). `Version` نسخهٔ مستقل Schema و روش دسترسی پاسخ‌دهنده است. صفحه‌ها، بخش‌ها و فیلدها داخل Schema ذخیره می‌شوند؛ برای فیلد API CRUD جداگانه وجود ندارد. فرم‌ساز باید Schema کامل را در Draft بفرستد. نسخهٔ منتشرشده تغییرناپذیر است و برای تغییر باید Version جدید ساخت.

## آدرس و احراز هویت

- آدرس محلی معمولاً `http://127.0.0.1:5080` یا `https://127.0.0.1:7081` است.
- Scalar در `/scalar` و OpenAPI در `/swagger/v1/swagger.json` است.
- درخواست‌های دارای بدنه JSON باید `Content-Type: application/json` داشته باشند.
- در Production، مدیریت فرم Tenant به توکن مدیریتی معتبر و نقش فعال `TenantAdmin` برای Tenant همان توکن نیاز دارد. شناسهٔ Tenant از توکن تعیین می‌شود و در Body ارسال نمی‌شود.
- مدیریت فرم پایه به توکن مدیریتی معتبر و نقش `PlatformAdmin` نیاز دارد.
- در Development ممکن است `X-Tenant-Id` آزمایشی برای مسیرهای Tenant فعال باشد؛ این روش، جریان احراز هویت Production نیست.
- Runtime پاسخ‌دهنده توکن جداگانهٔ معتبر و Scope عملیاتی می‌خواهد؛ هر Bearer token دلخواه کافی نیست.

## دو گردش ساخت و مدیریت فرم

### فرم پایهٔ Platform

Platform Admin برای جایگاهی با `namespace + locationKey` فرم پایه می‌سازد. هر دو مقدار هنگام ذخیره trim و lowercase می‌شوند. Tenantها فرم منتشرشده را استفاده می‌کنند؛ پاسخ همچنان به Tenant پاسخ‌دهنده متصل می‌شود.

| کار | متد و مسیر | بدنه |
|---|---|---|
| ایجاد فرم پایه | `POST /api/v1/platform/forms` | `CreatePlatformFormRequest` |
| فهرست پایه‌های فعال و منتشرشده | `GET /api/v1/platform/forms` | ندارد |
| دریافت فرم با شناسه | `GET /api/v1/platform/forms/{formId}` | ندارد |
| فهرست نسخه‌ها | `GET /api/v1/platform/forms/{formId}/versions` | ندارد |
| ساخت Draft | `POST /api/v1/platform/forms/{formId}/versions` | `{ "schema": "<schema-json-string>" }` |
| جایگزینی Schema در Draft | `PUT /api/v1/platform/forms/{formId}/versions/{versionId}` | `{ "schema": "<schema-json-string>" }` |
| انتشار نسخه | `POST /api/v1/platform/forms/{formId}/versions/{versionId}/publish` | ندارد |

نمونهٔ ایجاد فرم پایه:

```json
{
  "code": "lab-order",
  "name": "فرم سفارش آزمایش",
  "description": "فرم پایهٔ ثبت سفارش",
  "namespace": "laboratory",
  "locationKey": "service-123"
}
```

`tenantId` فرم پایه null است. نسخهٔ Platform همیشه `AuthenticatedIntegration` است و endpoint ساخت نسخه `accessMode` نمی‌گیرد.

### فرم Tenant و شخصی‌سازی پایه

Tenant Admin می‌تواند فرم مستقل بسازد یا از فرم پایهٔ منتشرشده یک کپی مستقل تهیه کند.

| کار | متد و مسیر | بدنه |
|---|---|---|
| ایجاد فرم Tenant | `POST /api/v1/forms` | `CreateFormRequest` |
| فهرست فرم‌های Tenant جاری | `GET /api/v1/forms` | ندارد |
| فهرست پایه‌های قابل استفاده | `GET /api/v1/forms/available` | ندارد |
| ساخت کپی سفارشی | `POST /api/v1/forms/platform/{platformFormId}/customization` | ندارد |
| دریافت فرم Tenant | `GET /api/v1/forms/{formId}` | ندارد |
| دریافت نسخه با ID معلوم | `GET /api/v1/forms/{formId}/versions/{versionId}` | ندارد |
| ساخت Draft | `POST /api/v1/forms/{formId}/versions` | `CreateVersionRequest` |
| جایگزینی Schema در Draft | `PUT /api/v1/forms/{formId}/versions/{versionId}` | `UpdateVersionRequest` |
| انتشار نسخه | `POST /api/v1/forms/{formId}/versions/{versionId}/publish` | ندارد |
| فهرست پاسخ‌های فرم | `GET /api/v1/forms/{formId}/submissions` | ندارد |

نمونهٔ فرم مستقل Tenant:

```json
{
  "code": "contact",
  "name": "فرم تماس",
  "description": "فرم تماس Tenant"
}
```

نمونهٔ ساخت Version:

```json
{
  "accessMode": "AuthenticatedIntegration",
  "schema": "<schema-json-string>"
}
```

`accessMode` یکی از `AuthenticatedIntegration` یا `Public` است و پیش‌فرض آن `AuthenticatedIntegration` است. نسخهٔ سفارشی‌شده از فرم پایه فقط `AuthenticatedIntegration` می‌پذیرد.

ساخت کپی، آخرین نسخهٔ منتشرشدهٔ پایه را در یک Form متعلق به Tenant کپی می‌کند. تا پیش از انتشار سفارشی‌سازی، Runtime همچنان فرم پایه را می‌دهد؛ پس از انتشار، نسخهٔ Tenant مؤثر می‌شود. تغییرهای بعدی فرم پایه خودکار به کپی قبلی منتقل نمی‌شوند.

پاسخ ساخت Form از نوع `FormResponse` است. فیلدهای اصلی آن چنین‌اند:

```json
{
  "id": "00000000-0000-0000-0000-000000000101",
  "tenantId": null,
  "code": "lab-order",
  "name": "فرم سفارش آزمایش",
  "description": "فرم پایه",
  "status": "Draft",
  "createdAtUtc": "2026-12-16T10:00:00Z",
  "updatedAtUtc": "2026-12-16T10:00:00Z",
  "namespace": "laboratory",
  "locationKey": "service-123",
  "baseFormId": null,
  "baseFormVersionId": null
}
```

در فرم مستقل Tenant، `tenantId` شناسهٔ Tenant است و مقادیر `namespace`, `locationKey`, `baseFormId`, `baseFormVersionId` معمولاً null هستند. در کپی سفارشی، دو شناسهٔ `baseFormId` و `baseFormVersionId` به فرم پایه و نسخهٔ مبدا اشاره می‌کنند.

## ترتیب کار پنل فرم‌ساز

1. برای پایه `POST /api/v1/platform/forms` و برای فرم مستقل `POST /api/v1/forms` را فراخوانی کنید.
2. پیش از ساخت فیلدها `GET /api/v1/field-types` را بگیرید تا کد نوع و تنظیمات معتبر مشخص شود.
3. Schema را در فرانت به‌صورت Object نگه دارید.
4. با مسیر نسخهٔ Platform یا Tenant یک Draft بسازید؛ `versionId` از پاسخ برمی‌گردد.
5. هر بار ذخیره، کل Schema را با `PUT .../versions/{versionId}` جایگزین کنید؛ این endpoint ویرایش تک‌فیلد یا Patch نیست.
6. پس از داشتن حداقل یک فیلد معتبر `POST .../publish` را اجرا کنید.
7. شناسه‌های Form و Version پاسخ‌ها را نگه دارید. نسخهٔ Published ویرایش نمی‌شود؛ تغییر بعدی Version جدید می‌خواهد.

اگر Schema در درخواست ساخت Version ارسال نشود، Draft خالی نسخهٔ ۲ ایجاد می‌شود: `{ "schemaVersion": 2, "metadata": {}, "pages": [] }`. ذخیرهٔ Draft خالی مجاز است، اما انتشارش به‌دلیل نداشتن فیلد رد می‌شود.

## ساختار Schema نسخهٔ ۲

در API مدیریت، property به نام `schema` یک **رشته حاوی JSON** است. ساختار JSON داخلی:

```json
{
  "schemaVersion": 2,
  "metadata": { "title": "ثبت سفارش", "description": "اطلاعات سفارش" },
  "pages": [
    {
      "id": "main",
      "title": "اطلاعات سفارش",
      "sections": [
        {
          "id": "customer",
          "title": "مشخصات مشتری",
          "fields": [
            {
              "id": "full-name",
              "type": "standard.text",
              "name": "fullName",
              "label": "نام و نام خانوادگی",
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

قواعد اعتبارسنجی:

- Schema جدید باید `schemaVersion: 2` داشته باشد. `metadata` فقط `title` و `description` اختیاری می‌پذیرد.
- هر Page شامل `id`, `title`, `sections`؛ هر Section شامل `id`, `title`, `fields` است.
- Field باید `id`, `type`, `name`, `label`, `configVersion` مثبت و `config` از نوع Object داشته باشد.
- شناسه‌های page/section/field در کل Schema یکتا هستند. `name` نیز در کل فرم یکتا و نسبت به حروف بزرگ/کوچک غیرحساس است. Submission با `name` کلید می‌خورد؛ `id` را برای شناسایی عنصر در ویرایشگر نگه دارید.
- property ناشناخته یا تکراری رد می‌شود. ترتیب آرایه‌ها ترتیب نمایش است.
- حداکثر اندازه ۲۶۲٬۱۴۴ کاراکتر و عمق JSON حداکثر ۳۲ است. Draft می‌تواند بدون فیلد باشد؛ انتشار حداقل یک فیلد معتبر می‌خواهد.

چون `schema` در بدنهٔ مدیریت رشته است، Object را جداگانه serialize کنید:

```ts
const schema = {
  schemaVersion: 2,
  metadata: { title: "ثبت سفارش" },
  pages: [/* page objects */]
};

const requestBody = {
  accessMode: "AuthenticatedIntegration",
  schema: JSON.stringify(schema)
};
```

در PUT نیز `schema: JSON.stringify(schema)` بفرستید. در `VersionResponse` مدیریت هم `schema` رشته است.

پاسخ ساخت یا خواندن Version از نوع `VersionResponse` است. `schema` در این پاسخ نیز رشتهٔ JSON است؛ زمان‌ها UTC هستند:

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

## Field Typeها

`GET /api/v1/field-types` عمومی است و آرایه‌ای از `FieldTypeResponse` می‌دهد:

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

از `configurationProperties` برای ساخت کنترل‌های ویرایش و از `defaultConfiguration` برای مقدار اولیه استفاده کنید. `options: []` در نوع select فقط مقدار شروع UI است؛ پیش از ذخیره Draft دست‌کم یک گزینه لازم است. مقدار `configVersion` فیلد را از Catalog کپی کنید.

نمونهٔ `config` برای متن، عدد و انتخاب:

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
    { "value": "standard", "label": "معمولی" },
    { "value": "urgent", "label": "فوری" }
  ]
}
```

Field Typeهای قابل قبول در سرور ثبت شده‌اند؛ ارسال `type` دلخواه نوع تازه‌ای ایجاد نمی‌کند. نوع تازه نیازمند تغییر و انتشار سرور است.

## چرخهٔ Version

- وضعیت Form: `Draft`, `Active`, `Archived`. انتشار یک Version فرم را Active می‌کند.
- وضعیت Version: `Draft`, `Published`, `Retired`. فقط Draft قابل ویرایش یا انتشار است.
- شماره نسخه ترتیبی و `id` نسخه GUID مستقل است.
- انتشار، Schema را دوباره اعتبارسنجی می‌کند، حداقل یک Field می‌خواهد و `publishedAtUtc` ثبت می‌کند.
- نسخهٔ Published immutable است. تغییرات بعدی را در نسخهٔ جدید بسازید؛ Runtime بالاترین شمارهٔ منتشرشده را انتخاب می‌کند.
- Versionهای Platform همواره `AuthenticatedIntegration` هستند. AccessMode فرم Tenant هنگام ساخت نسخه تعیین می‌شود و با PUT Schema تغییر نمی‌کند.

## Runtime پاسخ‌دهنده

برای گرفتن فرم با جایگاه از Resolve استفاده کنید:

```http
GET /api/v1/runtime/forms/resolve?namespace=laboratory&locationKey=service-123
Authorization: Bearer <respondent-access-token>
```

Scope لازم `form.runtime.access` است. پاسخ Runtime، برخلاف API مدیریت، Schema را به‌شکل **Object** برمی‌گرداند:

```json
{
  "formId": "00000000-0000-0000-0000-000000000101",
  "versionId": "00000000-0000-0000-0000-000000000201",
  "versionNumber": 2,
  "schemaVersion": 2,
  "schema": {
    "schemaVersion": 2,
    "metadata": { "title": "ثبت سفارش" },
    "pages": []
  }
}
```

همچنین `GET /api/v1/runtime/forms/{formId}` آخرین نسخهٔ قابل پاسخ را می‌دهد؛ مسیر `/forms/{formId}/versions/{versionId}` نسخهٔ منتشرشدهٔ مشخص را می‌دهد. Resolve از Tenant داخل توکن برای انتخاب فرم مؤثر استفاده می‌کند؛ query نمی‌تواند Tenant را عوض کند.

ثبت پاسخ با `name` فیلد به‌عنوان کلید:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Authorization: Bearer <respondent-access-token>
Content-Type: application/json
```

```json
{
  "data": {
    "fullName": "سارا احمدی",
    "age": 34,
    "urgency": "urgent"
  }
}
```

Scope لازم `submission.create` است. Tenant، Integration و هویت پاسخ‌دهنده از توکن معتبر خوانده می‌شوند؛ آن‌ها را در Body نفرستید. برای select تک‌گزینه‌ای مقدار string و برای `multiple: true` آرایه‌ای از stringهای یکتا بفرستید. هر مقدار باید در گزینه‌های نسخهٔ منتشرشده باشد.

پاسخ موفق `SubmissionResponse` با `201 Created` شامل شناسهٔ پاسخ، Tenant، Form، Version دقیق، داده و زمان ثبت است. در مسیر Public، `externalSubjectId`, `integrationId`, `issuer` تهی هستند:

```json
{
  "id": "00000000-0000-0000-0000-000000000301",
  "tenantId": "00000000-0000-0000-0000-000000000001",
  "formId": "00000000-0000-0000-0000-000000000101",
  "formVersionId": "00000000-0000-0000-0000-000000000201",
  "data": { "fullName": "سارا احمدی", "age": 34, "urgency": "urgent" },
  "externalSubjectId": "respondent-42",
  "integrationId": "00000000-0000-0000-0000-000000000401",
  "issuer": "https://identity.example.test",
  "createdAtUtc": "2026-12-16T10:20:00Z"
}
```

فرم Tenant با `accessMode: Public` از مسیر ناشناس استفاده می‌کند:

- `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}`
- `POST /api/v1/public/runtime/forms/{formId}/versions/{versionId}/submissions`

این مسیر برای فرم Public متعلق به Tenant است، نه فرم پایهٔ Platform.

## پاسخ و خطا

ساخت Form، Version و Submission با `201 Created`؛ خواندن، ویرایش Draft و انتشار با `200 OK` برمی‌گردد. خطاها Problem Details هستند و برای Schema/Submission ممکن است `errors` داشته باشند:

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

- `400`: Tenant context، Schema یا داده نامعتبر.
- `401`: توکن لازم غایب یا نامعتبر.
- `403`: نقش مدیریتی یا Scope لازم وجود ندارد.
- `404`: Form/Version موجود یا در دسترس این Tenant/حالت نیست.
- `409`: تعارض یکتایی، وضعیت غیر Draft یا ویرایش هم‌زمان. در تعارض هم‌زمانی، داده را دوباره بخوانید و تغییر کاربر را اعمال کنید.

`path` محل خطا را در JSON نشان می‌دهد؛ مثلاً `pages[0].sections[0].fields[1].config.minLength`.

## محدودیت‌هایی که روی طراحی پنل اثر دارند

- API حذف Form یا Version وجود ندارد.
- با اینکه وضعیت‌های `Archived` و `Retired` در مدل وجود دارند، endpoint آرشیو فرم یا بازنشسته‌کردن نسخه ارائه نشده است.
- API ویرایش `code`, `name`, `description`, `namespace` یا `locationKey` وجود ندارد.
- برای فرم Tenant API فهرست Versionها وجود ندارد. دریافت Version نیازمند دانستن `versionId` است؛ پنل باید شناسهٔ دریافتی هنگام ساخت را نگه دارد و فعلاً نمی‌تواند تاریخچهٔ کامل را از سرور بخواند.
- فرم Platform API فهرست Version دارد: `GET /api/v1/platform/forms/{formId}/versions`.
- Field و Section جداگانه ذخیره نمی‌شوند؛ هر بار کل Schema Draft جایگزین می‌شود.
- فرم پایه تا زمانی که Active و دارای Version منتشرشده نشده در `/api/v1/forms/available` ظاهر نمی‌شود.

برای سایر سرویس‌ها [قرارداد کلی API](API-Contracts.fa.md) و برای جزئیات بیشتر Schema، [مرجع Form Schema](FormSchema.md) را ببینید.
