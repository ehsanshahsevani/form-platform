# وضعیت عملیاتی APIها

این سند وضعیت واقعی APIهای احراز هویت، Tenant و Integration را ثبت می‌کند. داشتن Migration یا Build موفق به معنی آماده‌بودن کامل جریان End-to-End نیست.
گزارش‌های قدیمی‌تر در ادامه برای سابقه نگه داشته شده‌اند؛ فقط بخش «وضعیت جاری» وضعیت فعلی را نشان می‌دهد.

## وضعیت جاری تا 2026-12-15

PostgreSQL/Npgsql تنها provider پشتیبانی‌شدهٔ پروژه است. دستورات SQL دست‌نویس از Migrationها، repositoryها و تنظیمات EF حذف شده‌اند؛ Migrationها از FluentMigrator DSL استفاده می‌کنند. Build کامل Solution با صفر Warning و Error موفق شد. اجرای `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal`، **178 Passed، صفر Failed و 5 Skipped** داشت. پنج تست PostgreSQL به‌دلیل تنظیم نبودن `FORM_PLATFORM_POSTGRES_CONNECTION` اجرا نشدند؛ بنابراین Migration و persistence واقعی PostgreSQL در این اجرا تأیید نشده‌اند. هیچ دیتابیسی در این اجرا تغییر نکرد.

## سابقهٔ تأیید SQL Server تا 2026-12-11

در اجرای پیشین، تست‌ها روی SQL Server واقعی موفق بودند. آن نتیجه فقط سابقه است و provider فعلی پروژه را توصیف نمی‌کند؛ PostgreSQL اکنون provider پشتیبانی‌شده است.

## تصویر تاریخی قابلیت‌ها تا 2026-12-11

| قابلیت | وضعیت | شواهد/محدودیت |
|---|---|---|
| Modular Monolith، تفکیک ماژول و DI | Implemented but Not Verified | Solution Build و تست‌های موجود پاس شدند؛ راه‌اندازی متصل به SQL Server و E2E اجرا نشده است |
| Password Login، Hash رمز و JWT مدیریت | Implemented but Not Verified | تست‌های سرویس Password/OTP و API مدیریت اجرا شدند؛ ورود واقعی با دیتابیس آزموده نشده است |
| Rate limiting ورود و Runtime | Implemented but Not Verified | تنظیمات محدودسازی در کد هست؛ تست اختصاصی HTTP برای حد نرخ اجرا نشده است |
| OTP، hash/expiry/attempt policy | Implemented but Not Verified | تست‌های سرویس OTP پاس شدند و Development sender وجود دارد؛ SMS Production موجود نیست |
| Refresh rotation، reuse detection، logout | Implemented and Verified | تست‌های سرویس و تست SQL Server برای نگهداری تاریخچه، تشخیص Replay و ابطال نشست پاس شدند |
| Bootstrap Platform Admin | Implemented but Not Verified | اجرای صریح CLI و تنظیمات لازم وجود دارد؛ در این دور اجرا نشده |
| Tenant selection و بررسی عضویت فعال | Implemented but Not Verified | تست‌های resolver و بخشی از انتخاب Tenant اجرا شدند؛ resolver متکی به SQL و دیتابیس واقعی تأیید نشده است |
| مدیریت Tenant و Membership | Implemented but Not Verified | 14 تست Unit پاس شدند؛ اجرای E2E API با SQL Server انجام نشده است |
| ساخت Integration و Token Exchange | Implemented but Not Verified | 59 تست Integration و تست HTTP قالب Basic credentials پاس شدند؛ تبادل توکن با Issuer خارجی و SQL اجرا نشده است |
| مدیریت Issuer و فعال‌سازی Flow | Implemented but Not Verified | تست‌های Domain/Application پاس شدند؛ HTTP/شبکه و دریافت JWKS واقعی آزموده نشده‌اند |
| مدیریت Integration، Permission، credential issue/rotation/revocation | Implemented but Not Verified | تست‌های Domain/Application پاس شدند؛ Endpointهای مدیریتی با SQL Server آزموده نشده‌اند |
| Direct Trust runtime | Implemented but Not Verified | پیاده‌سازی هست؛ Token خارجی واقعی، HTTP و E2E برای این مسیر اجرا نشده‌اند |
| جداسازی توکن مدیریت از توکن پاسخ‌دهنده | Implemented but Not Verified | توکن مدیریت claim هدف `management` دارد و Policy مشترک Endpointهای مدیریتی آن را اجباری می‌کند؛ تست HTTP رد توکن Runtime اکنون اجرا و پاس شده است |
| Form Draft/Publish/Schema Validation | Implemented and Verified | تست‌های Domain و API اجرا شدند؛ Persistence، قیود، Tenant filter و concurrency نیز روی SQL Server تست شدند؛ E2E میزبان زنده انجام نشده است |
| Platform base forms و Tenant customization | Implemented but Not Verified | تست‌های بدون SQL و Build پاس شدند؛ 5 تست SQL Server در این اجرا به‌دلیل نبود Connection String Skip شدند؛ اجرای Migration جدید روی SQL Server لازم است |
| Public Runtime و anonymous Submission | Implemented but Not Verified | تست HTTP برای دریافت/ثبت ناشناس و رد شناسه‌های جعلی پاس شد؛ E2E مسیر Runtime با دیتابیس واقعی اجرا نشده است |
| AuthenticatedIntegration Runtime و respondent persistence | Implemented but Not Verified | Token Exchange revalidation، Scope و ذخیرهٔ شناسه‌های Subject/Integration/Issuer اضافه شده؛ DB/E2E اجرا نشده |
| Migrationهای چهار DbContext روی SQL Server | Implemented and Verified | Migration پایه و ارتقا تا آخرین Migration برای هر چهار Context روی دیتابیس خالی موقت اجرا و تأیید شد؛ دیتابیس دائمی تغییر نکرد |
| Production SMS | Blocked by External Dependency | ارائه‌دهنده و Secret/تنظیم Production در دسترس نیست |
| آخرین اجرای کامل Unit/Integration Tests | Passed with Skips | در 2026-12-15: 178 Passed، صفر Failed و 5 Skipped؛ تست‌های SQL Server و migration اجرا نشدند |

## احراز هویت مدیران

Base path: `/api/v1/identity`

| متد و مسیر | کاربرد | وضعیت |
|---|---|---|
| `POST /login/password` | ورود با شماره موبایل canonical و رمز | پیاده‌سازی شده |
| `POST /login/otp/request` | درخواست OTP ورود | پیاده‌سازی شده؛ فقط Development فرستندهٔ آزمایشی دارد |
| `POST /login/otp/verify` | تأیید OTP و دریافت بلیت انتخاب Scope | پیاده‌سازی شده |
| `POST /password-recovery/otp/request` | درخواست OTP بازیابی رمز | پیاده‌سازی شده؛ فقط Development فرستندهٔ آزمایشی دارد |
| `POST /password-recovery` | تنظیم رمز جدید بعد از OTP | پیاده‌سازی شده |
| `POST /refresh` | چرخش Refresh Token | پیاده‌سازی شده؛ تشخیص استفادهٔ مجدد نیازمند تست persistence است |
| `POST /logout` | ابطال نشست جاری | پیاده‌سازی شده |
| `POST /logout-all` | ابطال نشست‌های کاربر جاری | پیاده‌سازی شده |
| `POST /password/change` | تغییر رمز با رمز فعلی | پیاده‌سازی شده |
| `GET /me` | خواندن حساب جاری | پیاده‌سازی شده |

پس از Login، پاسخ شامل `selectionTicket` است. ابتدا `POST /api/v1/tenant-access/available` با این بلیت فراخوانی می‌شود و سپس یکی از این مسیرها:

- `POST /api/v1/tenant-access/select` برای دریافت توکن با Tenant فعال.
- `POST /api/v1/tenant-access/select-platform` برای دریافت توکن Platform Admin.

درخواست انتخاب Tenant شامل `tenantId` است، اما سرویس فقط Tenantهای عضویت فعال همان کاربر را می‌پذیرد. بلیت کوتاه‌عمر و یک‌بارمصرف است.

## Tenant و نقش‌ها

اطلاعات Tenant، عضویت و نقش Platform Admin در `TenantManagementDbContext` نگهداری می‌شوند. Resolver احراز هویت‌شده Tenant را از claim امضاشدهٔ `tenant_id` می‌خواند و عضویت فعال را از دیتابیس بازبینی می‌کند. `PlatformAdmin` یک نقش جدا از نقش‌های Tenant است.

مدیریت Tenant در `/api/v1/platform/tenants` فقط با توکن Platform Scope و نقش Platform Admin ثبت‌شده در دیتابیس مجاز است. ایجاد Tenant، برای سازنده عضویت Tenant Admin نیز ایجاد می‌کند. Tenant Admin در Tenant فعال خود می‌تواند اعضا را ببیند، برای کاربر موجود دعوت بفرستد و Role یا Status عضویت را تغییر دهد. دعوت کاربر جدید عمومی نیست؛ کاربر باید از قبل حساب فعال داشته باشد. کاربر دعوت‌شده پس از ورود، با `POST /api/v1/tenant-access/accept-invitation` و Selection Ticket یک‌بارمصرف دعوت را می‌پذیرد و توکن Tenant-scoped دریافت می‌کند. تغییر شناسهٔ عضویت خارج از Tenant جاری به‌دلیل جست‌وجوی ترکیبی Tenant/عضویت به 404 می‌رسد.

Migration پایه در مسیر `src/Modules/TenantManagement/FormPlatform.TenantManagement.Infrastructure/Migrations` قرار دارد. APIهای مدیریت Tenant و Membership پیاده‌سازی شده‌اند؛ تست‌های Unit مربوط به مدیریت Tenant پاس شدند و Migration این Context نیز روی SQL Server موقت اجرا شد. جریان کامل API زنده از Platform Admin تا دعوت/پذیرش Membership هنوز E2E نشده است.

## Integration و Federated Authentication

Migration پایهٔ Integration در `src/Modules/Integration/FormPlatform.Integration.Infrastructure/Migrations` قرار دارد. Repository، ذخیرهٔ Credential به‌شکل Hash، احراز `client_secret_basic` و اعتبارسنجی Subject JWT با کلید عمومی از پیش ثبت‌شده پیاده‌سازی شده‌اند.

`POST /connect/token` از `application/x-www-form-urlencoded` و احراز Client با HTTP Basic استفاده می‌کند. `audience` یا `resource` باید به‌تنهایی استفاده شود؛ اگر هر دو ارسال شوند باید دقیقاً برابر باشند. مقدار `resource` فقط وقتی پذیرفته می‌شود که همان URI به‌عنوان Audience برای Integration ثبت شده باشد. توکن خارجی فقط با Issuer فعال، Audience مجاز، `kid` و کلید RSA مورداعتماد قابل قبول است؛ کلید از پیکربندی ثابت یا Metadata/JWKS ثبت‌شدهٔ همان Issuer خوانده می‌شود. دریافت شبکه فقط از HTTPS پورت 443، بدون redirect، با اتصال به IP عمومی، سقف اندازهٔ پاسخ و cache محدود انجام می‌شود. توکن خروجی با همان Key Ring امضا می‌شود که JWT Bearer برای اعتبارسنجی استفاده می‌کند و `typ=at+jwt` دارد؛ تنظیم `Authentication:Jwt:RuntimeAudiences` محدودیت Audience توکن Runtime را تعیین می‌کند.

`/api/v1/integrations` برای Tenant Admin، فهرست، جزئیات، تغییر نام و وضعیت، جایگزینی Permissionها، صدور و فهرست متادیتای Credential، Rotation و Revocation را فراهم می‌کند. Secret خام فقط در پاسخ صدور/Rotation همان لحظه دیده می‌شود؛ Rotation، Secret پیشین را در همان ذخیره‌سازی باطل می‌کند. همهٔ عملیات Integration را با Tenant فعلی تطبیق می‌دهند. APIهای Trusted Issuer و کلید عمومی و فعال‌سازی Token Exchange/Direct Trust نیز موجودند.

## Runtime فرم

دسترسی `Public` و `AuthenticatedIntegration` در `FormVersion` ذخیره می‌شود و پیش‌فرض آن `AuthenticatedIntegration` است. هنگام انتشار نسخه، Form به وضعیت Active می‌رود. مسیرهای عمومی `GET /api/v1/public/runtime/forms/{formId}/versions/{versionId}` و `POST` متناظر `/submissions` فقط نسخهٔ Published عمومی از Form فعال را می‌پذیرند. مسیرهای Integration زیر `/api/v1/runtime` نیازمند توکن معتبر FormPlatform هستند؛ خواندن فرم نیازمند `form.runtime.access` و ارسال Submission نیازمند `submission.create` است.

توکن Exchange در هر درخواست دوباره با Integration و Tenant جاری تطبیق داده می‌شود؛ Integration و Issuer باید فعال باشند و Scopeها باید همچنان مجاز باشند. Submission عمومی هویت ندارد. Submission مربوط به Integration هویت Subject، Integration و Issuer را از claimهای اعتبارسنجی‌شده می‌گیرد؛ Body نمی‌تواند آن‌ها را تعیین کند. Migrationهای Forms در تست SQL Server روی دیتابیس‌های موقت اجرا و بررسی شدند؛ روی دیتابیس دائمی اجرا نشده‌اند.

Direct Trust به‌عنوان Scheme احراز هویت مجزا به Runtime متصل شده است. برای مسیرهای `/api/v1/runtime/...`، فرانت یا سامانهٔ متصل می‌فرستد: Bearer JWT خارجی، `X-Integration-Id` و `X-Integration-Audience`. Headerها فقط رکورد تنظیمات و audience مورد بررسی را انتخاب می‌کنند؛ اعتبارسنجی امضا، `typ`, `iss`, `aud`, `sub`, `exp`, `iat`, `jti`, `client_id`, token purpose و scope از تنظیمات مورد اعتماد Integration استفاده می‌کند. بعد از اعتبارسنجی، Tenant، Integration و Subject از Context ساخته‌شدهٔ سرور استخراج می‌شوند و Tenant/Integration فعال و Permission جاری دوباره بررسی می‌شوند. تست‌های Unit/Integration مربوط به Resolver اجرا و پاس شدند؛ API زنده و E2E با Issuer آزمایشی هنوز اجرا نشده است.

## اجرای Migrationها

چهار DbContext مستقل Migration دارند. Migrationهای Forms شامل Migration پایه و تغییرات Access Mode و هویت Submission است. تست SQL Server برای دیتابیس‌های موقت خالی و ارتقا تا آخرین نسخهٔ هر چهار Context پاس شده است؛ دیتابیس دائمی تنظیم‌شده عمداً تغییر نکرده است. برای اعمال روی دیتابیس محلی دائمی، دستورات زیر لازم‌اند:

```bash
dotnet ef database update --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext
dotnet ef database update --project src/Modules/TenantManagement/FormPlatform.TenantManagement.Infrastructure/FormPlatform.TenantManagement.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context TenantManagementDbContext
dotnet ef database update --project src/Modules/Integration/FormPlatform.Integration.Infrastructure/FormPlatform.Integration.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IntegrationDbContext
dotnet ef database update --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext
```

Connection String باید با کلیدهای Configuration مربوط به `ConnectionStrings:Identity`، `ConnectionStrings:TenantManagement` یا `ConnectionStrings:Integration` تنظیم شود؛ هرکدام در صورت نبود به Forms fallback دارند. هیچ Secretای را در مستندات یا مخزن قرار ندهید.

برای اجرای محلی می‌توان از User Secrets استفاده کرد:

```bash
dotnet user-secrets init --project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj
dotnet user-secrets set "ConnectionStrings:Forms" "<connection-string را محلی وارد کنید>" --project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj
```

Workflow در `.github/workflows/ci.yml` برای SQL Server موقت از GitHub Actions secret با نام `FORMPLATFORM_SQLSERVER_PASSWORD` استفاده می‌کند. این Secret باید در تنظیمات Repository تعریف شود؛ مقدار آن در فایل Workflow قرار نمی‌گیرد.

Bootstrap مدیر اولیه فقط با اجرای صریح `--bootstrap-platform-admin` فعال می‌شود و مقادیر `Identity:Bootstrap:Enabled`, `PhoneNumber`, `Email`, `Password` را از Configuration می‌گیرد. گزینهٔ Bootstrap نباید در Production به‌صورت دائمی فعال بماند.

## محدودیت‌های تحویل

- SMS Provider عملیاتی برای Production هنوز انتخاب/پیکربندی نشده است؛ OTP در Production fail-closed است.
- Rate limit عمومی Runtime به‌صورت per-IP با مقدار پیش‌فرض ۱۲۰ درخواست در ۶۰ ثانیه تنظیم شده؛ این مقدار در بخش `RateLimiting:Runtime` قابل تغییر است.
- تست‌های Migration چهار DbContext و تست‌های SQL مربوط به Forms و Identity روی SQL Server واقعی پاس شده‌اند؛ این تست‌ها دیتابیس موقت می‌سازند و در پایان حذف می‌کنند. Migration روی دیتابیس دائمی اعمال نشده است.
- آخرین اجرای کامل: 176 Passed، صفر Failed و صفر Skipped. جزئیات و محدودیت اجرای E2E در بخش «آخرین اجرای واقعی SQL Server» آمده است.
- 14 تست Unit مربوط به Tenant Management پاس شدند؛ جریان مدیریتی کامل Tenant/Membership با API زنده و SQL Server هنوز E2E نشده است.
- Direct Trust Runtime پیاده‌سازی شده ولی هنوز سناریوی End-to-End آن اجرا نشده؛ نسخه برای تحویل نهایی Frontend یا سامانه‌های متصل آماده محسوب نمی‌شود.

## آخرین اجرای راستی‌آزمایی

تاریخ: 2026-12-11

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build کامل Solution، پیش از تغییر دسترسی فرم | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning |
| Build پس از افزودن Access Mode نسخهٔ فرم | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning |
| Build پس از اتصال Runtime Audience و Key Ring مشترک | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌های جدید فقط Compile شده‌اند |
| Build پس از APIهای مدیریت Issuer و Flow | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌های مدیریت Integration هنوز اجرا نشده‌اند |
| Build پس از Public Runtime و هویت Submission | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning |
| Build پس از بررسی مجدد نقش Tenant Admin برای مدیریت Forms/Integrations | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning |
| Build پس از فیلتر OpenAPI و تست‌های Domain Submission | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌ها فقط Compile شدند |
| Build پس از APIهای مدیریت Integration و Credential | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌ها Compile شدند ولی اجرا نشدند |
| Build پس از APIهای مدیریت Tenant/Membership | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌های Solution هم در Build کامپایل شدند |
| Build پس از نمایش دعوت‌های منتظر و محافظت آخرین Tenant Admin | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ تست‌های جدید مدیریت Tenant نیز Compile شدند |
| Build پس از اتصال Direct Trust به Runtime | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning؛ Scheme احراز هویت و Headerهای OpenAPI Compile شدند |
| Build پس از جابه‌جایی و تنظیم Rate Limiter | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Error و صفر Warning |
| همگامی Model و Migration فرم | `dotnet ef migrations has-pending-model-changes --no-build --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext` | Passed | مدل با Migration آخر همگام است؛ ابزار EF یک patch عقب‌تر از Runtime است |
| همگامی Model/Migration هر چهار DbContext | اجرای `migrations has-pending-model-changes` برای Identity، TenantManagement، Integration و Forms | Passed | هر چهار مورد گفتند تغییری از آخرین Migration وجود ندارد؛ EF CLI نسخهٔ 10.0.14 و Runtime نسخهٔ 10.0.15 است |
| تولید اسکریپت Idempotent هر چهار DbContext | اجرای `dotnet ef migrations script --idempotent --no-build` برای هر Context | Passed | اسکریپت‌ها در `/tmp/formplatform-*-idempotent.sql` تولید شدند؛ روی SQL Server اجرا نشدند |
| اجرای تست‌های Solution | `dotnet test FormPlatform.slnx --no-build -m:1 -v:normal` | Blocked | تست‌رانر VSTest پیش از اجرای تست‌ها به‌دلیل `SocketException (13): Permission denied` نتوانست سوکت محلی بسازد؛ نتیجهٔ تست‌ها تأیید نشده است |
| اجرای مجدد تست‌های Solution | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | هر پنج Test Assembly پیش از اجرای تست‌ها با همان Socket Permission متوقف شدند |
| تست‌های Solution پس از APIهای Tenant/Membership | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | هر پنج Test Assembly پیش از اجرای تست‌ها با `SocketException (13): Permission denied` متوقف شدند؛ هیچ assertion اجرا نشد |
| تست‌های Solution پس از تغییرات نهایی Tenant Management | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | همان خطای VSTest در ساخت listener محلی؛ هیچ تستی شروع نشد |
| تست‌های Solution پس از اتصال Direct Trust | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | هر پنج Assembly پیش از اجرای assertion با `SocketException (13): Permission denied` متوقف شدند |
| اعمال Migration فرم | `dotnet ef database update --no-build --project src/Modules/Forms/FormPlatform.Modules.Forms.Infrastructure/FormPlatform.Modules.Forms.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context FormDbContext` | Blocked | اتصال SQL Server با `SocketException (13): Permission denied` برقرار نشد؛ دیتابیس تغییر نکرد |
| دسترسی Docker | `docker ps` | Blocked | دسترسی به Docker socket مجاز نبود |
| دسترسی SQL Server محلی | بررسی listener روی TCP 1433 | Blocked | listener محلی مشاهده نشد؛ Migration یا query اجرا نشد |
| وضعیت Migrationهای دیتابیس | اجرای `database update` یا query تاریخچه | Not Run | هیچ دیتابیسی در این بررسی تغییر نکرد |

هر چهار مدل EF با Snapshotهای خود همگام‌اند و اسکریپت‌های Idempotent تولید شدند. این موارد فقط اعتبار ساخت Migrationها را بررسی می‌کنند؛ تأیید Schema و Foreign Keyها روی SQL Server هنوز انجام نشده است.

Migration افزایشی `AddFormVersionAccessMode` تولید شده است. مقدار پیش‌فرض دیتابیس برای داده‌های قبلی `AuthenticatedIntegration` است؛ اعمال و بررسی آن در SQL Server منتظر دسترسی دیتابیس است.

Migration `AddSubmissionRespondentIdentity` نیز با ابزار EF تولید شده است. قید دیتابیس اجازه می‌دهد هر Submission یا بدون هویت پاسخ‌دهنده باشد یا هر سه مقدار `ExternalSubjectId`، `IntegrationId` و `Issuer` را با هم داشته باشد. همگامی مدل Forms با Migration پس از این تغییر با `dotnet ef migrations has-pending-model-changes` تأیید شد؛ این بررسی جای اجرای Migration روی SQL Server را نمی‌گیرد.

در تاریخچهٔ Git، فایل `appsettings.json` در سه Commit قابل مشاهده است و تنظیم Connection String در HEAD و درخت کاری حاضر است؛ مقدار آن در این گزارش چاپ نشده است. فایل `appsettings.json` اکنون توسط `.gitignore` نادیده گرفته نمی‌شود و tracked است. کاربر صریحاً تأیید کرده که این مورد را در این مرحله مشکل امنیتی نمی‌داند و خواسته اتصال حفظ شود؛ بنابراین آن را حذف نکردم و هیچ History Rewrite یا Rotation انجام ندادم. هیچ مقدار محرمانه‌ای در این سند درج نشده است.

## اجرای تکمیلی در 2026-12-11

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build نهایی پس از افزودن تست‌های Resource در Token Exchange | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | پس از رفع تعارض نام namespace و نوع `Integration` در فایل تست، صفر Warning و صفر Error |
| Build پس از اضافه‌شدن دریافت جزئیات Membership و اصلاح قالب‌بندی | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست Tenant Management نیز Compile شد |
| Build پس از اضافه‌شدن ویرایش تنظیمات Trusted Issuer | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست‌های Domain و مدیریت Integration نیز Compile شدند |
| همگامی مدل با Migration برای هر چهار DbContext | اجرای `dotnet ef migrations has-pending-model-changes --no-build` برای Forms، Identity، TenantManagement و Integration | Passed | هر چهار Context بدون تغییر مدل گزارش شدند؛ EF Tools نسخهٔ 10.0.14 و Runtime نسخهٔ 10.0.15 است |
| اجرای نهایی تست‌های Solution | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | هر پنج اسمبلی پیش از شروع تست با `SocketException (13): Permission denied` در ساخت listener محلی VSTest متوقف شدند؛ تعداد assertionهای اجراشده صفر است و نتیجهٔ تست‌ها تأیید نشده |
| اجرای تست‌ها پس از افزودن جزئیات Membership و ویرایش Trusted Issuer | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Blocked | همان خطای Permission denied در VSTest؛ هر پنج اسمبلی پیش از اجرای تست متوقف شدند و هیچ assertion اجرا نشد |
| Build پس از افزودن تست HTTP برای Public Runtime | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست جدید Compile شد |
| Build پس از جداسازی Authorization توکن مدیریت و Runtime | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست رد توکن Runtime از Endpointهای Identity و Platform نیز Compile شد |
| Build پس از اتصال Metadata/JWKS resolver و توکن RFC 9068 | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست‌های JWKS و هدر `typ=at+jwt` Compile شدند |
| تست‌های JWKS از Endpoint ثبت‌شده و رد Issuer ناهماهنگ | `dotnet test tests/FormPlatform.Modules.Integration.UnitTests/FormPlatform.Modules.Integration.UnitTests.csproj --no-build --filter FullyQualifiedName~TrustedIssuerSigningKeyResolverTests -m:1 -v:minimal` | Blocked | VSTest پیش از اجرای تست با `SocketException (13): Permission denied` متوقف شد؛ هیچ assertion اجرا نشد |
| تست رد توکن Runtime از Endpointهای مدیریتی | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~Runtime_token_cannot_access_management_endpoints -m:1 -v:minimal` | Blocked | VSTest پیش از شروع تست با `SocketException (13): Permission denied` متوقف شد؛ رد واقعی توکن هنوز اجرا و تأیید نشده است |
| تست HTTP مستقل Public Runtime | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~Public_runtime_allows_anonymous_reads_and_submissions_without_accepting_identity_from_request -m:1 -v:minimal` | Blocked | VSTest پیش از شروع تست با `SocketException (13): Permission denied` متوقف شد؛ صفر assertion اجرا شد، بنابراین رفتار Public Runtime هنوز اجرا و تأیید نشده است |
| بررسی تغییرات متنی | `git diff --check` | Passed | خطای whitespace گزارش نشد |
| تطبیق قرارداد فرانت با Routeهای ثبت‌شده | بازبینی تمام `MapGet/MapPost/MapPut/MapDelete`های API و جداول DTO/Status | Passed | برای Endpointهای Identity، Tenant، Forms، Runtime، Integration، Token Exchange و Health نوع درخواست/پاسخ و موفقیت مستند شد؛ این تطبیق استاتیک است و جای Swagger/API runtime را نمی‌گیرد |

تست‌های جدید Token Exchange برای Resource ثبت‌شده، Resource ثبت‌نشده و عدم تطابق هم‌زمان Audience/Resource به Solution اضافه شده‌اند؛ چون Test Runner اجرا نشد، فقط Compile آن‌ها تأیید شده است. یک تست API مستقل نیز Public Runtime را از ساخت فرم Public تا دریافت بدون توکن و ثبت Submission با ورودی حاوی شناسه‌های هویتی جعلی پوشش می‌دهد؛ این تست هم فقط Compile شده است و اجرای آن به VSTest socket permission برخورد کرد. اجرای API واقعی، Migration روی SQL Server، سناریوهای امنیتی و جریان‌های End-to-End در این محیط انجام نشدند؛ بنابراین این نسخه هنوز آمادهٔ تحویل عملیاتی یا تأیید نهایی تیم Frontend نیست.

بازبینی کد امنیتی (بررسی ایستا، بدون ادعای تست اجرایی): اعتبارسنجی JWT مدیریت در `RsaJwtKeyRing` از RSA-SHA256 و Issuer/Audience/عمر توکن استفاده می‌کند و در Production نبود کلید امضا را رد می‌کند؛ توکن مدیریت claim هدف `management` می‌گیرد و Policy مشترک Endpointهای Identity و مدیریت آن را اجباری می‌کند تا توکن Runtime با `external_respondent` پذیرفته نشود. پس از انتشار این تغییر، توکن‌های مدیریت قدیمی که این claim را ندارند باید با Refresh جایگزین شوند؛ توکن‌های صادرشدهٔ جدید claim لازم را دارند. CORS نیز بیرون Development در نبود Origin مجاز خطای راه‌اندازی می‌دهد. اعتبارسنجی کلید خارجی می‌تواند از کلید RSA ثابت یا JWKS ثبت‌شده استفاده کند؛ دریافت شبکه فقط از HTTPS پورت 443 انجام می‌شود، redirect/proxy غیرفعال است، DNS هنگام اتصال به IP عمومی محدود می‌شود، پاسخ حداکثر یک MiB است و refresh برای کلید ناشناخته محدودیت زمانی دارد. Build انجام شده اما تست resolver، API واقعی، SQL و E2E اجرا نشده‌اند؛ این بررسی ایستا جای آزمون امنیتی End-to-End را نمی‌گیرد.

## ادامهٔ راستی‌آزمایی در 2026-12-11

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build راه‌حل پس از رد JWKS مبهم با کلید تکراری | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error؛ تست بازگشت نیز Compile شد |
| ورودی JWKS با `kid` و الگوریتم تکراری | افزودن تست `Rejects_a_jwks_document_with_duplicate_key_ids_and_algorithms` | Not Run | تست Compile شد، اما اجرای هدفمند پیش از شروع تست با `SocketException (13): Permission denied` در VSTest متوقف شد |
| تولید SQL idempotent برای Migrationهای Identity، TenantManagement، Integration و Forms | `dotnet ef migrations script --idempotent --no-build` با پروژه و `--context` هر Context | Passed | اسکریپت هر چهار Context تولید شد؛ هیچ دیتابیسی وصل یا تغییر داده نشد |
| بررسی Constraintهای SQL تولیدشده برای Forms | خواندن اسکریپت Migration تولیدشدهٔ Forms | Passed (بازبینی ایستا) | دو FK ترکیبی Submission به Forms و FormVersions و قید سازگاری هویت پاسخ‌دهنده در اسکریپت وجود دارند؛ این موارد روی SQL Server واقعی تأیید نشده‌اند |
| اعمال Migrationها روی دیتابیس تنظیم‌شده | `dotnet ef database update` برای چهار Context | Blocked | بازبینی خودکار مجوز، فرمان تغییردهندهٔ دیتابیس را به‌دلیل هدف‌گرفتن دیتابیس‌های تنظیم‌شده رد کرد؛ فرمان اجرا نشد و دیتابیسی تغییر نکرد |
| بررسی نهایی whitespace | `git diff --check` | Passed | خطای whitespace گزارش نشد |

Resolver اکنون سند JWKS مبهمی را که برای یک شناسهٔ کلید و الگوریتم چند ورودی دارد رد می‌کند تا انتخاب کلید مبهم باعث خطای درخواست نشود. کد و تست بازگشت Compile شده‌اند، اما رفتار اجرایی تا زمان امکان اجرای Test Runner تأیید نشده است.

## سخت‌سازی Reuse توکن Refresh در 2026-12-11

بازبینی ایستا نشان داد فقط استفادهٔ هم‌زمان دوباره تشخیص داده می‌شود: بعد از Rotation موفق، hash توکن قبلی دور ریخته می‌شد و استفادهٔ دیرتر از آن فقط Invalid برمی‌گشت؛ نشست باطل نمی‌شد. حالا Identity تاریخچهٔ hash‌شده را در `AuthenticationRefreshTokens` نگه می‌دارد. صدور/Rotation، hash تازه را در همان تراکنش تغییر نشست ثبت می‌کند و hash قبلی را مصرف‌شده علامت می‌زند؛ اگر hash مصرف‌شده دوباره ارائه شود، نشست باطل می‌شود. Logout و Logout All نیز تاریخچهٔ مربوط را باطل می‌کنند. Refresh Token فعلی نشست‌های قدیمی که هنوز در جدول تاریخچه نیست، در اولین Rotation پذیرفته و وارد تاریخچه می‌شود.

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build کل Solution پس از پیاده‌سازی تاریخچهٔ Refresh Token | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error |
| همگامی مدل Identity با Migration | `dotnet ef migrations has-pending-model-changes --no-build --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext` | Passed | تغییر Migration معوق گزارش نشد |
| تولید SQL idempotent مربوط به Identity | `dotnet ef migrations script --idempotent --no-build --project src/Modules/Identity/FormPlatform.Identity.Infrastructure/FormPlatform.Identity.Infrastructure.csproj --startup-project src/Presentation/FormPlatform.Api/FormPlatform.Api.csproj --context IdentityDbContext` | Passed | SQL شامل جدول `AuthenticationRefreshTokens`، FK آن به Session و Index یکتای token hash است؛ دیتابیسی تغییر نکرد |
| تست‌های جریان Identity (موفق/ناموفق بودن رمز، درخواست/مصرف/replay OTP و reuse Refresh) | `dotnet test tests/FormPlatform.Modules.Identity.UnitTests/FormPlatform.Modules.Identity.UnitTests.csproj --no-build --filter FullyQualifiedName~AuthenticationServiceTests -m:1 -v:minimal` | Blocked | VSTest قبل از اجرای assertion نتوانست Socket محلی ایجاد کند؛ تست‌ها فقط Compile شده‌اند |
| تست SQL Server برای تشخیص replay چند نسل و ابطال | `dotnet test tests/FormPlatform.Modules.Identity.UnitTests/FormPlatform.Modules.Identity.UnitTests.csproj --no-build --filter FullyQualifiedName~AuthenticationSessionStoreSqlServerTests -m:1 -v:minimal` | Blocked | VSTest پیش از اجرای assertion نتوانست Socket محلی ایجاد کند؛ هیچ assertion SQL اجرا نشد |

یادداشت تاریخی: در زمان ثبت این بخش، شناسهٔ `20261210094726_InitialIdentity` و Migration افزایشی `TrackRefreshTokenReuse` وجود داشتند. تست Migration واقعی روی SQL Server بعداً مسیرهای Cascade چندگانه را در همان Migration پایه پیدا کرد؛ بنابراین Migrationهای Identity با EF و از روی مدل اصلاح‌شده دوباره تولید شدند. Migration پایهٔ جاری `20261211095742_InitialIdentity` است و تاریخچهٔ Refresh Token نیز در همین مدل پایه قرار دارد. اجرای دیتابیس خالی و Upgrade تا آخرین نسخه پاس شده است؛ دیتابیس دائمی تنظیم‌شده تغییر نکرده است.

## بررسی قالب HTTP Basic در Token Exchange در 2026-12-11

بازبینی مسیر `POST /connect/token` نشان داد شناسه و رمز Client بعد از Base64 با `Uri.UnescapeDataString` تفسیر می‌شدند. این روش `+` را به فاصله تبدیل نمی‌کند، در حالی که RFC 6749 برای `client_secret_basic` ابتدا هر دو مقدار را با قواعد `application/x-www-form-urlencoded` کدگذاری می‌کند. رمزگشایی اکنون `+` را به فاصله تبدیل می‌کند و سپس escapeهای `%xx` را باز می‌کند. ثبت Integration در نسخهٔ فعلی فقط روش `client_secret_basic` را فعال می‌کند؛ روش‌های `client_secret_post` و `private_key_jwt` از این Endpoint پشتیبانی اجرایی ندارند.

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build کل Solution پس از اصلاح رمزگشایی Basic credentials | `dotnet build FormPlatform.slnx --no-restore -m:1` | Passed | صفر Warning و صفر Error؛ تست جدید نیز کامپایل شد |
| تست کدگذاری فاصله، علامت مثبت و دونقطه در Basic credentials | `dotnet test tests/FormPlatform.Api.IntegrationTests/FormPlatform.Api.IntegrationTests.csproj --no-build --filter FullyQualifiedName~TokenExchangeEndpointTests -m:1` | Blocked | VSTest پیش از اجرای تست نتوانست `TcpListener` محلی ایجاد کند (`SocketException (13): Permission denied`)؛ هیچ assertion اجرا نشد |

تست هدفمند رمزگشایی در اجرای کامل بعدی همراه با Test Runner مجاز اجرا شد و پاس شد؛ بنابراین پوشش HTTP/client-auth حاضر در مجموعهٔ تست تأیید شده است.

## اجرای مجموعه تست و وضعیت دیتابیس در 2026-12-11

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build کامل پس از اصلاح تست‌های HTTP و Basic credentials | `dotnet build FormPlatform.slnx --no-restore -m:1` | Passed | صفر Warning و صفر Error |
| مجموعه تست بدون اتصال SQL Server | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` | Passed | 173 Passed، صفر Failed، 3 Skipped؛ تست‌های Forms، Identity، Integration و TenantManagement اجرا شدند؛ Swagger مسیر Public/محافظت‌شده و Headerهای Direct Trust را نشان می‌دهد |
| Migration synchronization چهار DbContext | اجرای `dotnet ef migrations has-pending-model-changes --no-build` برای Forms، Identity، Integration و TenantManagement | Passed | هر چهار Context بدون تغییر Model معوق بودند؛ نسخهٔ EF Tools برابر 10.0.14 و Runtime برابر 10.0.15 است |
| تست‌های Persistence و Migration با SQL Server | تست‌های اختصاصی، با دیتابیس موقت یکتا برای هر Context و حذف در `finally`؛ اجرای کامل با اتصال تنظیم‌شده | Blocked | بازبینی خودکار مجوز، تزریق اتصال به تست‌ها را رد کرد چون تست‌ها دیتابیس‌های موقت می‌سازند و حذف می‌کنند؛ هیچ تست SQL اجرا و هیچ دیتابیسی تغییر داده نشد |

نتیجهٔ تست‌ها پس از رفع مجوز Socket معتبر است: تمام تست‌های قابل‌اجرا پاس شدند. سه تست SQL Server همچنان Skip هستند؛ شامل Migration خالی/ارتقا برای چهار Context، قیدها و فیلترهای Forms، و تاریخچهٔ Refresh Token در Identity. برای بستن این بخش باید CI Secret با نام `FORMPLATFORM_SQLSERVER_PASSWORD` تنظیم شود یا اتصال تست مجزایی فراهم شود که اجازهٔ ساخت و حذف دیتابیس‌های موقت را دارد. تست Migration جدید کامپایل شده ولی اجرا نشده است. Workflow در این محیط اجرا نشده است.

## آخرین اجرای واقعی SQL Server

تاریخ: 2026-12-11

| بررسی | دستور یا روش | وضعیت | نتیجه |
|---|---|---|---|
| Build کامل | `dotnet build FormPlatform.slnx --no-restore -m:1 -v:minimal` | Passed | صفر Warning و صفر Error |
| تست کامل با SQL Server (دو اجرای پیاپی) | `dotnet test FormPlatform.slnx --no-build -m:1 -v:minimal` با `FORM_PLATFORM_SQL_CONNECTION` که فقط در محیط همان Process از تنظیم محلی خوانده شد | Passed | هر دو اجرا 176 Passed، صفر Failed، صفر Skipped؛ مقدار Connection String در خروجی چاپ نشد |
| Migration خالی تا آخرین نسخه برای Forms، Identity، Integration و TenantManagement | `SqlServerMigrationTests.All_module_migrations_apply_to_empty_sql_server_databases` | Passed | هر چهار Context روی دیتابیس موقت مستقل Migration شدند و Upgrade تا آخرین Migration کامل شد؛ دیتابیس‌های موقت در پایان تست حذف شدند |
| قیود، فیلترهای Tenant و Concurrency در Forms | `SqlServerPersistenceTests.Sql_server_migrations_constraints_filters_and_concurrency_work` | Passed | Migration و سناریوهای Persistence SQL Server پاس شدند |
| چرخش و تشخیص استفادهٔ مجدد Refresh Token | `AuthenticationSessionStoreSqlServerTests.Refresh_token_rotation_retains_history_and_detects_reuse` | Passed | تاریخچهٔ hashها، Replay و ابطال نشست روی SQL Server پاس شدند |
| رفع Cascade ناسازگار با SQL Server | Migration پایهٔ Identity بازتولید شد و FK بلیت با کلید مرکب `(SessionId, PlatformUserId)` به Session متصل شد | Passed | Migration خالی نشان داد Foreign Keyها بدون مسیر Cascade چندگانه ساخته می‌شوند |
| اجرای Migration روی دیتابیس دائمی تنظیم‌شده | اجرا نشد | Not Run | تست‌ها فقط دیتابیس‌های تصادفی موقت را استفاده کردند؛ هیچ Migration روی دیتابیس دائمی اعمال نشد |
| اجرای API زنده و E2E کامل با SQL | اجرا نشد | Not Run | تست API با TestServer و Repository حافظه‌ای است؛ E2E کامل Login تا Tenant/Integration و Runtime در این اجرا انجام نشد |
| CI در GitHub | اجرا نشد | Not Run | Workflow نیازمند Secret `FORMPLATFORM_SQLSERVER_PASSWORD` در تنظیمات Repository است |
| SMS واقعی Production و Issuer خارجی واقعی | اجرا نشد | Blocked by External Dependency | SMS Provider و Issuer/کلید Production تنظیم نشده‌اند؛ تست‌های واحد از ورودی‌های آزمایشی استفاده می‌کنند |

تست Migration خالی و Upgrade جایگزین اجرای Migration روی دیتابیس دائمی نیست؛ اما ثابت می‌کند Migrationهای فعلی هر چهار ماژول روی SQL Server قابل اجرا هستند. پیش از تحویل نهایی باید مسیرهای API زنده و Token Exchange/Direct Trust با Issuer آزمایشی کنترل‌شده به‌صورت End-to-End اجرا شوند.

## بررسی Connection String در Git

`src/Presentation/FormPlatform.Api/appsettings.json` در Git دنبال می‌شود و Connection String فعلی با مقدار HEAD یکسان است؛ مقدار آن در این گزارش چاپ نشده و از فایل حذف یا تغییر داده نشده است. بررسی تاریخچه، وجود رشتهٔ اتصال دارای نام کاربری و رمز را در 3 Commit نشان داد. همان Credential برای تست موفق SQL Server استفاده شد، پس در حال حاضر معتبر است. مطابق درخواست، فایل حفظ شد و History Rewrite یا تغییر Credential انجام نشد؛ از نظر امنیت Repository، Credential ثبت‌شده در Commitها باید افشاشده فرض شود و در صورت نیاز امنیتی با Credential تازه جایگزین شود.
