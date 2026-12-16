# راهنمای اتصال فرانت‌اند

برای جزییات کامل فرم‌ساز، نسخه‌ها، Schema، Field Typeها و مسیرهای Runtime، [راهنمای اختصاصی Form Builder](Form-Builder-Frontend-Guide.fa.md) را ببینید.

این راهنما فقط جریان‌هایی را توصیف می‌کند که Route واقعی دارند. موارد ناقص در انتها مشخص شده‌اند.

## ورود و انتخاب Tenant

1. با `POST /api/v1/identity/login/password` شمارهٔ موبایل و رمز را بفرستید، یا ابتدا OTP درخواست و سپس تأیید کنید.
2. `selectionTicket` را از پاسخ Login نگه دارید؛ این بلیت کوتاه‌عمر است.
3. با `POST /api/v1/tenant-access/available` بلیت را در Body بفرستید تا Tenantهای قابل انتخاب دریافت شوند.
4. با `POST /api/v1/tenant-access/select` بلیت و `tenantId` انتخاب‌شده را ارسال کنید.
5. `accessToken` را در حافظهٔ مناسب برنامه نگه دارید و درخواست‌های Tenant را با Bearer بفرستید. از `refreshToken` فقط با `/api/v1/identity/refresh` استفاده کنید؛ پس از Refresh مقدار چرخیده‌شده را جایگزین کنید.
6. برای خروج، `/logout` را صدا بزنید و توکن‌های سمت کلاینت را پاک کنید.

پاسخ `/tenant-access/available` علاوه بر عضویت‌های فعال، دعوت‌های در انتظار را با `status: Invited` نمایش می‌دهد. برای پذیرش دعوت، همان Selection Ticket و `tenantId` را به `POST /api/v1/tenant-access/accept-invitation` بفرستید؛ پاسخ، توکن Tenant-scoped است.

OTP فعلاً فرستندهٔ Development دارد. تحویل SMS در Production وابستگی خارجی است و پیکربندی نشده است.

برای بازیابی رمز، `POST /api/v1/identity/password-recovery/otp/request` را با `phoneNumber` فراخوانی کنید؛ سپس `challengeId`، شماره، `code` و `newPassword` را به `POST /api/v1/identity/password-recovery` بفرستید. پس از بازیابی موفق، نشست‌های قبلی کاربر باطل می‌شوند و باید دوباره وارد شود.

## ساخت Form و انتشار

این مسیر برای پنل مدیریت Tenant است:

1. `POST /api/v1/forms` برای ایجاد Form.
2. `POST /api/v1/forms/{formId}/versions` برای ساخت نسخه با `accessMode` و Schema.
3. در صورت نیاز `PUT /api/v1/forms/{formId}/versions/{versionId}` برای اصلاح Draft.
4. `POST /api/v1/forms/{formId}/versions/{versionId}/publish` برای اعتبارسنجی و انتشار.
5. انتشار Form را Active می‌کند؛ نسخهٔ منتشرشده immutable است.

Schema باید مطابق نسخهٔ فعلی قرارداد Form Schema باشد. نوع فیلدها را با `GET /api/v1/field-types` بخوانید و از `config` اعلام‌شده برای همان نوع استفاده کنید.

## فرم پایهٔ پلتفرم و شخصی‌سازی Tenant

مدیر پلتفرم با توکن مدیریت دارای نقش `PlatformAdmin` می‌تواند فرم پایه بسازد و نسخهٔ آن را منتشر کند:

1. `POST /api/v1/platform/forms` با `code`, `name`, `namespace` و `locationKey` فرم پایه را می‌سازد.
2. `POST /api/v1/platform/forms/{formId}/versions` یک Draft می‌سازد؛ در صورت ارسال `schema` همان Schema برای Draft ذخیره می‌شود.
3. در صورت نیاز، `PUT /api/v1/platform/forms/{formId}/versions/{versionId}` برای ویرایش Draft استفاده می‌شود.
4. `POST /api/v1/platform/forms/{formId}/versions/{versionId}/publish` نسخه را منتشر می‌کند.

فرم پایه TenantId ندارد و فقط نسخه‌های منتشرشدهٔ فعال به Runtime داده می‌شوند. Tenant Admin می‌تواند فرم‌های پایهٔ قابل استفاده را با `GET /api/v1/forms/available` ببیند و با `POST /api/v1/forms/platform/{platformFormId}/customization` یک کپی مستقل برای Tenant خود بسازد. این کپی با نسخهٔ پایهٔ منتشرشده شروع می‌شود و از چرخهٔ Draft/Published معمول فرم‌های Tenant استفاده می‌کند. تا وقتی نسخهٔ سفارشی منتشر نشده، Runtime نسخهٔ پایه را برمی‌گرداند؛ پس از انتشار سفارشی‌سازی، Runtime همان نسخهٔ Tenant را می‌دهد.

در پاسخ فرم پایه `tenantId` برابر `null` است. `namespace` و `locationKey` شناسهٔ جایگاه‌اند و عنوان فرم جداگانه در `name` قرار می‌گیرد. این دو مقدار در ذخیره‌سازی به حروف کوچک تبدیل می‌شوند.

## دریافت فرم و پاسخ‌دهی با توکن Runtime

هر دو روش دریافت زیر به Bearer token معتبر پاسخ‌دهنده نیاز دارند. نقش مدیریتی یا عضویت نقش‌دار پاسخ‌دهنده لازم نیست؛ اعتبار توکن، Tenant/Integration آن و Scope درخواست بررسی می‌شوند.

- با `GET /api/v1/runtime/forms/{formId}` فرم مؤثر را با شناسهٔ فرم بگیرید.
- با `GET /api/v1/runtime/forms/resolve?namespace=labrator&locationKey=service-123` فرم را با کلید جایگاه بگیرید.

هر دو مسیر به Scope `form.runtime.access` نیاز دارند. پاسخ شامل `formId` و `versionId` نسخهٔ مؤثر است. برای ثبت پاسخ همان مقادیر را در مسیر نسخه‌دار بفرستید:

`POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions`

Scope `submission.create` لازم است و Body فقط دادهٔ فرم را دارد:

```json
{
  "data": {
    "name": "Ada"
  }
}
```

Tenant پاسخ‌دهنده از توکن معتبر سمت سرور تعیین می‌شود. فرانت‌اند TenantId نمی‌فرستد. فرم پایهٔ مشترک به معنی پاسخ ناشناس نیست؛ مسیرهای قدیمی `/api/v1/public/runtime` برای فرم‌های Public موجود جدا باقی می‌مانند.

## مدیریت Integration در پنل

1. `POST /api/v1/integrations` را با `name`, `clientIdentifier`, `permissions` و `audiences` ارسال کنید.
2. Secret اولیه فقط در همان پاسخ ایجاد می‌شود؛ آن را امن به مدیر نشان دهید و در مرورگر یا Log ذخیره نکنید.
3. `GET /api/v1/integrations` و `GET /{integrationId}` برای فهرست و جزئیات هستند؛ مسیر نسبی زیر `/api/v1/integrations` است.
4. برای تغییر دسترسی‌ها، `PUT /{integrationId}/permissions` را با فهرست کامل Permissionهای مجاز بفرستید. این عملیات کل فهرست قبلی را جایگزین می‌کند.
5. Credential metadata را از `GET /{integrationId}/credentials` بخوانید. برای Rotation به `POST /{integrationId}/credentials/{credentialId}/rotate` درخواست بزنید؛ Credential قبلی همان لحظه باطل می‌شود و Secret جدید فقط همان بار برمی‌گردد. `DELETE` Credential را فوراً باطل می‌کند.
6. برای فعال‌سازی Token Exchange ابتدا Issuer، Audienceها و کلید RSA عمومی را تنظیم و سپس Flow را فعال کنید.

## پاسخ‌گویی Public

برای نسخه‌ای با `accessMode: Public`:

1. بدون توکن، `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` را صدا بزنید.
2. فیلدها را از Schema پاسخ رندر کنید.
3. مقدارها را در شیء `data` بگذارید و به مسیر `/submissions` متناظر POST کنید.
4. خطاهای `400` را به فیلدهای متناظر نمایش دهید. `404` یعنی نسخه Public و Active قابل دسترس نیست.

```json
{
  "data": {
    "name": "Ada"
  }
}
```

فرانت‌اند نباید `tenantId`, `integrationId`, `externalSubjectId` یا `issuer` را برای ثبت بفرستد. Public Submission ناشناس ذخیره می‌شود.

## پاسخ‌گویی با Integration

این مسیر برای وب‌سایت/اپلیکیشن متصل است:

1. Backend سامانهٔ متصل با Client Credential و Subject Token خود `POST /connect/token` را فراخوانی می‌کند.
2. Backend توکن کوتاه‌عمر FormPlatform را به کلاینت خود می‌دهد؛ Client Secret هرگز به مرورگر فرستاده نمی‌شود.
3. کلاینت با Bearer توکن، GET Runtime را با Scope `form.runtime.access` می‌زند.
4. هنگام ثبت، کلاینت داده را به POST Submission می‌فرستد؛ Scope `submission.create` لازم است.
5. Tenant، Integration و Subject از توکن اعتبارسنجی‌شده گرفته می‌شوند.

توکن Runtime با توکن مدیریت فرق دارد و نباید برای مدیریت Form یا خواندن Submissionهای مدیریتی استفاده شود. خواندن یک Submission نیازمند Tenant Admin فعال یا Scope `submission.read` است.

## خطاها و محدودیت‌های فعلی

- خطاهای API از نوع Problem Details هستند؛ در خطاهای Schema/Submission ممکن است آرایهٔ `errors` با `code` و `path` وجود داشته باشد.
- `401` یعنی ورود/توکن لازم است یا معتبر نیست؛ `403` یعنی دسترسی/Scope کافی نیست؛ `404` برای منبع ناموجود یا عمداً پنهان‌شده؛ `409` برای وضعیت ناسازگار.
- APIهای مدیریت Tenant/Membership اکنون وجود دارند و ۱۴ تست Unit این ماژول پاس شده‌اند؛ Endpointهای زنده و Persistence آن‌ها روی SQL Server هنوز تأیید نشده‌اند. دعوت فقط برای حساب فعالی که از قبل ساخته شده پشتیبانی می‌شود.
- Direct Trust از همان مسیرهای Runtime استفاده می‌کند. همراه Bearer token خارجی، `X-Integration-Id` و `X-Integration-Audience` را بفرستید؛ توکن باید با Issuer، کلید، audience و scope ثبت‌شده برای همان Integration معتبر باشد. مسیر Build شده، اما API واقعی و سناریوی End-to-End آن هنوز اجرا نشده‌اند.
- این Headerها فقط تنظیمی را که باید بررسی شود انتخاب می‌کنند و مجوز ایجاد نمی‌کنند. Backend امضا و claimهای توکن را اعتبارسنجی می‌کند و سپس Tenant فعال و Permission جاری را بررسی می‌کند.
- ۱۷۳ تست غیر SQL پاس شده‌اند و ۳ تست SQL Server به‌دلیل نبود اتصال تست Skip شده‌اند. Migrationهای چهار DbContext روی SQL Server واقعی هنوز اعمال و تأیید نشده‌اند و E2E دیتابیسی اجرا نشده است؛ این نسخه هنوز تأیید Production ندارد.
