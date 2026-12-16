# معماری هویت FormPlatform

## مسئولیت و انواع هویت

Identity حساب‌های مدیریتی FormPlatform و چرخهٔ نشست و توکن آن‌ها را مدیریت می‌کند. سه هویت از هم جدا هستند:

1. `PlatformUser` حساب مدیریتی داخلی FormPlatform است.
2. مدیر Labrator با JWT خارجی شناخته می‌شود و پس از اعتبارسنجی، زوج `(issuer, sub)` او به یک `PlatformUser` محلی پیوند می‌خورد تا نقش‌های مدیریتی FormPlatform قابل بررسی باشد.
3. پاسخ‌دهندهٔ فرم در Runtime با هویت خارجی `(IntegrationId, ExternalSubjectId)` شناخته می‌شود و برای ارسال پاسخ به `PlatformUser` نیاز ندارد.

هویت Client مربوط به Integration نیز درخواست را به یک Integration ثبت‌شده، Tenant و مجموعهٔ مجوزها وصل می‌کند. اعتبارسنجی JWT خارجی و اعتماد به issuer/key در مرز Integration انجام می‌شود؛ Identity کلید یا credential مربوط به Integration را نگه نمی‌دارد.

## PlatformUser و نقش‌ها

`PlatformUser` شمارهٔ موبایل ایران و ایمیل نرمال‌شده، وضعیت اعتبارنامه و حساب، زمان تأیید ایمیل و زمان‌های ایجاد/به‌روزرسانی را دارد. موبایل شناسهٔ ورود است و به ده رقم ASCII بدون صفر یا پیش‌شمارهٔ کشور نرمال می‌شود؛ نمونه `9172033053`. ایمیل شناسهٔ ورود نیست. اطلاعات پروفایل شخصی در مدل فعلی وجود ندارد.

وضعیت حساب از عضویت Tenant جداست. `PlatformAdmin` نقش سطح پلتفرم است؛ `TenantAdmin` و `TenantMember` نقش‌های عضویت Tenant هستند. Identity مالک عضویت Tenant نیست؛ TenantManagement عضویت و نقش Tenant را نگه می‌دارد و endpointهای مدیریتی آن را بررسی می‌کنند.

## ورود داخلی و توکن مدیریتی

API داخلی از ورود با موبایل و رمز یا OTP، بازیابی رمز، refresh، logout، تغییر رمز و دریافت کاربر جاری پشتیبانی می‌کند. پس از اعتبارسنجی ورود، جریان scope selection از بلیت کوتاه‌عمر استفاده می‌کند تا کاربر scope یک Tenant یا Platform را انتخاب کند. سپس FormPlatform یک توکن مدیریتی با `token_purpose=management` صادر می‌کند. ثبت‌نام عمومی وجود ندارد.

توکن داخلی را با Labrator JWT اشتباه نگیرید: issuer، audience، کلید امضا، purpose و روش دریافت آن متفاوت است. جزئیات endpointهای مدیریتی در [جریان احراز هویت](Authentication-Flow.fa.md) و [قرارداد توکن](Token-Contract.fa.md) آمده است.

## مدیر خارجی Labrator و آماده‌سازی محلی

فرانت‌اند Labrator همان Bearer token صادرشده توسط Labrator را همراه `X-Integration-Id` و `X-Integration-Audience` می‌فرستد. FormPlatform با تنظیم Direct Trust متعلق به Integration، امضا، issuer، audience، الگوریتم، زمان اعتبار، `kid`، token purpose، subject و scope را اعتبارسنجی می‌کند. مجوز لازم باید هم در scope امضاشدهٔ token و هم در permissionهای Integration موجود باشد.

دو endpoint آماده‌سازی، حساب خارجی را به `PlatformUser` وصل می‌کنند:

- `/api/v1/provisioning/platform-admin` هویت را آماده و نقش محلی `PlatformAdmin` را تضمین می‌کند.
- `/api/v1/provisioning/tenant-admin` هویت را آماده، Tenant متناظر با `lab_id` را تضمین و عضویت فعال `TenantAdmin` را ایجاد یا ارتقا می‌دهد.

پیوند خارجی با زوج `(issuer, sub)` ذخیره می‌شود. اگر کاربر محلی با شمارهٔ موبایل token پیدا شود، به همان حساب وصل می‌شود؛ در غیر این صورت حساب بدون گذرواژه ساخته می‌شود. در نبود ایمیل، مقدار رزروشدهٔ `@labrator.invalid` برای فیلد اجباری مدل استفاده می‌شود. این فرآیند گذرواژه یا توکن مدیریتی FormPlatform صادر نمی‌کند.

Scopeهای provisioning و مدیریت فرم جدا هستند: `identity.platform_admin.provision` یا `identity.tenant_admin.provision` برای endpoint آماده‌سازی و `form.platform.manage` یا `form.tenant.manage` برای عملیات فرم. مدیر Tenant باید `lab_id` به‌شکل GUID داشته باشد که با Tenant متصل به Integration برابر باشد.

در درخواست مدیریت فرم بعدی، Direct Trust زوج `(issuer, sub)` را به PlatformUser محلی تبدیل می‌کند. فیلتر endpoint نقش `PlatformAdmin` یا عضویت فعال `TenantAdmin` را بررسی می‌کند. در Runtime subject خارجی حفظ می‌شود و Tenant از Integration گرفته می‌شود؛ برای Runtime حساب محلی ساخته نمی‌شود.

## ذخیره‌سازی و مرز ماژول‌ها

جدول `ExternalPlatformIdentities` زوج issuer و subject را به PlatformUser وصل می‌کند و روی زوج، یکتایی دارد. Migration آن `AddExternalPlatformIdentities` است. ذخیرهٔ identity و Tenant در دو persistence context است؛ در شکست میانی، تکرار درخواست provisioning عملیات باقی‌مانده را کامل می‌کند.

هویت خارجی مدیریتی بخشی از قرارداد Identity است، اما اعتبارسنجی توکن و permission Integration در Integration قرار دارند و عضویت در TenantManagement. Direct Trust برای Runtime و endpointهای تعریف‌شدهٔ مدیریت فرم و provisioning استفاده می‌شود؛ این با Token Exchange داخلی FormPlatform یکی نیست.

بررسی نقش فعلی از رکوردهای محلی FormPlatform انجام می‌شود. OpenFGA هنوز در این مسیر استفاده نمی‌شود. جزئیات claimها، ترتیب درخواست‌ها و پیش‌نیاز استقرار در [اتصال هویت خارجی و آماده‌سازی مدیران](External-Identity-Provisioning.fa.md) مستند شده است.
