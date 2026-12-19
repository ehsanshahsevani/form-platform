# اعتبارسنجی مقدارهای Submission

این سند رفتار فعلی اعتبارسنجی داده‌ای را توضیح می‌دهد که کاربر هنگام پر کردن یک فرم ارسال می‌کند.
اعتبارسنجی در لایهٔ Forms Application و پیش از ساخت و ذخیرهٔ Submission انجام می‌شود.

## مسیر درخواست

فرانت ابتدا Schema نسخهٔ منتشرشده را می‌گیرد:

```http
GET /api/v1/runtime/forms/{formId}/versions/{versionId}
X-Tenant-Id: {tenantId}
```

پاسخ شامل `formId`، `versionId`، شماره و نسخهٔ Schema و خود Schema به‌شکل JSON است. نسخه باید
منتشرشده باشد؛ Draft یا نسخه‌ای که به Tenant درخواست‌کننده تعلق ندارد `404 Not Found` می‌دهد.

شکل خلاصهٔ پاسخ:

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

برای اتصال مرورگر فرانت، CORS از `Cors:AllowedOrigins` خوانده می‌شود. آرایهٔ خالی یا مقدار `*`
همهٔ Originها را در هر محیط مجاز می‌کند؛ با واردکردن Originهای دقیق، فقط همان مبدأها پذیرفته
می‌شوند. این تنظیم در `src/Presentation/FormPlatform.Api/appsettings.json` قرار دارد و به محیط
Development یا Production وابسته نیست. Origin دقیق باید شامل scheme، host و در صورت نیاز port باشد؛
مسیر، query و fragment جزو Origin نیستند.

سپس داده‌ها را به Endpoint زیر می‌فرستد:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Content-Type: application/json
X-Tenant-Id: {tenantId}
```

بدنه باید یک شیء `data` داشته باشد. نام propertyهای داخل `data` باید دقیقاً با `name` فیلدهای Schema
برابر باشد:

```json
{
  "data": {
    "fullName": "Ada Lovelace",
    "age": 35,
    "nickname": null
  }
}
```

## چه چیزهایی بررسی می‌شود؟

1. `data` باید موجود، JSON معتبر و یک object باشد. آرایه یا مقدار ساده پذیرفته نمی‌شود.
   اندازهٔ JSON حداکثر ۲۶۲٬۱۴۴ نویسه و عمق آن حداکثر ۳۲ سطح است.
2. هر property باید به فیلدی در همان نسخهٔ فرم اشاره کند؛ property ناشناخته رد می‌شود.
3. نام property تکراری در JSON رد می‌شود. نام فیلدها در Schema یکتا هستند؛ تطبیق نام هنگام
   ارسال مقدار دقیق و حساس به بزرگی/کوچکی حروف است.
4. هر فیلد با پیاده‌سازی نوع خودش اعتبارسنجی می‌شود. مقدار حذف‌شده یا `null` فقط برای فیلد
   اختیاری پذیرفته است.
5. اگر همهٔ بررسی‌ها موفق باشند، Submission با شناسهٔ Tenant، فرم و نسخهٔ منتشرشده ذخیره
   می‌شود و پاسخ `201 Created` برمی‌گردد.

## قواعد نوع‌های فعلی

| کد نوع | مقدار مورد انتظار | تنظیمات و رفتار |
|---|---|---|
| `standard.text` | رشتهٔ JSON | `required` مقدار خالی یا فقط فاصله را هم رد می‌کند؛ `minLength` و `maxLength` طول رشته را محدود می‌کنند. |
| `standard.number` | عدد JSON قابل تبدیل به `decimal` | `min` و `max` بازه را تعیین می‌کنند؛ `integerOnly: true` اعشار را رد می‌کند؛ `required` حذف یا `null` بودن مقدار را رد می‌کند. |
| `standard.select` | رشتهٔ `value` یک گزینه یا آرایه‌ای از رشته‌ها | `multiple` شکل مقدار را تعیین می‌کند؛ هر مقدار باید در `options` همان نسخهٔ منتشرشده باشد؛ `required` نبودن انتخاب را رد می‌کند. |

گزینه‌ها در `config.options` و به‌صورت `{ "value": "...", "label": "..." }` تعریف می‌شوند. فرانت `label` را نمایش می‌دهد و `value` را ارسال می‌کند. مقدارهای `value` در همان فیلد باید یکتا باشند. مقدار خارج از گزینه‌ها و مقدار تکراری در آرایهٔ چندانتخابی پذیرفته نمی‌شود. جزئیات تنظیم و چرخهٔ کامل این نوع در [راهنمای افزودن نوع فیلد](Adding-Field-Type.fa.md) آمده است.

نمونهٔ تنظیم فیلد چندانتخابی:

```json
{
  "type": "standard.select",
  "name": "topics",
  "label": "موضوع‌ها",
  "configVersion": 1,
  "config": {
    "required": false,
    "multiple": true,
    "options": [
      { "value": "product", "label": "محصول" },
      { "value": "support", "label": "پشتیبانی" }
    ]
  }
}
```

نمونهٔ دادهٔ متناظر در Submission:

```json
{
  "data": {
    "topics": ["product", "support"]
  }
}
```

نمونهٔ قطعه‌ای از Schema شامل تعریف فیلدها (برای سند کامل، بخش Schema در [مستند
قرارداد](frontend-docs/FormSchema.md) را ببینید):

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

بدنهٔ معتبر برای این فیلدها:

```json
{
  "data": {
    "fullName": "Ada Lovelace",
    "age": 36
  }
}
```

نمونهٔ نامعتبر؛ نام کوتاه است، سن از حداقل کمتر است و عدد صحیح نیست:

```json
{
  "data": {
    "fullName": "A",
    "age": 17.5
  }
}
```

## پاسخ خطا

خطاهای اعتبارسنجی با `400 Bad Request` و Problem Details بازگردانده می‌شوند. هر عضو آرایهٔ `errors`
دارای `code` پایدار، مسیر JSON در `path` و متن قابل نمایش در `message` است:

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

کدهای فعلی:

| کد | معنی |
|---|---|
| `Submissions.InvalidData` | JSON داده نامعتبر، خالی یا بزرگ‌تر از حد مجاز است. |
| `submission.data.object.required` | مقدار `data` باید object باشد. |
| `submission.data.property.duplicate` | یک property در JSON تکرار شده است. |
| `submission.data.property.unknown` | نام فیلد در نسخهٔ فرم تعریف نشده است. |
| `submission.field.required` | مقدار یک فیلد اجباری ارسال نشده یا `null` است. |
| `submission.field.type.invalid` | نوع JSON مقدار با نوع فیلد سازگار نیست. |
| `submission.field.value.too_short` / `submission.field.value.too_long` | طول متن خارج از محدوده است. |
| `submission.field.value.out_of_range` | عدد خارج از حداقل یا حداکثر است. |
| `submission.field.integer.required` | فیلد فقط عدد صحیح می‌پذیرد. |
| `submission.field.value.not_allowed` | مقدار انتخابی در گزینه‌های همین نسخهٔ فرم نیست. |
| `submission.field.value.duplicate` | یک گزینه در مقدار چندانتخابی تکرار شده است. |

`code` و `path` را برای منطق رابط کاربری و اتصال خطا به کنترل فیلد استفاده کنید؛ `message` فعلی
انگلیسی است و هنوز از Resource محلی‌سازی نمی‌شود. کلاینت نباید فقط به متن `message` برای تشخیص نوع
خطا متکی باشد.

## مسیر اجرای کد، مرحله‌به‌مرحله

برای دنبال‌کردن درخواست، از Endpoint شروع کنید و به‌ترتیب تا Repository جلو بروید:

1. `src/Presentation/FormPlatform.Api/Program.cs` سرویس‌های Application و Infrastructure را ثبت می‌کند
   و با `MapRuntimeEndpoints()` مسیرهای Runtime را فعال می‌کند. `UseTenantResolution()` نیز Tenant
   درخواست را قبل از رسیدن به Endpoint در Context قرار می‌دهد.
2. `src/Presentation/FormPlatform.Api/TenantResolutionMiddleware.cs` Resolver را فراخوانی می‌کند و نتیجه
   را در `ScopedTenantContext` می‌گذارد. در Development، Resolver هدر `X-Tenant-Id` را می‌خواند.
   `src/Presentation/FormPlatform.Api/TenantEndpointExtensions.cs` برای گروه `/api/v1/runtime` فیلتر
   می‌گذارد تا درخواست بدون Tenant معتبر با 400 متوقف شود.
3. `src/Presentation/FormPlatform.Api/Endpoints/RuntimeEndpoints.cs` مسیرهای Runtime را ثبت می‌کند.
   `GetPublishedFormAsync` نسخه را از `IFormsService` می‌گیرد، Draft را 404 می‌کند و Schema را
   برای فرانت به JSON تبدیل می‌کند. `CreateSubmissionAsync` مقدار `data` را از Body می‌گیرد و JSON
   خام آن را به `ISubmissionManager.CreateAsync` می‌دهد؛ نبودن `data` همین‌جا 400 می‌شود.
4. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionManager.cs` هماهنگ‌کنندهٔ
   Use Case است. Tenant و فرم/نسخه را بررسی می‌کند، Published بودن نسخه را می‌سنجد و Schema را
   با `IFormSchemaValidator.ValidateForPublish` دوباره اعتبارسنجی می‌کند. سپس Validator داده را
   اجرا می‌کند. تنها در صورت نبود خطا `Submission.Create` و ذخیره را انجام می‌دهد.
5. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionDataValidator.cs` JSON را
   parse می‌کند، object بودن `data` را می‌سنجد، propertyهای تکراری و ناشناخته را پیدا می‌کند و
   برای هر فیلد `ValidateValue` را روی تعریف نوع مربوطه صدا می‌زند.
6. `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypes.cs` قرارداد
   `IFieldTypeDefinition`، Registry و نوع‌های متن و عدد را دارد. تعریف Dropdown در فایل مستقل
   `DropdownFieldTypeDefinition.cs` است. هر پیاده‌سازی نوع JSON و تنظیمات خودش را بررسی می‌کند؛
   `FormsApplicationRegistration.cs` همهٔ نوع‌ها را در DI ثبت می‌کند.
7. `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Submission.cs` شناسه‌های Tenant، فرم و
   نسخه و JSON را نگه می‌دارد و invariantهای پایه مثل شناسه‌های معتبر و JSON بودن داده را می‌سنجد.
   تطبیق داده با تعریف فیلدها در Application است، نه در این Entity.
8. `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/EfSubmissionRepository.cs` داده را
   به DbContext اضافه و ذخیره می‌کند. `SubmissionConfiguration.cs` جدول و FKهای مرکب Tenant/Form/
   Version را تنظیم می‌کند؛ `FormDbContext.cs` نیز Query Filter مربوط به Tenant را اعمال می‌کند.
9. نتیجه به `RuntimeEndpoints` برمی‌گردد. موفقیت با `201 Created` پاسخ داده می‌شود؛ خطا را
   `src/Presentation/FormPlatform.Api/ApiResultMapper.cs` به HTTP status و Problem Details، از جمله
   آرایهٔ `errors`، تبدیل می‌کند.

## فایل‌های مرجع و نقش هرکدام

| فایل | چه چیزی را در آن پیدا می‌کنید؟ |
|---|---|
| `src/Presentation/FormPlatform.Api/Program.cs` | ترکیب سرویس‌ها و ترتیب Middlewareها؛ محل ثبت CORS و مسیرهای Runtime. |
| `src/Presentation/FormPlatform.Api/TenantResolutionMiddleware.cs` | تبدیل نتیجهٔ Resolver به Tenant جاری درخواست. |
| `src/Presentation/FormPlatform.Api/ScopedTenantContext.cs` | نگهداری Tenant و وضعیت resolve شدن آن در طول درخواست. |
| `src/Presentation/FormPlatform.Api/TenantEndpointExtensions.cs` | فیلتر مشترک Endpointهای Tenantدار و پاسخ 400 برای Tenant حل‌نشده. |
| `src/Presentation/FormPlatform.Api/Endpoints/RuntimeEndpoints.cs` | مسیرهای دریافت Schema منتشرشده، ثبت Submission و خواندن Submission؛ اینجا ورودی HTTP به Use Case می‌رسد. |
| `src/Presentation/FormPlatform.Api/ApiResultMapper.cs` | تبدیل Result لایهٔ Application به status code و قالب Problem Details. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/ISubmissionManager.cs` | قرارداد Use Caseهای ساخت، دریافت تکی و فهرست Submission. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionManager.cs` | ترتیب اجرای کنترل Tenant، نسخهٔ منتشرشده، Schema، داده، ساخت Entity و ذخیره. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/FormsService.cs` | اعتبارسنجی Draft هنگام ساخت/ویرایش نسخه و اعتبارسنجی سخت‌گیرانه‌تر هنگام Publish؛ SubmissionManager نیز Schema منتشرشده را پیش از هر ثبت دوباره بررسی می‌کند. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/IFormsService.cs` | قرارداد عملیات فرم و نسخه که Endpoint Runtime برای خواندن نسخه استفاده می‌کند. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/SubmissionDataValidator.cs` | اعتبار JSON داده، وجود فیلد، property ناشناخته/تکراری و تولید مسیر خطا مانند `data.age`. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/FormSchemaValidator.cs` | اعتبار ساختار Schema، یکتایی ID و name، وجود نوع ثبت‌شده و اعتبار config فیلد. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/SchemaValidation.cs` | مدل نتیجهٔ اعتبارسنجی و Serializer نسخهٔ ۲ برای parse و serialize کردن Schema. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Schema/LegacySchemaMigrator.cs` | تبدیل موقت Schema قدیمی به مدل قابل اعتبارسنجی؛ دادهٔ ذخیره‌شده را بازنویسی نمی‌کند. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Schema/FormSchema.cs` | مدل درختی Schema: `pages → sections → fields` و تعریف فیلد. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypes.cs` | Registry نوع‌ها و قوانین مقدار نوع‌های متن و عدد. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/DropdownFieldTypeDefinition.cs` | تنظیمات گزینه‌ها و اعتبارسنجی مقدار تک‌انتخابی/چندانتخابی. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/Fields/FieldTypeCatalog.cs` | تبدیل تعریف‌های ثبت‌شده به دادهٔ قابل‌نمایش در `GET /api/v1/field-types`؛ فرانت برای شناخت نوع‌ها و تنظیماتشان از آن استفاده می‌کند. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/FormsApplicationRegistration.cs` | ثبت Validatorها، Registry، نوع‌های داخلی و سرویس‌ها در DI. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Contracts/FormsDtos.cs` | قرارداد HTTP برای `CreateSubmissionRequest`، `SubmissionResponse` و `RuntimeFormResponse`. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Contracts/Errors/SubmissionErrorCodes.cs` | رشته‌های ثابت Error Code که برای کلاینت پایدار می‌مانند. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Domain/Submission.cs` | Entity پاسخ ثبت‌شده و اعتبارسنجی invariantهای پایهٔ آن. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Application/ISubmissionRepository.cs` | قرارداد ذخیره، دریافت با Tenant و فهرست بر اساس فرم. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/EfSubmissionRepository.cs` | پیاده‌سازی دسترسی EF Core برای Submission. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/SubmissionConfiguration.cs` | نگاشت جدول، index و رابطه‌های FK مرکب. |
| `src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormDbContext.cs` | DbSetها، ثبت EF Configurationها و Query Filterهای Tenant. |
| `tests/FormPlatform.Api.IntegrationTests/ApiTests.cs` | نمونهٔ یکپارچهٔ ساخت فرم، انتشار، دریافت Schema، ارسال مقدار معتبر/نامعتبر و بررسی Tenant. |

برای شناخت خود Endpoint و شکل بدنه‌ها، فایل `src/Presentation/FormPlatform.Api/FormPlatform.Api.http` را هم
کنار این سند باز کنید.

## دنبال‌کردن یک خطای نمونه در کد

فرض کنید `age` باید عدد صحیح بین ۱۸ تا ۱۲۰ باشد و کلاینت `17.5` بفرستد:

1. `SubmissionManager.CreateAsync` پس از تأیید Published بودن نسخه، `SubmissionDataValidator.Validate`
   را اجرا می‌کند.
2. Validator فیلد `age` را در Schema پیدا می‌کند و Registry، `NumberFieldTypeDefinition.ValidateValue`
   را برمی‌گرداند.
3. پیاده‌سازی عدد دو خطا می‌سازد: مقدار از `min` کمتر است و قاعدهٔ `integerOnly` نقض شده است.
4. خطاها با مسیر `data.age` داخل `Result` قرار می‌گیرند؛ `Submission.Create` و ذخیره‌سازی اجرا
   نمی‌شوند.
5. `ApiResultMapper` نتیجه را به HTTP 400 و Problem Details تبدیل می‌کند. فرانت از `code` و `path`
   برای نمایش خطا کنار کنترل سن استفاده می‌کند.

## فایل‌های تنظیم CORS برای اتصال مرورگر

| فایل | نقش |
|---|---|
| `src/Presentation/FormPlatform.Api/appsettings.json` | مقدار پیش‌فرض `Cors:AllowedOrigins` را روی `*` می‌گذارد؛ آرایهٔ خالی هم همهٔ Originها را مجاز می‌کند. برای محدودسازی، فهرست Originهای دقیق را قرار دهید. |
| `src/Presentation/FormPlatform.Api/Common/ApiCorsSettings.cs` | مدل strongly typed تنظیمات CORS است. |
| `src/Presentation/FormPlatform.Api/Extensions/CorsRegistration.cs` | آرایهٔ خالی یا `*` را به `AllowAnyOrigin` و فهرست Originهای دقیق را به `WithOrigins` تبدیل می‌کند. |
| `src/Presentation/FormPlatform.Api/Program.cs` | سیاست را ثبت می‌کند و `UseCors()` را پیش از Middleware احراز هویت و Tenant اجرا می‌کند تا preflight پاسخ بگیرد. |

این اعتبارسنجی مقدارها را با قرارداد نسخهٔ منتشرشده می‌سنجد؛ قواعد تجاری پیچیده، اعتبارسنجی سمت
مرورگر، شرط‌های وابسته بین فیلدها، فایل، تاریخ و نوع‌های سفارشی هنوز پیاده‌سازی نشده‌اند.
