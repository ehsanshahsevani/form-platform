# مراحل اضافه‌کردن یک نوع جدید به فیلدها

این راهنما مسیر کامل اضافه‌کردن یک نوع فیلد در FormPlatform را توضیح می‌دهد: از قرارداد Schema و تنظیمات ادمین تا دریافت در Runtime، اعتبارسنجی مقدار Submission، ثبت در DI و نگهداری داده. نمونهٔ عملی این سند، Dropdown داخلی `standard.select` است.

## ۱. ابتدا مرزهای فعلی سیستم را بشناسید

فیلدها به‌صورت رکوردهای مستقل در دیتابیس ذخیره نمی‌شوند. تعریف فرم، صفحه‌ها، سکشن‌ها، فیلدها و تنظیماتشان داخل JSON ستون `FormVersion.Schema` نگهداری می‌شود. مقدارهایی که کاربر پر می‌کند جداگانه در Submission ذخیره می‌شوند.

تعریف هر فیلد این اطلاعات را دارد:

| ویژگی | کاربرد |
|---|---|
| `id` | شناسهٔ این فیلد در Schema |
| `type` | کد پایدار نوع فیلد، مثل `standard.select` |
| `name` | نامی که به‌عنوان کلید در `data`ی Submission می‌آید |
| `label` | عنوان نمایشی فیلد برای فرانت |
| `configVersion` | نسخهٔ قرارداد تنظیمات این نوع |
| `config` | تنظیمات نمونهٔ فیلد؛ مثلاً گزینه‌ها و الزامی بودن |

برای نوع جدید، معمولاً به Entity یا جدول جدید و Migration نیاز نیست. نوع باید در رجیستری برنامه شناخته شود و Schema نسخهٔ فرم تنظیمات همان نمونه را نگه می‌دارد.

## ۲. قرارداد نوع Dropdown

کد نوع انتخابی `standard.select` است. مقدار هر گزینه یک رشتهٔ پایدار است و عنوان آن جداگانه برای نمایش نگهداری می‌شود. `multiple` و `required` برای هر فیلد مستقل تنظیم می‌شوند.

```json
{
  "id": "field-gender",
  "type": "standard.select",
  "name": "gender",
  "label": "جنسیت",
  "configVersion": 1,
  "config": {
    "required": true,
    "multiple": false,
    "options": [
      { "value": "female", "label": "زن" },
      { "value": "male", "label": "مرد" },
      { "value": "other", "label": "سایر" }
    ]
  }
}
```

`label` ممکن است در نسخهٔ بعدی فرم تغییر کند؛ `value` شناسهٔ قراردادی گزینه است که در Submission ذخیره می‌شود. مقدارهای گزینه در یک فیلد باید یکتا و غیرخالی باشند. ترتیب گزینه‌ها همان ترتیب تعریف‌شده توسط ادمین است.

اگر `multiple` برابر `false` باشد، پاسخ یک رشته است. اگر `true` باشد، پاسخ آرایه‌ای از رشته‌ها است. برای Dropdown اختیاری، نبودن مقدار یا `null` پذیرفته می‌شود؛ مقدار خالی در تک‌انتخابی و آرایهٔ خالی در چندانتخابی معادل انتخاب‌نکردن هستند. اگر فیلد الزامی باشد، این حالت‌ها رد می‌شوند. گزینهٔ ارسالی باید در همان نسخهٔ فرم وجود داشته باشد.

## ۳. تنظیم ادمین و API موجود

ادمین از `GET /api/v1/field-types` فهرست نوع‌های ثبت‌شده، نوع داده، نسخهٔ تنظیمات، propertyهای پشتیبانی‌شده و تنظیم پیش‌فرض را می‌گیرد. در اطلاعات `standard.select`، property `options` به‌شکل آرایه‌ای از `{ value, label }` تعریف شده است. تنظیم پیش‌فرض برای شروع ویرایش `required: false`، `multiple: false` و `options: []` است؛ این تنظیم خالی برای ذخیره یا انتشار یک فیلد کافی نیست.

در حال حاضر Endpoint جداگانه‌ای برای افزودن یک فیلد به‌تنهایی وجود ندارد. ادمین Schema کامل نسخهٔ Draft را با `PUT /api/v1/forms/{formId}/versions/{versionId}` می‌فرستد. برای ذخیرهٔ موفق Dropdown باید دست‌کم یک گزینه داشته باشد. این مسیر در [فایل درخواست‌های دستی API](../src/Presentation/FormPlatform.Api/FormPlatform.Api.http) نمونهٔ پایه دارد.

قطعهٔ زیر بخش `fields`ی است که باید داخل درخت `pages → sections → fields` Schema قرار بگیرد:

```json
{
  "id": "field-topics",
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

## ۴. مسیر داده از Draft تا Submission

۱. ادمین Schema نسخهٔ Draft را با نوع و تنظیمات فیلد ذخیره می‌کند. سرویس فرم، ساختار Schema و تنظیمات نوع‌ها را اعتبارسنجی می‌کند.

۲. هنگام Publish، Schema دوباره بررسی می‌شود. نسخهٔ منتشرشده حاوی همان گزینه‌ها، مقدارهای `value`، عنوان‌های `label` و تنظیمات تک/چندانتخابی است.

۳. فرانت `GET /api/v1/runtime/forms/{formId}/versions/{versionId}` را می‌خواند و از `type`، `config.multiple` و `config.options` برای ساخت کنترل مناسب استفاده می‌کند. برای نمایش، `label` را نشان می‌دهد و مقدار `value` را نگه می‌دارد.

۴. فرانت مقدار انتخاب‌شده را با `name` فیلد در `data` درخواست Submission می‌فرستد. سرور مقدار را مستقل از اعتبارسنجی مرورگر دوباره بررسی می‌کند.

۵. فقط پس از موفقیت اعتبارسنجی، Submission ساخته و ذخیره می‌شود. دادهٔ ذخیره‌شده مقدارهای انتخاب‌شده را دارد؛ عنوان نمایشی گزینه به‌عنوان مقدار پاسخ ذخیره نمی‌شود.

نمونهٔ ثبت مقدار تک‌انتخابی:

```json
{
  "data": {
    "gender": "female"
  }
}
```

نمونهٔ ثبت چندانتخابی:

```json
{
  "data": {
    "topics": ["product", "support"]
  }
}
```

## ۵. محل مسئولیت‌ها در سورس

| مرحله | محل | مسئولیت |
|---|---|---|
| تعریف قرارداد عمومی فیلد | `Domain/Schema/FormSchema.cs` | مدل مشترک فیلد و نگهداری تنظیمات JSON؛ برای Dropdown مدل جدا اضافه نمی‌شود. |
| پیاده‌سازی نوع جدید | `Application/Fields/DropdownFieldTypeDefinition.cs` | کد نوع، نسخه و نوع داده، تنظیمات مجاز، مقدار پیش‌فرض و قواعد اعتبارسنجی. |
| معرفی نوع به سیستم | `Application/FormsApplicationRegistration.cs` | ثبت `DropdownFieldTypeDefinition` به‌عنوان `IFieldTypeDefinition` تا Registry آن را پیدا کند. |
| ساخت کاتالوگ فرانت | `Application/Fields/FieldTypeRegistry.cs` و `FieldTypeCatalog.cs` | Registry نوع‌های ثبت‌شده را نگه می‌دارد و Catalog آن‌ها را از `GET /api/v1/field-types` ارائه می‌کند. برای نوع جدید Endpoint جدا لازم نیست. |
| اعتبارسنجی تنظیم Schema | `Application/Schema/FormSchemaValidator.cs` | نوع و `configVersion` را از Registry پیدا می‌کند و `ValidateConfiguration` را اجرا می‌کند؛ شرط اختصاصی Dropdown به Validator عمومی اضافه نمی‌شود. |
| اعتبارسنجی دادهٔ Submission | `Application/SubmissionDataValidator.cs` | هر فیلد را پیدا می‌کند و `ValidateValue` همان تعریف ثبت‌شده را صدا می‌زند. |
| ثبت مقدار | `Application/SubmissionManager.cs`, `Domain/Submission.cs`, `Infrastructure/EfSubmissionRepository.cs` | پس از معتبر بودن Tenant، نسخه، Schema و داده، JSON مقدارها به‌عنوان Submission ذخیره می‌شود؛ نگاشت EF موجود استفاده می‌شود. |
| قرارداد خطا | `Contracts/Errors/FieldErrorCodes.cs`, `SubmissionErrorCodes.cs` | کدهای خطای تنظیم Dropdown و مقدار نامجاز/تکراری را به‌صورت ثابت و IntelliSenseپذیر تعریف می‌کنند. |

نام‌های بالا نسبت به ریشهٔ `src/Modules/Forms/FormPlatform.Modules.Forms.*` هستند، مگر مسیر کامل در جدول آمده باشد.

## ۶. قواعد اعتبارسنجی تنظیمات Dropdown

`ValidateConfiguration` این موارد را بررسی می‌کند:

- تنظیمات باید یک JSON object باشد و فقط `required`، `multiple` و `options` را بپذیرد.
- `required` و `multiple` اگر ارسال شوند باید boolean باشند.
- `options` باید آرایه و دارای حداقل یک عضو باشد.
- هر عضو باید فقط دو property به نام‌های `value` و `label` داشته باشد و هر دو باید رشتهٔ غیرخالی باشند.
- مقدارهای گزینه باید یکتا باشند؛ مقایسهٔ `value`ها حساس به بزرگی/کوچکی حروف است.
- propertyهای تکراری و ناشناخته نیز با خطا گزارش می‌شوند.

این قواعد روی Draft هم اعمال می‌شوند؛ در نتیجه ادمین می‌تواند ابتدا Schema خالی بسازد، اما برای ذخیرهٔ نسخه‌ای که Dropdown دارد باید همان درخواست شامل گزینه‌های معتبر باشد.

## ۷. قواعد اعتبارسنجی Submission

`ValidateValue` با تنظیم همان فیلد و نسخه کار می‌کند:

- در تک‌انتخابی، مقدار باید رشته باشد و با یکی از `options[].value`ها برابر باشد.
- در چندانتخابی، مقدار باید آرایه‌ای از رشته‌ها باشد؛ هر مقدار باید موجود در گزینه‌ها باشد و در آرایه تکرار نشود.
- مقدار حذف‌شده یا `null` برای فیلد اختیاری پذیرفته و برای الزامی رد می‌شود.
- رشتهٔ خالی در تک‌انتخابی اختیاری معادل انتخاب‌نکردن است. رشتهٔ خالی در چندانتخابی یا مقدار خارج از گزینه‌ها پذیرفته نمی‌شود.
- `label` برای رندر است؛ سرور مقدار معتبر را با `value` می‌سنجد.

خطاها از همان مسیر استاندارد `ErrorDetail` برمی‌گردند. کلاینت باید بر کد و مسیر فیلد تکیه کند، نه متن پیام.

## ۸. کدهای خطای Dropdown

| ثابت | کد پایدار | کاربرد |
|---|---|---|
| `FieldErrorCodes.ConfigOptionValueDuplicate` | `field.config.option.value.duplicate` | دو گزینه در تنظیم یک فیلد `value` یکسان دارند. |
| `SubmissionErrorCodes.FieldTypeInvalid` | `submission.field.type.invalid` | شکل JSON مقدار با تک‌انتخابی/چندانتخابی سازگار نیست. |
| `SubmissionErrorCodes.FieldValueNotAllowed` | `submission.field.value.not_allowed` | مقدار ارسال‌شده در گزینه‌های نسخهٔ منتشرشده نیست. |
| `SubmissionErrorCodes.FieldValueDuplicate` | `submission.field.value.duplicate` | یک گزینه در آرایهٔ چندانتخابی بیش از یک بار آمده است. |
| `SubmissionErrorCodes.FieldRequired` | `submission.field.required` | مقدار الزامی ارسال نشده یا انتخابی نشده است. |

خطاهای عمومی پیکربندی مانند نوع نادرست property، property ناشناخته و تنظیم غیر object از کدهای موجود `FieldErrorCodes` استفاده می‌کنند.

## ۹. مراحل افزودن نوع دیگری در آینده

برای هر نوع جدید، همین ترتیب را دنبال کنید:

۱. مشخص کنید مقدار نهایی که کلاینت می‌فرستد چه نوع JSONی است و کد نوع پایدار چیست.

۲. قرارداد تنظیمات آن نوع و `ConfigVersion` را تعریف کنید. تنظیمات باید فقط دادهٔ قابل‌سریال‌سازی باشند؛ هیچ کد یا expression اجرایی در Schema قرار نگیرد.

۳. یک فایل مستقل برای `IFieldTypeDefinition` بسازید. در آن `ConfigurationProperties`، `DefaultConfiguration`، `ValidateConfiguration` و `ValidateValue` را کامل کنید.

۴. برای خطاهای جدید، ثابت‌های معنادار اضافه کنید؛ رشتهٔ کد خطا را در چند محل پراکنده نکنید.

۵. پیاده‌سازی نوع را در `FormsApplicationRegistration` ثبت کنید. Registry و Catalog موجود آن را خودکار برای Validator و API کاتالوگ قابل‌دسترسی می‌کنند.

۶. جریان کامل را بررسی کنید: اعتبارسنجی Draft، انتشار، پاسخ Runtime، مقدار معتبر و نامعتبر Submission، و ذخیرهٔ JSON معتبر. برای هر رفتار، آزمون واحد یا یکپارچهٔ متناسب در پروژهٔ آزمون موجود اضافه کنید.

۷. قرارداد را در مستندات Schema و Submission و در صورت نیاز `FormPlatform.Api.http` به‌روز کنید. اگر نوع داده همچنان داخل Schema JSON بماند، Migration دیتابیس لازم نیست.

## ۱۰. چک‌لیست بازبینی

- آیا نوع در یک فایل مستقل قرار دارد و در DI ثبت شده است؟
- آیا مقدار پیش‌فرض و فهرست propertyهای قابل‌تنظیم با هم سازگارند؟
- آیا پیکربندی نامعتبر در Draft و Publish رد می‌شود؟
- آیا Submission با دادهٔ سمت سرور کنترل می‌شود، حتی اگر مرورگر اعتبارسنجی داشته باشد؟
- آیا کدهای خطا ثابت‌اند و به مسیر درست فیلد اشاره می‌کنند؟
- آیا Catalog و Runtime اطلاعات کافی برای رندر فرانت می‌دهند؟
- آیا مستندات فارسی و انگلیسی و نمونهٔ درخواست‌ها به‌روز شده‌اند؟
- آیا تغییر واقعاً نیازی به جدول یا Migration دارد؟ برای نوع‌هایی که فقط config و مقدار JSON دارند، پاسخ معمولاً خیر است.

## مستندات مرتبط

- [قرارداد Schema](frontend-docs/FormSchema.md)
- [اعتبارسنجی Submission به فارسی](Submission-Validation.fa.md) و [به انگلیسی](Submission-Validation.en.md)
- [راهنمای سبک کدنویسی فارسی](Code-Style-Guide.fa.md)
