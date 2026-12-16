# معماری احراز هویت فدرال و تبادل توکن

این سند معماری و مرزهای امنیتی اتصال سرویس‌های بیرونی را توضیح می‌دهد. Token Exchange، اعتبارسنجی JWT خارجی، امضای توکن FormPlatform و ذخیره‌سازی پیاده‌سازی شده‌اند. رفتار زندهٔ HTTP، دیتابیس و دریافت شبکه‌ای JWKS در محیط فعلی تأیید نشده است؛ آخرین وضعیت در سند Operational API Status آمده است.

## جداسازی سه هویت

سامانه سه نوع هویت را جدا نگه می‌دارد:

1. **کاربر مدیریتی FormPlatform** در ماژول Identity نگهداری می‌شود. شناسهٔ ورود او شمارهٔ موبایل ایران با قالب ده رقم ASCII و شروع `9` است.
2. **هویت ماشینی Integration** ثابت می‌کند کدام اپلیکیشن متصل درخواست را می‌فرستد. در کد با `AuthenticatedIntegrationClient` و `IIntegrationMachineContext` نمایش داده می‌شود. این هویت به‌تنهایی کاربر نهایی را احراز نمی‌کند.
3. **پاسخ‌دهندهٔ بیرونی** کاربری است که اپلیکیشن خودش احراز کرده است. شناسهٔ کسب‌وکاری او همچنان زوج `(IntegrationId, ExternalSubjectId)` است. برای او PlatformUser یا snapshot نام، ایمیل، تلفن و پروفایل ساخته نمی‌شود.

## احراز هویت Integration

Integration برای احراز هویت backend از Credential صادرشدهٔ خودش استفاده می‌کند. Client Secret محرمانه است و نباید در برنامهٔ مرورگری نگهداری شود. مقدار Credential تازه فقط یک‌بار به مدیر مجاز نشان داده می‌شود و فقط hash آن در ذخیره‌سازی باقی می‌ماند.

احراز هویت Client پیش از Token Exchange انجام می‌شود و Integration ثبت‌شده و مجوزهایش را مشخص می‌کند. Direct Trust برای Runtime، provisioning مدیران و مدیریت Forms منتخب جریان مستقلی است: هدر `X-Integration-Id` تنظیم Integration را انتخاب می‌کند، اما access token خارجی امضاشده باید مستقل از Header با همان تنظیم معتبر باشد. Tenant مربوط به Integration از رکورد آن خوانده می‌شود و برای Tenant provisioning باید با claim امضاشدهٔ `lab_id` هم برابر باشد. Endpoint تبادل توکن درخواست `application/x-www-form-urlencoded` می‌گیرد و پاسخ JSON می‌دهد. قراردادهای پروتکل به ASP.NET Core وابسته نیستند.

Endpoint فعلی Token Exchange، Client را با HTTP Basic احراز می‌کند. `private_key_jwt` و Client Secret Post در قرارداد پیاده‌سازی‌شده نیستند. اعتبارسنجی توکن پاسخ‌دهندهٔ خارجی جداگانه انجام می‌شود و بر issuer، audience، الگوریتم مجاز و کلید RSA ثابت یا Metadata/JWKS ثبت‌شدهٔ همان Integration تکیه دارد.

```mermaid
sequenceDiagram
    participant App as Backend اپلیکیشن
    participant API as FormPlatform
    participant Auth as احراز هویت Integration
    participant Store as پیکربندی ثبت‌شده
    App->>API: client_id + روش احراز هویت مجاز
    API->>Auth: بررسی اثبات هویت Client
    Auth->>Store: جست‌وجوی Client و اعتبارنامه
    Store-->>Auth: Integration، Tenant و مجوزها
    Auth-->>API: هویت ماشینی احراز‌شده
    API-->>App: ادامهٔ درخواست در محدودهٔ مجوزها
```

## OAuth 2.0 Token Exchange

مسیر اصلی برای هویت پاسخ‌دهنده Token Exchange مطابق RFC 8693 است. Backend اپلیکیشن، جدا از احراز هویت Client، access token کاربر نهایی را به‌عنوان `subject_token` می‌فرستد. token ورودی هرگز access token مربوط به FormPlatform فرض نمی‌شود. FormPlatform آن را با تنظیم اعتماد ثبت‌شدهٔ Integration اعتبارسنجی می‌کند و در صورت مجاز بودن، توکن تازه‌ای برای API مقصد خودش صادر می‌کند.

قرارداد از نام‌های استاندارد استفاده می‌کند: `grant_type`, `subject_token`, `subject_token_type`, `requested_token_type`, `audience`, `resource` و `scope`. نوع grant برابر `urn:ietf:params:oauth:grant-type:token-exchange` است و نوع access token برابر `urn:ietf:params:oauth:token-type:access_token`. `resource` باید URI مطلق بدون fragment باشد. پاسخ شامل `access_token`, `issued_token_type`, `token_type`, `expires_in` و scopeهای نهایی است. Actor token در قرارداد نسخهٔ فعلی نیامده؛ تا وقتی نیاز delegation مشخص نشود اضافه نمی‌شود.

```mermaid
sequenceDiagram
    participant User as کاربر اپلیکیشن
    participant App as Backend اپلیکیشن
    participant FP as FormPlatform Token Endpoint آینده
    participant ClientAuth as احراز هویت Integration
    participant Validator as اعتبارسنج Subject Token
    participant Policy as سیاست Audience و Scope
    participant Issuer as صادرکنندهٔ توکن FormPlatform
    User->>App: ورود به اپلیکیشن خودش
    App->>FP: احراز هویت Client + درخواست استاندارد Token Exchange
    FP->>ClientAuth: بررسی هویت Integration
    ClientAuth-->>FP: Integration و Tenant ثبت‌شده
    FP->>Validator: اعتبارسنجی subject_token با issuer مورداعتماد
    Validator-->>FP: شواهد امضا‌شدهٔ sub، issuer، aud، exp و scope
    FP->>Policy: بررسی Tenant، audience، مجوزها و scopeها
    Policy-->>FP: هویت خارجی معتبر و scopeهای مجاز
    FP->>Issuer: درخواست توکن مخصوص FormPlatform
    Issuer-->>App: access_token جدید برای audience مجاز
```

درخواست باید `subject_token_type` پشتیبانی‌شده داشته باشد. `requested_token_type` در صورت ارسال فقط نوع access token پشتیبانی‌شده را می‌پذیرد. Scopeهای درخواست‌شده با scopeهای token خارجی اعتبارسنجی‌شده و مجوزهای Integration اشتراک گرفته می‌شوند؛ scope غیرمجاز حذف و اگر مورد مجازی نماند درخواست رد می‌شود. `audience` یا `resource` می‌تواند مقصد توکن باشد؛ `resource` باید دقیقاً به‌عنوان Audience مجاز همان Integration ثبت شده باشد و اگر هر دو فیلد ارسال شوند باید برابر باشند. Runtime در هر درخواست Tenant، حالت دسترسی Form و scope لازم را دوباره بررسی می‌کند. TenantId از body، query، header یا claim تأییدنشده گرفته نمی‌شود.

## Direct Trust

Direct Trust مسیر اختیاری و جداگانه است. فقط وقتی برای Integration فعال باشد قابل استفاده است. اپلیکیشن tokenی می‌فرستد که Labrator برای APIهای FormPlatform صادر کرده است. issuer، audience و کلید امضا باید در تنظیم ثبت‌شدهٔ همان Integration باشند. علاوه بر Runtime، endpointهای provisioning مدیر و APIهای مدیریت فرم Tenant و Platform نیز از این مسیر استفاده می‌کنند؛ برای مدیریت فرم، هویت خارجی باید قبلاً به PlatformUser محلی پیوند خورده باشد. امضای معتبر به‌تنهایی کافی نیست و این روش مجوز Integration، Tenant یا نقش محلی را دور نمی‌زند.

```mermaid
sequenceDiagram
    participant App as Backend اپلیکیشن
    participant API as Runtime API
    participant Validator as اعتبارسنج Direct Trust
    participant Policy as سیاست دسترسی
    App->>API: Bearer token خارجی + X-Integration-Id + X-Integration-Audience
    API->>Validator: یافتن Integration ثبت‌شده و اعتبارسنجی توکن با تنظیم Direct Trust آن
    Validator-->>API: شواهد معتبر هویت و audience
    API->>Policy: بررسی وضعیت، مجوز، Tenant و scope
    Policy-->>App: دسترسی محدود یا رد درخواست
```

توکن بیرونی با token فدرالِ صادرشده توسط FormPlatform یکی نیست. Direct Trust JWT access token را با کلید ثبت‌شده برای Integration انتخاب‌شده اعتبارسنجی می‌کند و Issuer فعال، audience تنظیم‌شده، token purpose پاسخ‌دهنده، زمان معتبر، `sub`، `jti`، `client_id` و scope لازم route را می‌خواهد. `X-Integration-Id` و `X-Integration-Audience` فقط تنظیم کاندید را انتخاب می‌کنند و به‌تنهایی مجوز ایجاد نمی‌کنند. برای provisioning و مدیریت فرم، علاوه بر scope و permission Integration، claimهای هویتی و پیوند/نقش محلی مربوط هم بررسی می‌شوند. Tenant در Runtime از Integration می‌آید؛ در provisioning مدیر Tenant، `lab_id` باید با Tenant همان Integration برابر باشد. پیاده‌سازی build شده است؛ migration روی دیتابیس و درخواست‌های HTTP واقعی در این مستند تأیید نشده‌اند.

## Provider مورداعتماد و کلیدها

پیکربندی issuer به Integration تعلق دارد و شامل شناسهٔ provider، issuer، audienceهای موردانتظار، metadata address و JWKS URI اختیاری، allowlist الگوریتم‌ها، کلیدهای عمومی مورداعتماد، وضعیت و زمان‌های ایجاد/به‌روزرسانی است. در پیاده‌سازی فعلی هر Integration حداکثر یک issuer canonical دارد و issuer پس از ثبت قابل‌حذف یا جایگزینی عادی نیست؛ این محدودیت از برخورد شناسهٔ پاسخ‌دهنده `(IntegrationId, ExternalSubjectId)` پس از تغییر provider جلوگیری می‌کند. تغییر issuer به workflow مهاجرت هویت نیاز دارد. در صورت نیاز به چند issuer هم‌زمان، باید نگاشت namespace موضوعی طراحی و به‌صورت تصمیم معماری جداگانه ثبت شود؛ شناسهٔ پاسخ‌دهنده بی‌صدا تغییر نمی‌کند.

مقادیر issuer و endpointهای پیکربندی‌شده باید HTTPS روی پورت 443 باشند. ورودی درخواست نمی‌تواند issuer، metadata URL، JWKS URL یا signing key تعیین کند. دریافت metadata/JWKS به URL ثبت‌شده برای همان Issuer محدود است؛ redirect و proxy غیرفعال‌اند، هنگام اتصال DNS به IP عمومی resolve می‌شود و همان IP استفاده می‌شود، پاسخ حداکثر یک MiB است و کلیدها با cache پنج‌دقیقه‌ای خوانده می‌شوند. اگر `kid` ناشناخته باشد، refresh یک بار انجام می‌شود و برای ۳۰ ثانیه تکرار آن محدود می‌ماند. اعتبارسنجی URL هنگام ثبت به‌تنهایی کافی نیست؛ کنترل مقصد شبکه نیز در handler برقرار است.

فقط الگوریتم‌های asymmetric صریح و allowlist‌شده مجازند؛ `none` و HMAC برای کلید عمومی issuer پذیرفته نیستند. پیکربندی کلید مورداعتماد private key نمی‌پذیرد. چرخش کلید باید امکان هم‌پوشانی کلید قدیم و جدید داشته باشد؛ کلید قدیم پس از پایان بازهٔ مهاجرت حذف می‌شود. Private signing key توکن‌های FormPlatform در resolver مستقل نگهداری می‌شود و در Domain یا DTO معمولی قرار نمی‌گیرد.

## مدل توکن FormPlatform

توکن تبادل‌شده را خود FormPlatform امضا می‌کند و طبق RFC 9068 برای API مشخص FormPlatform صادر می‌شود. هدر JWT باید `typ=at+jwt` داشته باشد. claimهای پایه عبارت‌اند از:

| Claim | معنا و منبع |
|---|---|
| `iss` | صادرکنندهٔ FormPlatform از تنظیمات مورداعتماد خودش |
| `aud` | API مقصدی که Integration اجازهٔ درخواست آن را دارد |
| `sub` | `ExternalSubjectId` استخراج‌شده از token معتبر؛ نه مقدار درخواست |
| `exp`, `iat`, `jti` | زمان انقضا، زمان صدور و شناسهٔ یکتای token که FormPlatform می‌سازد |
| `client_id` | شناسهٔ Integration احراز‌شده |
| `scope` | فقط scopeهای مجاز نهایی |
| `tenant_id`, `integration_id` | از رکورد Integration احراز‌شده، نه ورودی یا claim تأییدنشده |

این توکن با access token کاربر مدیریتی یا context ماشینی Integration قابل‌جایگزینی نیست. قراردادهای صادرکننده و انتخاب کلید امضای FormPlatform از قرارداد اعتبارسنجی توکن خارجی جدا هستند.

## قراردادهای کد و وضعیت پیاده‌سازی

قراردادهای Token Exchange، نتیجهٔ سیاست تبادل، مدل claimهای FormPlatform، abstraction انتخاب کلید/امضا، اعتبارسنجی subject token و سیاست Application در پروژه‌های Contracts و Application قرار دارند. `TokenExchangeAuthorizationPolicy` بررسی Integration فعال، اتصال Tenant، provider مورداعتماد فعال، signature evidence، issuer/audience/زمان/token purpose، کلید و الگوریتم، audience مقصد و scopeهای کاندید را انجام می‌دهد. `ITokenExchangeResourceAuthorizer` مرز مستقل بررسی منبع است و به پیاده‌سازی Forms وابستگی ندارد. `DirectTrustEnabled` و `TokenExchangeEnabled` دو قابلیت جدا هستند؛ هر دو به تنظیم اعتماد، روش احراز هویت Client و ثبت audience نیاز دارند.

`POST /connect/token`، اعتبارسنجی JWT خارجی، امضای توکن FormPlatform، مدیریت Tenant-scoped تنظیمات Integration و persistence EF Core پیاده‌سازی شده‌اند. Migrationها تولید شده‌اند، اما روی SQL Server واقعی اجرا نشده‌اند؛ تست‌های Integration و HTTP نیز در این محیط به‌دلیل محدودیت Socket مربوط به VSTest شروع نشده‌اند. تست JWKS با handler شبیه‌سازی‌شده فقط کامپایل شده است و امنیت ارتباط شبکه‌ای یا رفتار عملیاتی را اثبات نمی‌کند.

## منابع استاندارد و تصمیم‌های باقی‌مانده

- RFC 8693 برای Token Exchange و فیلدهای استاندارد درخواست/پاسخ.
- RFC 6749 برای نقش Client و روش‌های احراز هویت OAuth.
- RFC 7523 برای JWT client assertion.
- RFC 10070 به‌عنوان به‌روزرسانی RFC 7523 برای audience و نوع JWT احراز هویت Client.
- RFC 9068 برای پروفایل JWT access token و `typ=at+jwt`.
- RFC 9700 برای بهترین‌روش‌های امنیتی OAuth.

برای تحویل production هنوز باید چرخهٔ کامل مدیریت کلید امضای FormPlatform، mapping scope به مجوز هر Form، پیکربندی secrets و CORS محیط Production، اجرای واقعی migrationها و تست‌های HTTP/E2E تأیید شوند. Production SMS به سرویس‌دهنده و تنظیمات خارجی نیاز دارد.
