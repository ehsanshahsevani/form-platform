# اتصال Labrator به FormPlatform

این راهنما فقط جریان اتصال پنل Labrator به FormPlatform را پوشش می‌دهد: ارسال مستقیم JWT، آماده‌سازی مدیر پلتفرم یا مدیر لابراتوار، و استفاده از APIهای فرم. ورود با رمز یا OTP، ثبت‌نام کاربر و صدور توکن FormPlatform بخشی از این جریان نیست.

## اصل اتصال

کاربر ابتدا در Labrator وارد پنل می‌شود. فرانت‌اند همان **Access Token لابراتوار** را بدون تبدیل یا تعویض، در درخواست‌های HTTPS به FormPlatform می‌فرستد. FormPlatform توکن را با تنظیمات Direct Trust همان Integration اعتبارسنجی می‌کند. توکن Labrator برای این APIها قابل‌استفاده نیست مگر اینکه Issuer، کلید امضا، Audience و Integration در FormPlatform از قبل تنظیم شده باشند.

FormPlatform الگوریتم‌های RSA شامل RS256/RS384/RS512 و HS256 را برای Direct Trust می‌پذیرد، مشروط به اینکه برای Trusted Issuer همان Integration مجاز شده باشند. در حالت HS256، secret فقط در تنظیمات امن سمت سرور FormPlatform قرار می‌گیرد و فرانت همچنان همان Bearer token را بدون تغییر ارسال می‌کند. اگر توکن `kid` ندارد، برای آن Issuer فقط یک کلید HS256 تنظیم شود.

هر درخواست مدیریتی یا Runtime در این اتصال این هدرها را دارد:

```http
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <audience مجاز ثبت‌شده برای Integration>
```

فرانت‌اند نباید JWT را در URL یا Body بگذارد. توکن را از پاسخ ورود معمول Labrator بگیرد و به‌عنوان Bearer بفرستد.

## پیش‌نیاز یک‌بارهٔ اتصال

مدیر پلتفرم FormPlatform باید Integration مربوط به Labrator را از قبل ایجاد و تنظیم کند:

- Integration فعال باشد و Tenant لابراتوار را مشخص کند.
- Direct Trust فعال باشد.
- Issuer، کلید RSA عمومی یا مرجع کلید HS256 Labrator و Audience مورد انتظار در Trusted Issuer ثبت شده باشند.
- Audience ارسالی در `X-Integration-Audience` در فهرست Audienceهای مجاز Integration باشد.
- Permissionهای لازم برای آماده‌سازی و APIهای مورد استفاده به Integration داده شده باشند.

این تنظیمات مدیریتی و کلید عمومی در فرانت‌اند قرار نمی‌گیرند. فرانت‌اند فقط Integration ID و Audience هماهنگ‌شده را به‌عنوان Header می‌فرستد.

توکن Labrator باید JWT امضاشده با کلید مورداعتماد باشد و `iss`, `aud`, `exp`, `sub`, `jti` و `client_id` معتبر داشته باشد. `kid` در صورت وجود باید با کلید ثبت‌شده تطبیق کند؛ اگر توکن HS256 فاقد `kid` است، برای آن Issuer دقیقاً یک کلید HS256 ثبت کنید. Claimهای هویتی موردنیاز این جریان:

| Claim | نیاز | کاربرد |
|---|---|---|
| `sub` | الزامی | شناسهٔ پایدار کاربر در Labrator؛ همراه `iss` هویت خارجی را یکتا می‌کند. |
| `phone_number` | الزامی | یافتن یا ساخت حساب داخلی FormPlatform. شماره باید معتبر و پایدار باشد. |
| `email` | اختیاری | ذخیرهٔ ایمیل حساب؛ نبود آن مانع آماده‌سازی نیست. |
| `lab_id` | برای مدیر Tenant الزامی | GUID ثابت لابراتوار که باید با Tenant ID تنظیم‌شده روی Integration یکسان باشد. |
| `scope` | متناسب با درخواست | scope درخواست؛ باید طبق تنظیم Direct Trust مجاز باشد. |

FormPlatform با `(iss, sub)` هویت Labrator را به PlatformUser محلی پیوند می‌دهد. توکن FormPlatform جدیدی برگردانده نمی‌شود و هیچ رمز یا کد یک‌بارمصرفی در FormPlatform ساخته یا درخواست نمی‌شود. اگر `email` نباشد، ممکن است برای حساب داخلی ایمیل رزروشدهٔ غیرقابل‌تماس ثبت شود؛ برای ارسال ایمیل به آن اتکا نکنید.

## آماده‌سازی کاربر مدیر

این مرحله را با JWT خود همان کاربر اجرا کنید. Endpointها Body نمی‌گیرند و تکرار درخواست برای همان هویت خارجی، همان حساب را پیدا می‌کند و نقش لازم را تضمین می‌کند.

### مدیر اصلی FormPlatform

برای کاربری که باید فرم‌های پایهٔ کل پلتفرم را مدیریت کند:

```http
POST /api/v1/provisioning/platform-admin
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

Permission لازم برای Integration: `identity.platform_admin.provision`.

پاسخ نمونه:

```json
{
  "platformUserId": "00000000-0000-0000-0000-000000000010",
  "tenantId": null,
  "provisioningType": "platform-admin"
}
```

### مدیر یک لابراتوار (Tenant Admin)

برای ادمین لابراتوار، `lab_id` توکن باید GUID ثابت لابراتوار باشد و با Tenant ID تنظیم‌شده روی Integration برابر باشد:

```http
POST /api/v1/provisioning/tenant-admin
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

Permission لازم برای Integration: `identity.tenant_admin.provision`.

پاسخ نمونه:

```json
{
  "platformUserId": "00000000-0000-0000-0000-000000000020",
  "tenantId": "00000000-0000-0000-0000-0000000000A1",
  "provisioningType": "tenant-admin"
}
```

اگر Tenant با همان GUID وجود نداشته باشد، ساخته می‌شود؛ سپس کاربر به‌عنوان `TenantAdmin` عضو آن می‌شود. استفادهٔ مجدد از همان GUID و همان هویت خارجی، Tenant و عضویت را دوباره ایجاد نمی‌کند. `lab_id` متفاوت از Tenant تنظیم‌شده روی Integration رد می‌شود.

پس از موفقیت آماده‌سازی، برای درخواست‌های بعدی همان Bearer token را ادامه دهید. APIهای مدیریت فرم، هویت خارجی را به PlatformUser محلی پیدا می‌کنند و نقش و Tenant را از داده‌های FormPlatform می‌خوانند. اگر کاربری غیرمدیر بخواهد فرم را پر کند، برای آماده‌سازی مدیر فراخوانی لازم نیست؛ او از جریان Runtime با توکن و مجوزهای Runtime استفاده می‌کند.

## Scope و Permission برای APIهای بعدی

Scopeهای داخل JWT کاربر و Permissionهای Integration دو کنترل جدا هستند؛ هر دو باید برای endpoint موردنظر مجاز باشند.

| کار | Scope در JWT کاربر | Permission در Integration |
|---|---|---|
| آماده‌سازی مدیر پلتفرم | `identity.platform_admin.provision` | `identity.platform_admin.provision` |
| آماده‌سازی مدیر Tenant | `identity.tenant_admin.provision` | `identity.tenant_admin.provision` |
| مدیریت فرم پایهٔ پلتفرم | `form.platform.manage` | `form.platform.manage` |
| مدیریت فرم Tenant | `form.tenant.manage` | `form.tenant.manage` |
| دریافت فرم برای پرکردن | `form.runtime.access` | `form.runtime.access` |
| ثبت پاسخ فرم | `submission.create` | `submission.create` |

Scopeهای کاربر باید توسط Labrator در claim استاندارد `scope` توکن قرار بگیرند؛ فهرست Permissionهای Integration را مدیر FormPlatform تنظیم می‌کند. اعطای Scope در توکن به‌تنهایی به Integration مجوز نمی‌دهد و برعکس.

## درخواست‌های فرم پس از آماده‌سازی

مدیر اصلی برای مدیریت فرم‌های پایه از `/api/v1/platform/forms` استفاده می‌کند. مدیر لابراتوار برای دیدن فرم‌های قابل‌استفاده و سفارشی‌سازی در محدودهٔ لابراتوار از `/api/v1/forms` استفاده می‌کند. پاسخ‌ها و تغییرات Tenant به همان Tenant متصل‌اند؛ فرم پایه در سطح Platform نگهداری می‌شود.

برای کلاینتی که فرم را نمایش می‌دهد، Runtime فرم را با `namespace` و `locationKey` دریافت می‌کند:

```http
GET /api/v1/runtime/forms/resolve?namespace=labrator&locationKey=sample-order
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
```

`namespace` و `locationKey` باید با فرم منتشرشده هماهنگ باشند. برای ثبت پاسخ، شناسه‌های `formId` و `versionId` را از پاسخ Runtime بگیرید و دادهٔ پاسخ را به مسیر زیر بفرستید:

```http
POST /api/v1/runtime/forms/{formId}/versions/{versionId}/submissions
Authorization: Bearer <Labrator access token>
X-Integration-Id: <FormPlatform Integration GUID>
X-Integration-Audience: <allowed audience>
Content-Type: application/json
```

```json
{
  "data": {
    "patientName": "نمونه"
  }
}
```

فرانت‌اند نباید `tenantId`, `integrationId`, `issuer` یا `externalSubjectId` را در Body پاسخ تنظیم کند. FormPlatform Tenant و هویت پاسخ‌دهنده را از Integration و توکن معتبر استخراج می‌کند. نقش مدیریتی برای ثبت پاسخ لازم نیست؛ scope و permission Runtime لازم‌اند.

## ترتیب پیشنهادی راه‌اندازی

1. مدیر FormPlatform، Integration و Direct Trust را طبق پیش‌نیازها پیکربندی می‌کند.
2. مدیر اصلی Labrator با توکن خودش `POST /api/v1/provisioning/platform-admin` را اجرا می‌کند.
3. مدیر هر لابراتوار با توکن خودش `POST /api/v1/provisioning/tenant-admin` را اجرا می‌کند.
4. مدیران درخواست‌های مدیریت فرم را با همان Bearer token می‌فرستند.
5. کاربران Labrator فرم منتشرشده را از Runtime می‌گیرند و پاسخ را با همان Bearer token ثبت می‌کنند.

خطاهای API بر اساس قرارداد مشترک FormPlatform با `application/problem+json` برمی‌گردند. پاسخ‌های موفق آماده‌سازی JSON بالا هستند؛ آماده‌سازی توکن جدیدی صادر نمی‌کند.
