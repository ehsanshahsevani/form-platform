# اتصال هویت خارجی و آماده‌سازی مدیران

این سند رفتار فعلی اتصال Labrator به FormPlatform را شرح می‌دهد. هدف این اتصال آن است که کاربران Labrator برای ورود به APIهای فرم، حساب و گذرواژهٔ جداگانه‌ای در FormPlatform نسازند. Labrator هویت کاربر را صادر می‌کند؛ FormPlatform اعتبار توکن را بر اساس تنظیم Integration می‌سنجد و برای عملیات مدیریتی، هویت خارجی را به حساب داخلی و مجوزهای محلی پیوند می‌دهد.

## سه نوع هویت

1. **کاربر مدیریتی داخلی FormPlatform**، یک `PlatformUser` با شمارهٔ موبایل و ایمیل است. ورود داخلی از APIهای Identity با رمز یا OTP انجام می‌شود و توکن مدیریتی FormPlatform صادر می‌شود.
2. **کاربر مدیریتی خارجی Labrator**، با JWT امضاشدهٔ Labrator شناخته می‌شود. FormPlatform برای کارهای مدیریتی او یک `PlatformUser` محلی و پیوند `(issuer, sub)` نگه می‌دارد. برای او گذرواژه یا نشست FormPlatform صادر نمی‌شود.
3. **پاسخ‌دهندهٔ فرم خارجی** در درخواست‌های Runtime با هویت `(IntegrationId, ExternalSubjectId)` شناخته می‌شود. پاسخ‌دهنده برای ثبت پاسخ به `PlatformUser` نیاز ندارد و پاسخ‌ها همچنان به Tenant مربوط به Integration تعلق می‌گیرند.

Integration Client نیز مرز ماشینی درخواست را مشخص می‌کند. Direct Trust برای هر درخواست Integration، وضعیت و مجوزهای Integration، صادرکننده و کلید مورداعتماد، audience، scope و Tenant را کنترل می‌کند.

## ورود داخلی مدیران FormPlatform

مسیر مستقل ورود داخلی همچنان فعال است:

- `POST /api/v1/identity/login/password` ورود با موبایل و رمز را انجام می‌دهد.
- `POST /api/v1/identity/login/otp/request` و `POST /api/v1/identity/login/otp/verify` ورود با OTP را انجام می‌دهند.
- ورود پس از اعتبارسنجی، بلیت انتخاب کوتاه‌عمر برمی‌گرداند. کاربر scope مربوط به Tenant یا پلتفرم را انتخاب می‌کند و با مصرف بلیت توکن مدیریتی FormPlatform می‌گیرد.
- `POST /api/v1/identity/refresh` توکن‌ها را نوسازی می‌کند؛ endpointهای logout، تغییر رمز و `me` نیز در Identity موجودند.

این توکن `token_purpose=management` دارد و با JWT صادرشده توسط Labrator یکی نیست. ثبت‌نام عمومی در این جریان وجود ندارد.

## جریان Labrator: از توکن تا مجوز مدیریتی

فرانت‌اند از پنل Labrator همان access token را برای FormPlatform می‌فرستد. ورود دوباره، تبدیل توکن، یا ایجاد گذرواژهٔ FormPlatform لازم نیست. درخواست باید هدرهای زیر را داشته باشد:

```http
Authorization: Bearer <Labrator access token>
X-Integration-Id: <Integration GUID>
X-Integration-Audience: <audience ثبت‌شده برای Integration>
```

FormPlatform توکن را با issuer و کلید مورداعتماد همان Integration اعتبارسنجی می‌کند. الگوریتم‌های پشتیبانی‌شده RS256/RS384/RS512 و HS256 هستند و هرکدام باید صریحاً در allowlist Issuer باشد. کلید HS256 را در Secret Store یا متغیر محیطی میزبان بگذارید؛ API مدیریت فقط شناسهٔ مرجع آن را می‌پذیرد و دیتابیس مقدار secret را ذخیره نمی‌کند. برای JWT بدون `kid` فقط یک کلید HS256 برای Issuer تنظیم کنید. امضا، الگوریتم مجاز، issuer، audience، زمان اعتبار، `token_purpose=external_respondent`، `sub`، `jti`، `client_id` و scopeها باید معتبر باشند؛ `kid` در صورت وجود با کلید مورداعتماد تطبیق داده می‌شود و `typ=at+jwt` در صورت ارسال کنترل می‌شود. توکن باید `phone_number` داشته باشد؛ `email` اختیاری است. scope موردنیاز باید هم در JWT و هم در permissionهای Integration مجاز باشد.

برای اعمال مجوز محلی، عملیات آماده‌سازی یک‌بار هویت خارجی را به کاربر داخلی وصل می‌کند. کلید پیوند، زوج دقیق `(issuer, sub)` است؛ در درخواست‌های بعدی مدیریت فرم، FormPlatform این پیوند را پیدا می‌کند و `sub` محلی را برای بررسی نقش و عضویت به کار می‌برد. در Runtime، `sub` خارجی حفظ می‌شود.

```mermaid
sequenceDiagram
    participant UI as پنل Labrator
    participant FP as API FormPlatform
    participant Trust as اعتبارسنجی Direct Trust
    participant Identity as هویت و نقش محلی
    UI->>FP: Bearer token + Integration headers
    FP->>Trust: اعتبارسنجی JWT و scope/permission
    Trust-->>FP: issuer، sub، phone و email/lab_id اختیاری معتبر
    FP->>Identity: آماده‌سازی حساب و نقش در اولین درخواست
    Identity-->>FP: PlatformUser و Tenant/membership
    FP-->>UI: شناسه‌ها و نتیجهٔ آماده‌سازی
    UI->>FP: درخواست بعدی مدیریت فرم با همان Bearer token
    FP->>Identity: یافتن پیوند (issuer, sub) و بررسی نقش/عضویت
    Identity-->>FP: PlatformUser محلی و مجوز محلی
    FP-->>UI: پاسخ API در محدودهٔ Tenant یا Platform
```

## دو endpoint آماده‌سازی

هر دو endpoint `POST`، بدون body، و با همان هدرهای Bearer و Integration هستند. نتیجه شامل `platformUserId`، `tenantId` و `provisioningType` است؛ endpointها توکن FormPlatform صادر نمی‌کنند.

| Endpoint | کار انجام‌شده | Scope توکن و permission Integration |
|---|---|---|
| `/api/v1/provisioning/platform-admin` | ایجاد یا یافتن PlatformUser و ثبت نقش `PlatformAdmin` | `identity.platform_admin.provision` |
| `/api/v1/provisioning/tenant-admin` | ایجاد یا یافتن PlatformUser، Tenant و عضویت فعال `TenantAdmin` | `identity.tenant_admin.provision` |

این endpointها فقط نقش مدیر متناظر با عملیات را آماده می‌کنند. برای مدیریت فرم، مدیر پلتفرم علاوه بر آن به scope و permission برابر `form.platform.manage` نیاز دارد و مدیر Tenant به `form.tenant.manage` نیاز دارد. در نتیجه مقادیر پیشنهادی claim نوع `formplatform_scope` برای Labrator چنین‌اند:

```text
Platform admin: identity.platform_admin.provision form.platform.manage
Tenant admin:   identity.tenant_admin.provision form.tenant.manage
```

Scopeهای عادی Runtime همچنان از `Jwt:FormPlatformScopes` می‌آیند. Labrator scopeهای کاربر را از ASP.NET Identity claimهایی با نوع دقیق `formplatform_scope` می‌خواند، با scopeهای عمومی ترکیب می‌کند و در claim `scope` توکن امضاشده می‌گذارد. Permissionهای Integration نیز مستقل تنظیم می‌شوند؛ وجود scope توکن به‌تنهایی مجوز نیست.

## اتصال Tenant لابراتوار

توکن مدیر Tenant باید claim به‌شکل `lab_id=<GUID ثابت لابراتوار>` داشته باشد. FormPlatform هنگام اعتبارسنجی، مقدار غیر GUID یا GUID خالی را رد می‌کند. Endpoint آماده‌سازی Tenant الزام می‌کند که `lab_id` با `TenantId` ثبت‌شده روی Integration یکی باشد.

در اولین آماده‌سازی، `lab_id` عیناً شناسهٔ اصلی Tenant می‌شود؛ کد اولیهٔ Tenant برابر `labrator-{GUID بدون خط تیره}` و نام اولیه `Laboratory {GUID}` است. Tenant موجود با همان شناسه دوباره استفاده می‌شود. عضویت مدیر ایجاد می‌شود؛ عضویت موجود به `TenantAdmin` تبدیل و اگر معلق باشد دوباره فعال می‌شود. عضویت لغوشده قابل احیا نیست و فعلاً باعث خطا می‌شود.

هویت کاربر و Tenant در دو persistence context جدا ذخیره می‌شوند. بنابراین اگر عملیات میان این دو مرحله شکست بخورد، retry همان درخواست ادامهٔ کار را تکمیل می‌کند. عملیات برای تکرار امن طراحی شده است. پیوند به حساب موجود با تطبیق شمارهٔ موبایل canonical انجام می‌شود و به معتبر بودن اطلاعات در صادرکنندهٔ مورداعتماد تکیه دارد؛ claim جداگانهٔ `phone_verified` بررسی نمی‌شود. اگر `email` در توکن نباشد و PlatformUser جدید ساخته شود، چون مدل فعلی ایمیل می‌خواهد، ایمیل رزروشدهٔ `external-{GUID}@labrator.invalid` ذخیره می‌شود؛ این ایمیل نشانی تماس نیست.

## درخواست‌های بعد از آماده‌سازی

- گروه `/api/v1/forms...` برای مدیریت فرم‌های Tenant از سیاست `management-or-external` استفاده می‌کند. Direct Trust علاوه بر scope و permission، پیوند `(issuer, sub)` را لازم دارد؛ سپس فیلتر endpoint عضویت فعال `TenantAdmin` را برای Tenant درخواست بررسی می‌کند.
- گروه `/api/v1/platform/forms...` همین مسیر خارجی را می‌پذیرد، اما فیلتر محلی نقش `PlatformAdmin` را لازم دارد.
- Runtime مسیر جداگانه دارد و پاسخ‌دهنده را با subject خارجی می‌شناسد؛ Tenant از Integration resolve می‌شود. `lab_id` اختیاری Runtime، اگر در توکن وجود داشته باشد، باید با Tenant Integration برابر باشد.
- مدیریت Tenantها و تنظیم Integration همچنان در جریان داخلی توکن مدیریتی FormPlatform است. endpointهای آماده‌سازی مدیر، endpointهای مدیریت عضویت و تنظیم Integration را به Labrator واگذار نمی‌کنند.

بررسی نقش فعلی با نقش و عضویت ذخیره‌شده در FormPlatform انجام می‌شود. OpenFGA در این تغییر وارد نشده است و جایگزینی این بررسی‌ها با OpenFGA کار بعدی خواهد بود.

## راه‌اندازی و وضعیت عملیاتی

۱. Migration `AddExternalPlatformIdentities` را روی پایگاه دادهٔ Identity اجرا کنید.
۲. Labrator را با کلید RSA خصوصی، شناسهٔ `kid`، issuer، audience، client ID و scopeهای Runtime و FormPlatform پیکربندی کنید. کلید خصوصی در FormPlatform قرار نمی‌گیرد.
۳. کلید عمومی متناظر، issuer و audience را در Trusted Issuer مربوط به Integration ثبت کنید؛ Direct Trust را فعال و permissionهای موردنیاز را برای Integration مجاز کنید.
۴. scopeهای per-user را با claimهای `formplatform_scope` و claim `lab_id` مدیر Tenant در Labrator ثبت کنید.
۵. ابتدا endpoint آماده‌سازی متناسب را دوبار فراخوانی کنید؛ سپس درخواست مدیریت فرم را با همان توکن بفرستید.

تغییرات کد در هر دو مخزن build شده‌اند، اما migration روی دیتابیس محیط شما و درخواست HTTP واقعی در این مستند اجرا یا تأیید نشده‌اند. پیش از عملیاتی کردن، مقدارهای JWT/Integration و نتیجهٔ آماده‌سازی و مدیریت فرم را در محیط تست بررسی کنید.

مستند سمت صادرکننده: `laboratory-back/docs/formplatform-token-integration.md`.
