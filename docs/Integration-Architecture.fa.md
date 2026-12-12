# معماری ماژول Integration

ماژول Integration اتصال امن backend اپلیکیشن‌های مستقل به FormPlatform را تعریف می‌کند. این ماژول از Identity کاربران داخلی و عضویت Tenant جداست. هر Integration دقیقاً به یک Tenant تعلق دارد؛ `TenantId` هنگام ثبت تعیین می‌شود و متد تغییر عادی ندارد. شناسهٔ Client برای یکتایی سراسری و بدون حساسیت به بزرگی حروف نرمال می‌شود و هرگز رمز نیست. سرویس ثبت، فعال‌بودن Tenant را از قرارداد `TenantManagement.Contracts` می‌پرسد. Endpointهای مدیریتی API پیش از فراخوانی سرویس، دسترسی Tenant Admin همان Tenant را بررسی می‌کنند؛ عملیات سطح Platform با Platform Admin محافظت شده‌اند.

هر Integration در ابتدا هیچ مجوزی ندارد. مجوزهای اولیه خواندن metadata فرم، دسترسی Runtime، ثبت Submission و خواندن Submission را از هم جدا می‌کنند. اعتبارنامهٔ معتبر فقط خود Integration را احراز می‌کند و Tenant و مجوزهای ثبت‌شدهٔ آن را برمی‌گرداند؛ هویت پاسخ‌دهنده را اثبات نمی‌کند. scopeهای context پاسخ‌دهنده فقط اشتراک scopeهای assertion تأییدشده و مجوزهای Integration هستند.

صدور، چرخش، ابطال و فهرست اعتبارنامه پیاده‌سازی شده‌اند. چرخش Credential تازه صادر و Credential قبلی را در همان ذخیره‌سازی باطل می‌کند. مقدار محرمانهٔ تازه فقط یک بار در پاسخ صدور ارائه می‌شود و DTO عادی فقط metadata دارد. ذخیره‌سازی فقط hash محرمانه را نگه می‌دارد. Client Secret مخصوص backend است؛ نباید در برنامهٔ مرورگری قرار گیرد یا در log، رویداد، DTO معمولی یا پیام exception نوشته شود.

هویت پاسخ‌دهنده زوج `(IntegrationId, ExternalSubjectId)` است. یک subject یکسان از دو Integration هویت‌های متفاوتی می‌سازد. نام، ایمیل، تلفن یا snapshot پروفایل پاسخ‌دهنده ذخیره نمی‌شود. ارسال عمومی ناشناس، IntegrationId یا Platform User لازم ندارد.

هر Integration می‌تواند issuer و audience دقیق HTTPS، فهرست الگوریتم‌های مجاز، کلیدهای RSA ثابت یا Metadata/JWKS endpoint مورداعتماد را ثبت کند. درخواست ورودی فقط assertion خام را می‌دهد؛ نمی‌تواند URL صادرکننده، کلید، JWKS URL، TenantId یا subject را به‌عنوان دادهٔ مورداعتماد تعیین کند. Validator از پیکربندی همان Integration کلید را حل می‌کند و امضا، issuer، audience، عمر، `kid`، الگوریتم، purpose، Client و `jti` را بررسی می‌کند. Metadata باید issuer دقیق پیکربندی‌شده را اعلام کند. دریافت شبکه فقط HTTPS روی پورت 443 را می‌پذیرد، redirect و proxy را غیرفعال می‌کند، مقصد DNS را به IP عمومی محدود می‌کند، پاسخ را تا یک MiB محدود می‌کند و نتیجه را cache می‌کند. سپس سیاست Application اتصال به Integration، Permission و scope را بررسی می‌کند. Tenant claim داخل assertion مبنا نیست؛ TenantId در context از رکورد ثبت‌شدهٔ Integration می‌آید.

از فاز ۲.۱، Token Exchange استاندارد OAuth 2.0 RFC 8693 مسیر اصلی هویت پاسخ‌دهنده است و Direct Trust فقط با فعال‌سازی صریح Integration و audience ثبت‌شده مجاز است. قراردادهای دقیق در مستند [معماری احراز هویت فدرال](Federated-Authentication-Architecture.fa.md) آمده‌اند. نتیجهٔ Client Credentials به‌تنهایی نمی‌تواند به context پاسخ‌دهندهٔ احرازشده تبدیل شود.

قرارداد Runtime دو حالت دارد: `Public` که ارسال ناشناس را می‌پذیرد و `AuthenticatedIntegration` که هویت خارجی تأییدشده می‌خواهد. سیاست فعلی Tenant context را با Tenant منبع مقایسه و scope لازم را بررسی می‌کند. تنظیم دسترسی هر فرم و یافتن منبع متعلق به Forms/Runtime است؛ Integration به پیاده‌سازی Forms یا Submission وابستگی ندارد.

## وضعیت فعلی و مرزهای باقی‌مانده

ماژول اکنون Endpointهای Tenant-scoped برای مدیریت Integration، Credential، Permission و Trusted Issuer دارد؛ Token Exchange با HTTP Basic و Runtime Direct Trust نیز پیاده‌سازی شده است. EF Core و Migration مستقل وجود دارند. Build موفق شده، اما اجرای API و تست‌های Integration در محیط فعلی به‌دلیل محدودیت VSTest و SQL Server تأیید نشده‌اند. SMS Production به ارائه‌دهندهٔ خارجی نیاز دارد؛ JWKS retrieval تست شبکه‌ای اجرایی نشده و باید با test runner در محیط مجاز تأیید شود.
